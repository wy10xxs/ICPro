using System;
using System.Collections.ObjectModel;
using System.Timers;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.Maui.Controls;
using SkiaSharp;
using System.Diagnostics;
using LiveChartsCore.SkiaSharpView.VisualElements;
using NPOI.SS.Formula.Functions;
using LiveChartsCore.Defaults;
using System.Threading;

namespace MauiApp2.page
{
    public partial class PidPage2 : ContentPage
    {
        

        // 系统状态变量
        private bool _isRunning = false;
        private bool _isAutoMode = true;
        private bool _isCascadeMode = false;

        // 系统参数
        private double _currentLevel = 50;      // 当前液位 (%)
        private double _setpoint = 60;          // 设定液位 (%)
        private double _inflowValve = 50;       // 进水阀开度 (%)
        private double _outflowValve = 30;      // 出水阀开度 (%)
        private double _balanceLevel = 55;      // 平衡液位 (%)

        // PID 控制器
        private readonly PidController _mainPid = new PidController();
        private readonly PidController _secondaryPid = new PidController(); // 用于串级控制

        // 模拟参数
        private readonly System.Timers.Timer _simulationTimer;
        private double _tankArea = 2.0;         // 水箱截面积 (m²)
        private double _maxInflow = 10.0;       // 最大进水量 (L/s)
        private double _outflowRate = 5.0;      // 出水流速 (L/s)
        private double _noiseAmplitude = 0.05;   // 噪声幅值

        // 图表数据 (使用可观察集合)
        // 1. 修改字段声明 - 将 double 改为 ObservablePoint
        private LineSeries<ObservablePoint> _pvLineSeries;
        private LineSeries<ObservablePoint> _svLineSeries;
        private LineSeries<ObservablePoint> _mvLineSeries;

        // 2. 修改数据集合类型
        private readonly ObservableCollection<ObservablePoint> _pvData = new();    // 过程值 (液位)
        private readonly ObservableCollection<ObservablePoint> _svData = new();    // 设定值
        private readonly ObservableCollection<ObservablePoint> _mvData = new();    // 输出值 (阀门开度)
        private double _simulationTime = 0;
        private const double TimeStep = 0.5;    // 仿真步长 (秒)
        
        

        // 性能指标
        private double _riseTime = double.NaN;
        private double _settlingTime = double.NaN;
        private double _overshoot = double.NaN;
        private double _iae = 0;
        private double _ise = 0;
        private double _itae = 0;

        // 扰动状态
        private bool _disturbanceActive = false;
        private double _disturbanceStartTime = 0;
        private const double DisturbanceDuration = 5.0; // 扰动持续时间(秒)
        private const double DisturbanceMagnitude = 15; // 扰动幅度(%)

        public PidPage2()
        {
            InitializeComponent();

            // 初始化PID控制器参数
            InitializePidControllers();

            // 初始化图表
            InitializeChart();

            // 注册控件事件
            RegisterEvents();

            // 初始化模拟定时器 (每500ms更新一次)
            _simulationTimer = new System.Timers.Timer(500);
            _simulationTimer.Elapsed += OnSimulationTimerElapsed;
            _simulationTimer.AutoReset = true;

            // 更新初始UI状态
            UpdateUiState();
        }

        // ======================== 初始化方法 ========================
        private void InitializePidControllers()
        {
            // 主控制器参数 (位置式PID)
            _mainPid.Kp = 0.8;
            _mainPid.Ti = 10.0;
            _mainPid.Td = 0.5;
            _mainPid.OutputMin = 0;
            _mainPid.OutputMax = 100;
            _mainPid.Setpoint = _setpoint;

            // 副控制器参数 (用于串级控制)
            _secondaryPid.Kp = 1.2;
            _secondaryPid.Ti = 5.0;
            _secondaryPid.Td = 0.3;
            _secondaryPid.OutputMin = 0;
            _secondaryPid.OutputMax = 100;
        }
        //初始化图表
        private void InitializeChart()
        {
            _pvLineSeries = new LineSeries<ObservablePoint>
            {
               // Name = "液位",
                Values = _pvData,
                Stroke = new SolidColorPaint(SKColor.Parse("#f90d0d"), 2),
                Fill = new SolidColorPaint(SKColor.Parse("#ffb5b5")), // 添加色填充
                GeometryStroke = null,
                GeometrySize = 0,
                LineSmoothness = 0.5
            };

            // 创建设定值曲线 (SV)
            _svLineSeries = new LineSeries<ObservablePoint>
            {
               // Name = "设定值",
                Values = _svData,
                Stroke = new SolidColorPaint(SKColor.Parse("#5f27cd"), 2),
                GeometryStroke = null,
                GeometrySize = 0,
                LineSmoothness = 0,
               Fill = null,
            };

            // 创建阀门开度曲线 (MV) - 使用 ObservablePoint
            _mvLineSeries = new LineSeries<ObservablePoint>
            {
                //Name = "进水阀",
                Values = _mvData,
                Stroke = new SolidColorPaint(SKColor.Parse("#10B981"), 2),
                
                GeometryStroke = null,
                GeometrySize = 0,
                LineSmoothness = 0
            };


            // 配置坐标轴
            var timeAxis = new Axis
            {
                Labeler = value => value.ToString("F0"),
                MinStep = 5,
                TextSize = 12,
                NameTextSize = 14,
                // 添加初始范围设置
                MinLimit = null,
                MaxLimit = null,// 
                LabelsPaint = new SolidColorPaint(SKColors.White) // 添加这一行
            };

            var levelAxis = new Axis
            {
                Labeler = value => value.ToString("F0"),
                MinLimit = 0,
                MaxLimit = 100,
                TextSize = 12,
                NameTextSize = 14,
                LabelsPaint = new SolidColorPaint(SKColors.White),// 刻度线文字颜色
                // 完全移除背景网格
                SeparatorsPaint = null, // 关键设置：禁用网格线
                ShowSeparatorLines = false // 确保不显示分隔线
            };

            // 将系列添加到图表
            PidChart.Series = new ISeries[]
            {
                   _pvLineSeries,
                   _svLineSeries,
                   _mvLineSeries
            };

            // 设置坐标轴
            PidChart.XAxes = new[] { timeAxis };
            PidChart.YAxes = new[] { levelAxis };

            // 添加图例
            PidChart.VisualElements = new[]
            {
        new LabelVisual
        {
            TextSize = 16,
            Padding = new LiveChartsCore.Drawing.Padding(15),
            Paint = new SolidColorPaint(SKColors.DarkSlateGray),
            VerticalAlignment = LiveChartsCore.Drawing.Align.Start,
            HorizontalAlignment = LiveChartsCore.Drawing.Align.Start
        }
    };

            // 初始化图表数据
            ResetChartData();
        }

        //注册控件事件
        private void RegisterEvents()
        {
            // 运行开关
            RunToggle.Toggled += OnRunToggleChanged;

            // 控制模式切换
            AutoManualToggle.Toggled += OnAutoManualToggleChanged;

            // 控制结构切换
            ControlStructurePicker.Toggled += OnControlStructureChanged;

            // 手动阀门控制
            ManualValveSlider.ValueChanged += OnManualValveChanged;
            ManualOutflowSlider.ValueChanged += OnManualOutflowChanged;

            // 参数设置卡片切换
            PidTabButton.Clicked += (s, e) => ShowParamCard(PidParamsCard);
            ProcessTabButton.Clicked += (s, e) => ShowParamCard(ProcessParamsCard);

            // PID参数输入
            KpEntry.TextChanged += OnPidParamChanged;
            TiEntry.TextChanged += OnPidParamChanged;
            TdEntry.TextChanged += OnPidParamChanged;
            OutputLimitEntry.TextChanged  += OnPidParamChanged;
            FilterEntry.TextChanged += OnPidParamChanged;
            DeadbandEntry.TextChanged += OnPidParamChanged;

            // 过程参数输入
            TankAreaEntry.TextChanged += OnProcessParamChanged;
            MaxInflowEntry.TextChanged += OnProcessParamChanged;
            OutflowRateEntry.TextChanged += OnProcessParamChanged;
            SetpointEntry.TextChanged += OnSetpointChanged;
            NoiseEntry.TextChanged += OnProcessParamChanged;

            // 按钮事件
            AutoTuneButton.Toggled += OnAutoTuneClicked;
            StepTestButton.Clicked += OnStepTestClicked;
            DisturbanceButton.Clicked += OnDisturbanceClicked;
            ResetButton.Clicked += OnResetClicked;
            // 添加帮助按钮点击事件
            HelpButton.Clicked += OnHelpButtonClicked;
        }

        // ======================== 事件处理方法 ========================
       //帮助页面
        private async void OnHelpButtonClicked(object sender, EventArgs e)
        {
            // 导航到帮助页面并传递HTML资源路径
            await Navigation.PushAsync(new HelpDocumentPage("pidhelphtml.html"));
        }

        //运行停止模拟
        private void OnRunToggleChanged(object sender, ToggledEventArgs e)
        {
            _isRunning = e.Value;

            if (!_isRunning && _isAutoTuning)
            {
                _autoTuneCts?.Cancel(); // 强制取消整定
                AutoTuneButton.IsToggled = false;
            }

            if (_isRunning)
            {
                // 重置性能指标
                ResetPerformanceMetrics();
                _simulationTimer.Start();
            }
            else
            {
                _simulationTimer.Stop();
               
            }

            UpdateUiState();
        }
        //手动自动控制
        private void OnAutoManualToggleChanged(object sender, ToggledEventArgs e)
        {
            _isAutoMode = e.Value;
            ManualControlPanel.IsVisible = !_isAutoMode;

            if (_isAutoMode)
            {
                // 切换到自动模式时，将手动滑块值同步到当前阀门开度
                ManualValveSlider.Value = _inflowValve;
            }
            else
            {
                // 切换到手动模式时，使用手动滑块值控制阀门
                _inflowValve = ManualValveSlider.Value;
            }

            UpdateUiState();
        }
        //控制单回路//串级切换
        private void OnControlStructureChanged(object sender, ToggledEventArgs e)
        {
            _isCascadeMode = !e.Value; // True=单回路, False=串级
            UpdateUiState();
        }
        //手动液位设置//进水
        private void OnManualValveChanged(object sender, ValueChangedEventArgs e)
        {
            if (!_isAutoMode)
            {
                _inflowValve = e.NewValue;
                UpdateUiState();
            }
        }
        //  //手动液位设置//出水
        private void OnManualOutflowChanged(object sender, ValueChangedEventArgs e)
        {
            if (!_isAutoMode)
            {
                _outflowValve = e.NewValue;
                UpdateUiState();
            }
        }

        //sv 设置
        private void OnSetpointChanged(object sender, TextChangedEventArgs e)
        {
            if (double.TryParse(SetpointEntry.Text, out double newSetpoint))
            {
                _setpoint = Math.Clamp(newSetpoint, 0, 100);
                _mainPid.Setpoint = _setpoint;
                UpdateUiState();
            }
        }
        //pid参数改变
        private void OnPidParamChanged(object sender, TextChangedEventArgs e)
        {
            // 更新PID参数
            UpdatePidParamsFromUi();
        }
        //过程参数变更
        private void    OnProcessParamChanged(object sender, TextChangedEventArgs e)
        {
            // 更新过程参数
            UpdateProcessParamsFromUi();
        }

        // 自动整定逻辑
        // 添加字段用于跟踪整定状态
        private bool _isAutoTuning = false;
        private CancellationTokenSource _autoTuneCts;
        //    /// <summary>
        //    ///自动整定逻辑
        //    /// </summary>
        //    private async void OnAutoTuneClicked(object sender, EventArgs e)
        //    {
        //        // 如果正在整定中，则结束整定
        //        if (_isAutoTuning)
        //        {
        //            _autoTuneCts?.Cancel();
        //            return;
        //        }

        //        // 自动整定逻辑
        //        await DisplayAlert("自动整定", "开始自动整定参数...", "确定");

        //        // 检查系统是否处于安全状态
        //        if (_currentLevel < 10 || _currentLevel > 90)
        //        {
        //            await DisplayAlert("安全警告", "当前液位超出安全范围(10%-90%)，无法进行自动整定", "确定");
        //            return;
        //        }

        //        // 更新按钮状态
        //        AutoTuneButton.Text = "结束整定";
        //        AutoTuneStatusLabel.Text = "自动整定中...";
        //        AutoTuneStatusLabel.IsVisible = true;
        //      //  AutoTuneIndicator.IsVisible = true;
        //     //   AutoTuneIndicator.IsRunning = true;

        //        _isAutoTuning = true;
        //        _autoTuneCts = new CancellationTokenSource();

        //        // 保存当前状态
        //        double originalSetpoint = _setpoint;
        //        bool wasRunning = _isRunning;
        //        bool wasAutoMode = _isAutoMode;
        //        double originalValve = _inflowValve;

        //        // 暂停当前控制
        //        _isRunning = false;
        //        _simulationTimer.Stop();

        //        // 切换到手动模式
        //        _isAutoMode = false;
        //        // ManualControlPanel.IsVisible = true;

        //        // 执行安全阶跃测试
        //        double safeStepSize = Math.Min(15, Math.Min(100 - _inflowValve, _inflowValve));
        //        safeStepSize = Math.Max(5, safeStepSize * 0.2); // 限制在5%-15%范围内

        //        try
        //        {
        //            // 显示整定过程提示
        //            AutoTuneStatusLabel.Text = "执行正向阶跃测试...";

        //            // 执行正向阶跃测试
        //            var positiveResult = await SingleStepTest(safeStepSize, "正向阶跃测试", _autoTuneCts.Token);

        //            // 检查是否被取消
        //            if (_autoTuneCts.IsCancellationRequested) return;

        //            AutoTuneStatusLabel.Text = "等待系统稳定...";

        //            // 等待系统稳定
        //            await Task.Delay(TimeSpan.FromSeconds(15), _autoTuneCts.Token);

        //            // 检查是否被取消
        //            if (_autoTuneCts.IsCancellationRequested) return;

        //            AutoTuneStatusLabel.Text = "执行负向阶跃测试...";

        //            // 执行负向阶跃测试
        //            var negativeResult = await SingleStepTest(-safeStepSize, "负向阶跃测试", _autoTuneCts.Token);

        //            // 检查是否被取消
        //            if (_autoTuneCts.IsCancellationRequested) return;

        //            AutoTuneStatusLabel.Text = "分析测试结果...";

        //            // 计算平均参数
        //            double avgK = (positiveResult.K + negativeResult.K) / 2;
        //            double avgL = (positiveResult.L + negativeResult.L) / 2;
        //            double avgT = (positiveResult.T + negativeResult.T) / 2;

        //            // 使用Ziegler-Nichols方法计算PID参数
        //            _mainPid.Kp = (1.35 / avgK) * (avgT / avgL);
        //            _mainPid.Ti = 2.5 * avgL;
        //            _mainPid.Td = 0.37 * avgL;

        //            // 更新UI显示
        //            KpEntry.Text = _mainPid.Kp.ToString("F1");
        //            TiEntry.Text = _mainPid.Ti.ToString("F1");
        //            TdEntry.Text = _mainPid.Td.ToString("F1");

        //            // 显示整定结果
        //            AutoTuneStatusLabel.Text = "整定完成!";
        //            await DisplayAlert("自动整定完成",
        //                $"参数整定完成:\nKp={_mainPid.Kp:F1}\nTi={_mainPid.Ti:F1}\nTd={_mainPid.Td:F1}", "确定");
        //        }
        //        catch (OperationCanceledException)
        //        {
        //            await DisplayAlert("自动整定", "整定过程已取消", "确定");
        //        }
        //        catch (Exception ex)
        //        {
        //            await DisplayAlert("自动整定错误", $"自动整定过程中发生错误: {ex.Message}", "确定");
        //        }
        //        finally
        //        {
        //            // 恢复原始状态
        //            _inflowValve = originalValve;
        //            ManualValveSlider.Value = _inflowValve;
        //            _setpoint = originalSetpoint;
        //            _mainPid.Setpoint = _setpoint;
        //            _isAutoMode = wasAutoMode;
        //            _isAutoTuning = false;

        //            // 恢复按钮状态
        //            AutoTuneButton.Text = "自动整定";
        //            AutoTuneStatusLabel.IsVisible = false;
        //            //AutoTuneIndicator.IsVisible = false;
        //           // AutoTuneIndicator.IsRunning = false;

        //            if (wasRunning)
        //            {
        //                _isRunning = true;
        //                _simulationTimer.Start();
        //            }

        //            _autoTuneCts?.Dispose();
        //            _autoTuneCts = null;
        //        }
        //    }


        //    /// <summary>
        //    /// 执行安全阶跃测试（双向测试）
        //    /// </summary>
        //    private async Task<List<(double K, double L, double T)>> PerformSafeStepTest(double stepSize)
        //    {
        //        var results = new List<(double K, double L, double T)>();

        //        // 正向阶跃测试
        //        results.Add(await SingleStepTest(stepSize, "正向阶跃测试", _autoTuneCts.Token));

        //        // 等待系统稳定
        //        await Task.Delay(TimeSpan.FromSeconds(15));

        //        // 负向阶跃测试
        //        results.Add(await SingleStepTest(-stepSize, "负向阶跃测试", _autoTuneCts.Token));

        //        return results;
        //    }

        //    /// <summary>
        //    /// 执行单次阶跃测试
        //    /// </summary>
        //    private async Task<(double K, double L, double T)> SingleStepTest(double stepSize, string testName, CancellationToken cancellationToken)
        //    {
        //        // 记录初始状态
        //        double startTime = _simulationTime;
        //        double initialLevel = _currentLevel;
        //        double initialValve = _inflowValve;

        //        // 应用阶跃变化
        //        _inflowValve = initialValve + stepSize;
        //        ManualValveSlider.Value = _inflowValve;

        //        // 创建数据收集列表
        //        var responseData = new List<ObservablePoint>();

        //        // 开始测试
        //        bool isTesting = true;
        //        int safetyCounter = 0;
        //        const int maxIterations = 60; // 30秒测试 (500ms * 60)

        //        while (isTesting && safetyCounter < maxIterations)
        //        {
        //            // 更新系统
        //            UpdateTankLevel();
        //            // 更新UI状态
        //            Device.BeginInvokeOnMainThread(() =>
        //            {
        //                UpdateUiState();
        //                UpdateChartData();
        //            });

        //            // 记录数据点
        //            responseData.Add(new ObservablePoint(_simulationTime, _currentLevel));

        //            // 检查安全边界
        //            if (_currentLevel < 5 || _currentLevel > 95)
        //            {
        //                await DisplayAlert("安全警告", $"{testName}中液位超出安全范围，测试中止", "确定");
        //                break;
        //            }

        //            // 检查稳态 (连续5次变化小于0.5%)
        //            if (responseData.Count > 10)
        //            {
        //                double currentChange = Math.Abs(_currentLevel - (responseData[responseData.Count - 5].Y ?? 0));
        //                if (currentChange < 0.5)
        //                {
        //                    isTesting = false;
        //                }
        //            }

        //            // 等待下一次更新
        //            try
        //            {
        //                // 使用带取消令牌的Delay
        //                await Task.Delay(500, cancellationToken);
        //            }
        //            catch (TaskCanceledException)
        //            {
        //                break; // 捕获取消异常立即退出
        //            }
        //            safetyCounter++;
        //            _simulationTime += TimeStep;
        //        }
        //        // 检查是否被取消
        //        if (cancellationToken.IsCancellationRequested)
        //        {
        //            throw new OperationCanceledException();
        //        }

        //        // 分析响应曲线
        //        return AnalyzeStepResponse(responseData, startTime, stepSize);
        //    }

        //    /// <summary>
        //    /// 改进的阶跃响应分析器
        //    /// </summary>
        //    public static (double K, double L, double T) AnalyzeStepResponse(
        //IList<ObservablePoint> data,
        //double stepTime,
        //double stepAmplitude)
        //    {
        //        if (data == null || data.Count < 10 || Math.Abs(stepAmplitude) < 1e-5)
        //            return (1, 10, 2);

        //        try
        //        {
        //            // 1. 阶跃前稳态均值 (最后5个点)
        //            double preValue = data.Take(5).Average(p => p.Y ?? 0);

        //            // 2. 阶跃后的稳态均值 (最后5个点)
        //            double postValue = data.Skip(data.Count - 5).Average(p => p.Y ?? preValue);

        //            double deltaY = postValue - preValue;
        //            if (Math.Abs(deltaY) < 1e-5) return (1, 10, 2);

        //            double K = deltaY / stepAmplitude;

        //            // 3. 找到响应起始点 (10%变化点)
        //            double threshold = preValue + 0.1 * deltaY;
        //            ObservablePoint startPoint = null;

        //            for (int i = 0; i < data.Count; i++)
        //            {
        //                if (deltaY > 0 ? (data[i].Y >= threshold) : (data[i].Y <= threshold))
        //                {
        //                    startPoint = data[i];
        //                    break;
        //                }
        //            }

        //            // 修正类型转换错误 - 添加显式类型转换
        //            double startTime = startPoint?.X ?? stepTime;
        //            double L = Math.Max(0.1, (startTime - stepTime));

        //            // 4. 计算时间常数T (63.2%变化点)
        //            double targetValue = preValue + 0.632 * deltaY;
        //            ObservablePoint tPoint = null;

        //            for (int i = 0; i < data.Count; i++)
        //            {
        //                if (deltaY > 0 ? (data[i].Y >= targetValue) : (data[i].Y <= targetValue))
        //                {
        //                    tPoint = data[i];
        //                    break;
        //                }
        //            }

        //            double tTime = tPoint?.X ?? (startTime + 5);
        //            double T = Math.Max(1.0, (tTime - startTime));

        //            // 限制参数范围
        //            K = Math.Clamp(K, 0.1, 10);
        //            L = Math.Clamp(L, 0.1, 20);
        //            T = Math.Clamp(T, 1, 50);

        //            return (Math.Round(K, 3), Math.Round(L, 3), Math.Round(T, 3));
        //        }
        //        catch
        //        {
        //            return (1, 10, 2);
        //        }
        //    }


        // 优化版自动整定逻辑，支持 Ziegler-Nichols、Cohen-Coon、Lambda 法
        // 核心：更准确地估计 K、L、T，并自动选择最佳 PID 参数

        // ======================== 自动整定入口 ========================
        private async void OnAutoTuneClicked(object sender, ToggledEventArgs e)
        {
            if (!_isRunning)
            {
                //await DisplayAlert("提示", "请先启动系统运行，然后再进行自动整定", "确定");
                AutoTuneButton.IsToggled = false; // 自动关闭
                return;
            }


            if (e.Value)  // 开启自动整定
            {
                if (_isAutoTuning) return;

                await DisplayAlert("自动整定", "开始自动整定参数...", "确定");

                if (_currentLevel < 10 || _currentLevel > 90)
                {
                    await DisplayAlert("安全警告", "当前液位超出安全范围(10%-90%)，无法进行自动整定", "确定");
                    AutoTuneButton.IsToggled = false;  // 复位
                    return;
                }

                _isAutoTuning = true;
                _autoTuneCts = new CancellationTokenSource();

                try
                {
                    var results = await PerformSafeStepTest(ComputeSafeStepSize());

                    var avgK = results.Average(r => r.K);
                    var avgL = results.Average(r => r.L);
                    var avgT = results.Average(r => r.T);

                    var zn = CalculateZieglerNichols(avgK, avgL, avgT);
                    var cc = CalculateCohenCoon(avgK, avgL, avgT);
                    var lambda = CalculateLambda(avgK, avgL, avgT);

                    var best = AutoTuneSelectBest(new[] { zn, cc, lambda });

                    _mainPid.Kp = best.Kp;
                    _mainPid.Ti = best.Ti;
                    _mainPid.Td = best.Td;

                    KpEntry.Text = best.Kp.ToString("F1");
                    TiEntry.Text = best.Ti.ToString("F1");
                    TdEntry.Text = best.Td.ToString("F1");

                    await DisplayAlert("自动整定完成",
                        $"最佳参数:\nKp = {best.Kp:F1}\nTi = {best.Ti:F1}\nTd = {best.Td:F1}", "确定");
                }
                catch (OperationCanceledException)
                {
                    await DisplayAlert("自动整定", "整定过程已取消", "确定");
                }
                finally
                {
                    _isAutoTuning = false;
                    _autoTuneCts?.Dispose();
                    _autoTuneCts = null;
                    AutoTuneButton.IsToggled = false;  // 自动切回“停止”状态
                    RestoreSystemState();
                }
            }
            else  // 关闭自动整定
            {
                if (_isAutoTuning)
                {
                    _autoTuneCts?.Cancel();
                    _isAutoTuning = false;
                }
            }
        }

        // ======================== 阶跃测试和分析优化 ========================
        private async Task<List<(double K, double L, double T)>> PerformSafeStepTest(double stepSize)
        {
            var results = new List<(double K, double L, double T)>();

            results.Add(await SingleStepTest(stepSize, "正向阶跃", _autoTuneCts.Token));
            await Task.Delay(15000);
            results.Add(await SingleStepTest(-stepSize, "负向阶跃", _autoTuneCts.Token));

            return results;
        }

        private async Task<(double K, double L, double T)> SingleStepTest(double stepSize, string testName, CancellationToken token)
        {
            var data = new List<ObservablePoint>();
            double startLevel = _currentLevel;

            _inflowValve += stepSize;
            ManualValveSlider.Value = _inflowValve;

            for (int i = 0; i < 80; i++)
            {
                UpdateTankLevel();
                Device.BeginInvokeOnMainThread(UpdateUiState);
                data.Add(new ObservablePoint(_simulationTime, _currentLevel));
                _simulationTime += TimeStep;
                if (token.IsCancellationRequested) throw new OperationCanceledException();
                await Task.Delay(500, token);
            }

            return AnalyzeStepResponse(data, stepSize);
        }
        //阶跃响应分析器
        private (double K, double L, double T) AnalyzeStepResponse(IList<ObservablePoint> data, double stepAmplitude)
        {
            double y0 = data.First().Y ?? 0;
            double yEnd = data.Last().Y ?? y0;
            double deltaY = yEnd - y0;

            double K = deltaY / stepAmplitude;
            if (K <= 0.01 || double.IsNaN(K) || double.IsInfinity(K))
                K = 1; // 安全默认值

            double y10 = y0 + 0.1 * deltaY;
            double y63 = y0 + 0.632 * deltaY;

            double t0 = data.FirstOrDefault()?.X ?? 0;
            double t10 = data.FirstOrDefault(p => (p.Y ?? 0) >= y10)?.X ?? t0;
            double t63 = data.FirstOrDefault(p => (p.Y ?? 0) >= y63)?.X ?? (t10 + 5);

            double L = Math.Max(0.1, t10 - t0);
            double T = Math.Max(1, t63 - t10);

            if (L > T)
            {
                L = Math.Max(0.1, L);
                T = Math.Max(L + 0.5, T); // T 应大于 L
            }
            

            // 限制范围
            K = Math.Clamp(K, 0.1, 20);
            L = Math.Clamp(L, 0.1, 20);
            T = Math.Clamp(T, 1.0, 60);

            return (Math.Round(K, 3), Math.Round(L, 3), Math.Round(T, 3));
        }

        // ======================== PIDzhengding方法 ========================
        private (double Kp, double Ti, double Td) CalculateZieglerNichols(double K, double L, double T)
        {
            if (K <= 0.01 || L <= 0.01 || T <= 0.01)
                return (1.0, 10.0, 1.0); // 防止异常

            
            double Kp = (1.35 / K) * (T / L);
            double Ti = 2.5 * L;
            double Td = 0.37 * L;

            // 限制输出范围
            Kp = Math.Clamp(Kp, 0.1, 50);
            Ti = Math.Clamp(Ti, 0.5, 300);
            Td = Math.Clamp(Td, 0.0, 100);

            return (Kp, Ti, Td);
        }

        private (double Kp, double Ti, double Td) CalculateCohenCoon(double K, double L, double T)
        {
            if (K <= 0.01 || L <= 0.01 || T <= 0.01)
                return (1.0, 10.0, 1.0); // 防止异常
            double R = L / T;
            double Kp = (1 / K) * ((1.35 + 0.27 * R) / (R + 0.6));
            double Ti = L * ((2.5 + 0.6 * R) / (R + 0.6));
            double Td = L * ((0.37 - 0.25 * R) / (R + 0.6));
            Kp = Math.Clamp(Kp, 0.1, 50);
            Ti = Math.Clamp(Ti, 0.5, 300);
            Td = Math.Clamp(Td, 0.0, 100);

            return (Kp, Ti, Td);

        }

        private (double Kp, double Ti, double Td) CalculateLambda(double K, double L, double T)
        {
            if (K <= 0.01 || L <= 0.01 || T <= 0.01)
                return (1.0, 10.0, 1.0); // 防止异常
            double lambda = 3 * L;
            double Kp = (lambda / (K * (T + L)));
            double Ti = lambda;
            double Td = lambda / 2;

            return (Kp, Ti, Td);
        }

        // ======================== 最优参数评估 ========================
        private (double Kp, double Ti, double Td) AutoTuneSelectBest(IEnumerable<(double Kp, double Ti, double Td)> candidates)
        {
            // 过滤掉 Kp<=0 的候选
            var validCandidates = candidates.Where(p => p.Kp > 0 && p.Ti > 0 && p.Td >= 0).ToList();

            if (!validCandidates.Any())
            {
                // 全部无效，使用默认值
                return (1.0, 10.0, 1.0);
            }


            // return validCandidates.OrderBy(p => p.Kp).First(); // 简单策略：选择 Kp 最小的
            // 综合评分：偏向较小的Kp、合理范围的 Ti、Td
            return validCandidates
                .Select(p => new
                {
                    Params = p,
                    //Score = p.Kp * 1.0 + p.Ti * 0.2 + p.Td * 0.1
                    Score = p.Kp * 1.0 + p.Ti * 0.5 + p.Td * 0.1
                })
                .OrderBy(p => p.Score)
                .First().Params;
        }

        // ======================== 辅助 ========================
        private double ComputeSafeStepSize() => Math.Clamp(_inflowValve * 0.2, 5, 15);

        private void RestoreSystemState()
        {
            _isAutoTuning = false;
             //AutoTuneButton.Text = "自动整定";
            _autoTuneCts?.Dispose();
            _autoTuneCts = null;
        }







        // 阶跃测试：临时改变设定值
        private void OnStepTestClicked(object sender, EventArgs e)
        {
            // 阶跃测试：临时改变设定值
            double originalSetpoint = _setpoint;
            _setpoint = _setpoint > 50 ? 40 : 70; // 切换设定值

            // 5秒后恢复原设定值
            Device.StartTimer(TimeSpan.FromSeconds(5), () =>
            {
                _setpoint = originalSetpoint;
                _mainPid.Setpoint = _setpoint;
                SetpointEntry.Text = _setpoint.ToString("F0");
                return false; // 停止定时器
            });
        }

 
        // 激活扰动
                                                   
        private bool _isDisturbanceActive = false;
        private double _disturbanceMagnitude = 2.0; // 扰动幅度 (%)

        // 修改扰动按钮点击事件
        private void OnDisturbanceClicked(object sender, EventArgs e)
        {
            if (!_isDisturbanceActive)
            {
                // 激活扰动
                _isDisturbanceActive = true;
                DisturbanceButton.Text = "停止扰动";
                DisturbanceButton.BackgroundColor = Color.FromArgb("#EF4444");
                
            }
            else
            {
                // 停止扰动
                _isDisturbanceActive = false;
                DisturbanceButton.Text = "添加扰动";
                DisturbanceButton.BackgroundColor = Color.FromArgb("#EC407A");
            }

            UpdateUiState();
        }
      

        //重置按钮点击事件
        private void OnResetClicked(object sender, EventArgs e)
        {
            // 重置系统
            ResetSystem();
        }

        // ======================== 模拟逻辑核心 ========================
        private void OnSimulationTimerElapsed(object sender, ElapsedEventArgs e)
        {
            if (!_isRunning) return;

            // 更新仿真时间
            //_simulationTime += TimeStep;
            _simulationTime++;
            // 计算当前扰动 (如果有)
            double disturbance = 0;
            if (_disturbanceActive)
            {
                disturbance = DisturbanceMagnitude;

                // 检查是否结束扰动
                if (_simulationTime - _disturbanceStartTime > DisturbanceDuration)
                {
                    _disturbanceActive = false;
                }
            }

            // 计算阀门开度 (自动/手动模式)
            if (_isAutoMode)
            {
                if (_isCascadeMode)
                {
                    // 串级控制模式
                    _secondaryPid.Setpoint = _mainPid.Compute(_currentLevel);
                    _inflowValve = _secondaryPid.Compute(_currentLevel + disturbance);
                }
                else
                {
                    // 单回路控制模式
                    _inflowValve = _mainPid.Compute(_currentLevel + disturbance);
                }
            }
            else
            {
                // 手动模式：阀门开度由滑块控制
                _inflowValve = ManualValveSlider.Value;
            }

            // 物理模型更新液位
            UpdateTankLevel();

            // 更新性能指标
            UpdatePerformanceMetrics();

            // 更新UI (必须在主线程执行)
            Device.BeginInvokeOnMainThread(() =>
            {
                UpdateChartData();
                UpdateUiState();
            });
        }
        // 简化水箱模型
        private void UpdateTankLevel()
        {
            // 简化水箱模型
            double inflow = _inflowValve / 100.0 * _maxInflow;
            double outflow = _outflowValve / 100.0 * _outflowRate;

            // 液位变化 = (进水 - 出水) * 时间步长 / 截面积
            double levelChange = (inflow - outflow) * TimeStep / _tankArea;

            // 添加随机噪声
            var random = new Random();
            double noise = (random.NextDouble() - 0.5) * 2 * _noiseAmplitude;

           
           // 添加扰动（如果激活）
            double disturbance = 0;
            if (_isDisturbanceActive)
            {
                // 生成随机扰动值（-2% 到 +2%）
                disturbance = (random.NextDouble() - 0.5) * 2 * _disturbanceMagnitude;
            }

            // 更新液位 (0-100%)
            _currentLevel = Math.Clamp(_currentLevel + levelChange + noise + disturbance, 0, 100);

            // 更新平衡液位 (用于显示)
            _balanceLevel = Math.Clamp(_balanceLevel + levelChange, 0, 100);
        }
        //过程参数变化更新计算
        private void UpdatePerformanceMetrics()
        {
            double error = _setpoint - _currentLevel;
            double absError = Math.Abs(error);

            // 积分指标
            _iae += absError * TimeStep;
            _ise += error * error * TimeStep;
            _itae += _simulationTime * absError * TimeStep;

            // 计算上升时间 (首次达到90%设定值)
            if (double.IsNaN(_riseTime) && _currentLevel >= 0.9 * _setpoint)
            {
                _riseTime = _simulationTime;
            }

            // 计算超调量 (最大值超过设定值的百分比)
            if (_currentLevel > _setpoint)
            {
                double currentOvershoot = (_currentLevel - _setpoint) / _setpoint * 100;
                if (currentOvershoot > _overshoot)
                {
                    _overshoot = currentOvershoot;
                }
            }

            // 计算调节时间 (保持在设定值±2%范围内)
            if (double.IsNaN(_settlingTime) && Math.Abs(error) <= 0.02 * _setpoint)
            {
                _settlingTime = _simulationTime;
            }
        }

        // ======================== UI更新方法 ========================
        private void UpdateUiState()
        {
            // 更新液位显示
            CurrentLevelLabel.Text = $"{_currentLevel:F0}%";
           // LevelProgressBar.Progress = _currentLevel / 100.0;

            // 更新阀门显示
            InflowValveLabel.Text = $"{_inflowValve:F0}%";
            OutflowValveLabel.Text = $"{_outflowValve:F0}%";
            
            // 更新设定值和平衡液位
            SetpointLabel.Text = $"{_setpoint:F0}%";
            BalanceLevelLabel.Text = $"{_balanceLevel:F0}%";

            // 更新实时数值标签
           // PvValueLabel.Text = $"液位: {_currentLevel:F1}%";
            //SvValueLabel.Text = $"设定: {_setpoint:F1}%";
            //MvValueLabel.Text = $"进水阀: {_inflowValve:F1}%";

            // 更新性能指标
            RiseTimeLabel.Text = double.IsNaN(_riseTime) ? "--" : $"{_riseTime:F1}s";
            SettlingTimeLabel.Text = double.IsNaN(_settlingTime) ? "--" : $"{_settlingTime:F1}s";
            OvershootLabel.Text = double.IsNaN(_overshoot) ? "--" : $"{_overshoot:F1}%";
            IaeLabel.Text = $"{_iae:F1}";
            IseLabel.Text = $"{_ise:F1}";
            ItaeLabel.Text = $"{_itae:F1}";
        }

        // 修改UpdateChartData方法
        private void UpdateChartData()
        {
            // 添加新数据点 (使用 ObservablePoint)
            _pvData.Add(new ObservablePoint(_simulationTime, _currentLevel));
            _svData.Add(new ObservablePoint(_simulationTime, _setpoint));
            _mvData.Add(new ObservablePoint(_simulationTime, _inflowValve));

            // 时间区间：显示 simulationTime - 120 ~ simulationTime + 2
            double minX = Math.Max(0, _simulationTime - 120);
            double maxX = _simulationTime ;

            if (PidChart.XAxes.FirstOrDefault() is Axis timeAxis)
            {
                timeAxis.MinLimit = minX;
                timeAxis.MaxLimit = maxX;
            }

            // 同时移除过时的数据
            while (_pvData.Count > 0 && _pvData[0].X < minX)
            {
                _pvData.RemoveAt(0);
                _svData.RemoveAt(0);
                _mvData.RemoveAt(0);
            }

            // 强制图表重绘
            // PidChart.Update();
        }

        // 5. 修改 ResetChartData 方法
        private void ResetChartData()
        {
            _pvData.Clear();
            _svData.Clear();
            _mvData.Clear();

            // 添加初始点 (使用 ObservablePoint)
            _pvData.Add(new ObservablePoint(0, _currentLevel));
            _svData.Add(new ObservablePoint(0, _setpoint));
            _mvData.Add(new ObservablePoint(0, _inflowValve));

            // 重置X轴范围
            if (PidChart.XAxes.FirstOrDefault() is Axis timeAxis)
            {
                timeAxis.MinLimit = 0;
                timeAxis.MaxLimit = 30; // 初始显示30秒范围
            }

            // 强制刷新图表
           // PidChart.Update();
        }

        // ======================== 辅助方法 ========================
        //参数页面切换按钮效果
        private void ShowParamCard(Frame cardToShow)
        {
            //PidParamsCard.IsVisible = cardToShow == PidParamsCard;
            //ProcessParamsCard.IsVisible = cardToShow == ProcessParamsCard;

            //// 更新按钮样式
            //PidTabButton.TextColor = cardToShow == PidParamsCard ?
            //    Color.FromArgb("#3B82F6") : Color.FromArgb("#4B5563");
            //ProcessTabButton.TextColor = cardToShow == ProcessParamsCard ?
            //    Color.FromArgb("#3B82F6") : Color.FromArgb("#4B5563");
            PidParamsCard.IsVisible = cardToShow == PidParamsCard;
            ProcessParamsCard.IsVisible = cardToShow == ProcessParamsCard;

            // 更新按钮样式 - 更协调的视觉设计
            PidTabButton.BackgroundColor = cardToShow == PidParamsCard ?
                Color.FromArgb("#3B82F6") : Color.FromArgb("Transparent");
            PidTabButton.TextColor = cardToShow == PidParamsCard ?
                Colors.White : Color.FromArgb("#94A3B8");
            PidTabButton.FontAttributes = cardToShow == PidParamsCard ?
                FontAttributes.Bold : FontAttributes.None;

            ProcessTabButton.BackgroundColor = cardToShow == ProcessParamsCard ?
                Color.FromArgb("#3B82F6") : Color.FromArgb("Transparent");
            ProcessTabButton.TextColor = cardToShow == ProcessParamsCard ?
                Colors.White : Color.FromArgb("#94A3B8");
            ProcessTabButton.FontAttributes = cardToShow == ProcessParamsCard ?
                FontAttributes.Bold : FontAttributes.None;
        }

        private void UpdatePidParamsFromUi()
        {
            if (double.TryParse(KpEntry.Text, out double kp)) _mainPid.Kp = kp;
            if (double.TryParse(TiEntry.Text, out double ti)) _mainPid.Ti = ti;
            if (double.TryParse(TdEntry.Text, out double td)) _mainPid.Td = td;
            if (double.TryParse(OutputLimitEntry.Text, out double ol)) _mainPid.OutputMax = ol;
            if (double.TryParse(FilterEntry.Text, out double n)) _mainPid.N = n;
            if (double.TryParse(DeadbandEntry.Text, out double dh)) _mainPid.Deadband = dh;
        }

        private void UpdateProcessParamsFromUi()
        {
            if (double.TryParse(TankAreaEntry.Text, out double area)) _tankArea = area;
            if (double.TryParse(MaxInflowEntry.Text, out double maxIn)) _maxInflow = maxIn;
            if (double.TryParse(OutflowRateEntry.Text, out double outRate)) _outflowRate = outRate;
            if (double.TryParse(SetpointEntry.Text, out double setpoint))
            {
                _setpoint = setpoint;
                _mainPid.Setpoint = _setpoint;
            }
            if (double.TryParse(NoiseEntry.Text, out double noise)) _noiseAmplitude = noise;
        }
        //重置系统参数
        private void ResetSystem()
        {
            // 停止模拟
            _simulationTimer.Stop();
            _isRunning = false;
            RunToggle.IsToggled = false;

            // 重置状态变量
            _currentLevel = 50;
            _inflowValve = 50;
            _setpoint = 60;
            _simulationTime = 0;
            _disturbanceActive = false;


            _isDisturbanceActive = false;
            DisturbanceButton.Text = "添加扰动";
            DisturbanceButton.BackgroundColor = Color.FromArgb("#EC407A");

            // 恢复原始流速
            _maxInflow = double.Parse(MaxInflowEntry.Text);
            _outflowRate = double.Parse(OutflowRateEntry.Text);


            // 重置PID控制器
            _mainPid.Reset();
            _secondaryPid.Reset();

            // 重置性能指标
            ResetPerformanceMetrics();

            // 重置图表
            ResetChartData();

            // 更新UI
            UpdateUiState();
            Device.BeginInvokeOnMainThread(UpdateChartData);
        }

        private void ResetPerformanceMetrics()
        {
            _riseTime = double.NaN;
            _settlingTime = double.NaN;
            _overshoot = double.NaN;
            _iae = 0;
            _ise = 0;
            _itae = 0;
        }


    }

    // ======================== PID控制器实现 ========================
    //public class PidController
    //{
    //    // PID参数
    //    public double Kp { get; set; } = 1.0;       // 比例增益
    //    public double Ti { get; set; } = double.MaxValue; // 积分时间 (秒)
    //    public double Td { get; set; } = 0.0;        // 微分时间 (秒)
    //    public double OutputMin { get; set; } = 0;    // 输出下限
    //    public double OutputMax { get; set; } = 100;  // 输出上限

    //    public double N { get; set; } = 10.0;       // 微分滤波系数（常用于带限微分器）
    //    public double Deadband { get; set; } = 0.5; // 死区宽度

    //    private double _lastDerivative = 0.0;       // 上次滤波后的导数
    //    private double _lastProcessValue = 0.0;     // 上次测量值（用于导数计算）


    //    // 状态变量
    //    private double _setpoint = 0;                // 设定值
    //    private double _prevError = 0;               // 上一次误差
    //    private double _integral = 0;                // 积分项累积
    //    private readonly Stopwatch _dtTimer = new(); // 计算时间间隔

    //    public double Setpoint
    //    {
    //        get => _setpoint;
    //        set
    //        {
    //            // 设定值变化时重置积分项 (防积分饱和)
    //            if (Math.Abs(value - _setpoint) > 0.1)
    //            {
    //                _integral = 0;
    //            }
    //            _setpoint = value;
    //        }
    //    }

    //    public PidController()
    //    {
    //        _dtTimer.Start();
    //    }

    //    public double Compute(double processValue)
    //    {
    //        // 计算时间增量 (秒)
    //        double dt = _dtTimer.Elapsed.TotalSeconds;
    //        _dtTimer.Restart();

    //        // 确保时间增量合理
    //        if (dt <= 0 || dt > 1.0) dt = 0.1;

    //        // 计算误差
    //        double error = _setpoint - processValue;
           
    //        // 🔸死区处理（忽略小误差）
    //        if (Math.Abs(error) < Deadband)
    //            error = 0;

    //        // 比例项
    //        double proportional = Kp * error;

    //        // 积分项 (避免积分饱和)
    //        _integral += error * dt;
    //        double integralTerm = (Ti > 0) ? Kp / Ti * _integral : 0;

    //        // 微分项 (带滤波)
    //        // double derivative = Td > 0 ?
    //        //     Kp * Td * (error - _prevError) / dt : 0;

    //        double derivativeTerm = 0;
    //        if (Td > 0 && dt > 0)
    //        {
    //            // 计算导数（相位领先项）
    //            double derivativeRaw = (_lastProcessValue - processValue) / dt;

    //            // 一阶低通滤波（近似实现 s / (Ts + 1)）
    //            _lastDerivative = (_lastDerivative * (1 - N * dt) + N * derivativeRaw * dt) / (1 + N * dt);

    //            derivativeTerm = Kp * Td * _lastDerivative;
    //        }
    //        _lastProcessValue = processValue;

    //        // 计算PID输出
    //        double output = proportional + integralTerm + derivativeTerm;

    //        // 保存当前误差用于下次计算
    //        _prevError = error;

    //        // 输出限幅
    //        return Math.Clamp(output, OutputMin, OutputMax);
    //    }

    //    public void Reset()
    //    {
    //        _prevError = 0;
    //        _integral = 0;
    //        _dtTimer.Restart();
    //    }
    //}




public class PidController
    {
        // PID参数
        public double Kp { get; set; } = 1.0;
        public double Ti { get; set; } = double.MaxValue;
        public double Td { get; set; } = 0.0;
        public double OutputMin { get; set; } = 0;
        public double OutputMax { get; set; } = 100;
        public double N { get; set; } = 10.0;
        public double Deadband { get; set; } = 0.5;

        // 安全增强参数
        public double SafetyDeviationRatio { get; set; } = 0.10;      // PV偏离SV百分比阈值
        public double CorrectionStep { get; set; } = 5.0;              // 强制反向修正步长
        public double MaxRampRatePerSecond { get; set; } = 20.0;       // MV最大变化速率（单位每秒）

        private double _lastDerivative = 0.0;
        private double _lastProcessValue = 0.0;
        private double _lastOutput = 0.0;

        private double _setpoint = 0;
        private double _prevError = 0;
        private double _integral = 0;
        private readonly Stopwatch _dtTimer = new();

        public double Setpoint
        {
            get => _setpoint;
            set
            {
                if (Math.Abs(value - _setpoint) > 0.1)
                    _integral = 0;
                _setpoint = value;
            }
        }

        public PidController()
        {
            _dtTimer.Start();
        }

        public double Compute(double processValue)
        {
            double dt = _dtTimer.Elapsed.TotalSeconds;
            _dtTimer.Restart();
            if (dt <= 0 || dt > 1.0) dt = 0.1;

            double error = _setpoint - processValue;
            if (Math.Abs(error) < Deadband)
                error = 0;

            double proportional = Kp * error;

            // 抗积分饱和机制（仅在输出未饱和时更新积分）
            double tentativeOutput = proportional + (Ti > 0 ? Kp / Ti * _integral : 0) + _lastDerivative;
            bool outputWouldSaturate = tentativeOutput <= OutputMin || tentativeOutput >= OutputMax;
            if (!outputWouldSaturate && Ti < double.MaxValue)
                _integral += error * dt;

            double integralTerm = (Ti > 0) ? Kp / Ti * _integral : 0;

            // 微分项计算（滤波后）
            double derivativeTerm = 0;
            if (Td > 0 && dt > 0)
            {
                double derivativeRaw = (_lastProcessValue - processValue) / dt;
                _lastDerivative = (_lastDerivative * (1 - N * dt) + N * derivativeRaw * dt) / (1 + N * dt);
                derivativeTerm = Kp * Td * _lastDerivative;
            }
            _lastProcessValue = processValue;

            double output = proportional + integralTerm + derivativeTerm;

            // 安全偏差反向修正机制
            // 📌 软逻辑参数（可设定为属性供外部设置）
            double rampDownRate = 40.0;  // 单位/s，向 0 缓降速度
            double criticalLowThresholdRatio = 0.15; // 低于设定值的15%
            double criticalLowThreshold = Setpoint * criticalLowThresholdRatio;

            double upperSafetyRatio = 1.10; // PV 高于 SV 的百分比界限

            // 💡 强制向 0 缓降（液位高过上限，主动减少 MV）
            if (processValue > Setpoint * upperSafetyRatio)
            {
                output = Math.Max(output - rampDownRate * dt, OutputMin);
            }
            if (processValue > Setpoint *1.5)
            {
                output = OutputMin;
            }

            // 💡 低液位保护（强制最大输出，全开）
            if (processValue < criticalLowThreshold)
            {
                output = OutputMax; // 全开补液，防止干涸或断流
            }



            // 输出斜率限制（软启动）
            double maxChange = MaxRampRatePerSecond * dt;
            output = Math.Clamp(output, _lastOutput - maxChange, _lastOutput + maxChange);

            // 限幅保护
            output = Math.Clamp(output, OutputMin, OutputMax);

            // 状态更新
            _lastOutput = output;
            _prevError = error;

            return output;
        }

        public void Reset()
        {
            _prevError = 0;
            _integral = 0;
            _lastDerivative = 0;
            _lastOutput = 0;
            _dtTimer.Restart();
        }
    }



}



