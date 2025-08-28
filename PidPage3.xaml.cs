// PidPage3.xaml.cs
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
using LiveChartsCore.Defaults;
using System.Threading;
using System.Collections.Generic;
using System.Linq;

namespace MauiApp2.page
{
    public partial class PidPage3 : ContentPage
    {
        // 系统状态变量
        private bool _isRunning = false;
        private bool _isAutoMode = true;
        private double _prevLevel = 50; // 用于上升时间计算

        // 系统参数
        private double _currentLevel = 50;      // 当前液位 (%)
        private double _setpoint = 60;          // 设定液位 (%)
        private double _drumPressure = 10.0;    // 汽包压力 (MPa)
        private double _feedwaterFlow = 10.0;   // 给水流量 (t/h)
        private double _steamFlow = 10.0;       // 蒸汽流量 (t/h)
        private double _feedwaterValve = 50.0;  // 给水阀开度 (%)
        private double _steamValve = 50.0;      // 蒸汽阀开度 (%)
        private double _feedForwardGain = 1.2;  // 前馈增益系数

        // PID 控制器
        private readonly PidController1 _mainPid = new PidController1();       // 主控制器（液位）
        private readonly PidController1 _feedwaterPid = new PidController1();  // 副控制器（给水流量）
        private readonly PidController1 _steamPid = new PidController1();      // 蒸汽压力控制器

        // 模拟参数
        private readonly System.Timers.Timer _simulationTimer;
        private double _drumVolume = 30.0;         // 汽包容积 (m³)
        private double _maxFeedwaterFlow = 50.0;   // 最大给水流量 (t/h)
        private double _maxSteamFlow = 50.0;       // 最大蒸汽流量 (t/h)
        private double _noiseAmplitude = 0.05;     // 噪声幅值
        private double _pressureSetpoint = 10.0;   // 压力设定值 (MPa)

        // 图表数据
        private LineSeries<ObservablePoint> _levelLineSeries;
        private LineSeries<ObservablePoint> _feedwaterLineSeries;
        private LineSeries<ObservablePoint> _steamLineSeries;
        private LineSeries<ObservablePoint> _setpointLineSeries;
        private LineSeries<ObservablePoint> _pressureLineSeries;

        private readonly ObservableCollection<ObservablePoint> _levelData = new();
        private readonly ObservableCollection<ObservablePoint> _feedwaterData = new();
        private readonly ObservableCollection<ObservablePoint> _steamData = new();
        private readonly ObservableCollection<ObservablePoint> _setpointData = new();
        private readonly ObservableCollection<ObservablePoint> _pressureData = new();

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
        private bool _steamDisturbanceActive = false;
        private bool _feedwaterDisturbanceActive = false;
        private double _steamDisturbanceMagnitude = 5.0; // t/h
        private double _feedwaterDisturbanceMagnitude = 3.0; // t/h

        public PidPage3()
        {
            InitializeComponent();

            // 初始化控制器
            InitializeControllers();

            // 初始化图表
            InitializeChart();

            // 注册事件
            RegisterEvents();

            // 初始化模拟定时器
            _simulationTimer = new System.Timers.Timer(500);
            _simulationTimer.Elapsed += OnSimulationTimerElapsed;
            _simulationTimer.AutoReset = true;

            // 更新初始UI状态
            UpdateUiState();
        }

        private void InitializeControllers()
        {
            // 主控制器参数 (液位控制)
            _mainPid.Kp = 0.8;
            _mainPid.Ti = 10.0;
            _mainPid.Td = 0.5;
            _mainPid.OutputMin = 0;
            _mainPid.OutputMax = 100;
            _mainPid.Setpoint = _setpoint;

            // 给水控制器参数 (流量控制)
            _feedwaterPid.Kp = 1.2;
            _feedwaterPid.Ti = 5.0;
            _feedwaterPid.Td = 0.3;
            _feedwaterPid.OutputMin = -20;
            _feedwaterPid.OutputMax = 20;
            _feedwaterPid.Setpoint = 0; // 设定值为偏差，初始为0

            // 蒸汽控制器参数 (压力控制)
            _steamPid.Kp = 0.5;
            _steamPid.Ti = 15.0;
            _steamPid.Td = 1.0;
            _steamPid.OutputMin = 0;
            _steamPid.OutputMax = 100;
            _steamPid.Setpoint = _pressureSetpoint;
        }

        private void InitializeChart()
        {
            // 初始化图表系列
            _levelLineSeries = new LineSeries<ObservablePoint>
            {
                //Name = "汽包液位",
                Values = _levelData,
                Stroke = new SolidColorPaint(SKColor.Parse("#EF4444"), 2),
                Fill = null,
                GeometryStroke = null,
                GeometrySize = 0,
                LineSmoothness = 0.5
            };

            _feedwaterLineSeries = new LineSeries<ObservablePoint>
            {
                //Name = "给水流量",
                Values = _feedwaterData,
                Stroke = new SolidColorPaint(SKColor.Parse("#10B981"), 2),
                Fill = null,
                GeometryStroke = null,
                GeometrySize = 0,
                LineSmoothness = 0
            };

            _steamLineSeries = new LineSeries<ObservablePoint>
            {
                //Name = "蒸汽流量",
                Values = _steamData,
                Stroke = new SolidColorPaint(SKColor.Parse("#F59E0B"), 2),
                Fill = null,
                GeometryStroke = null,
                GeometrySize = 0,
                LineSmoothness = 0
            };

            _setpointLineSeries = new LineSeries<ObservablePoint>
            {
                //Name = "设定液位",
                Values = _setpointData,
                Stroke = new SolidColorPaint(SKColor.Parse("#8B5CF6"), 2),
                Fill = null,
                GeometryStroke = null,
                GeometrySize = 0,
                LineSmoothness = 0
            };

            _pressureLineSeries = new LineSeries<ObservablePoint>
            {
               // Name = "汽包压力",
                Values = _pressureData,
                Stroke = new SolidColorPaint(SKColor.Parse("#3B82F6"), 2),
                Fill = null,
                GeometryStroke = null,
                GeometrySize = 0,
                LineSmoothness = 0,
                ScalesYAt = 1 // 使用第二个Y轴
            };

            // 配置坐标轴
            var timeAxis = new Axis
            {
                Labeler = value => value.ToString("F0") + "s",
                MinStep = 5,
                TextSize = 12,
                //Name = "时间",
                NameTextSize = 14,
                MinLimit = 0,
                MaxLimit = 30,
                LabelsPaint = new SolidColorPaint(SKColors.White)
            };

            var levelAxis = new Axis
            {
                Labeler = value => value.ToString("F0") + "%",
                MinLimit = 0,
                MaxLimit = 100,
                TextSize = 12,
                //Name = "液位/流量",
                NameTextSize = 14,
                LabelsPaint = new SolidColorPaint(SKColors.White),
                SeparatorsPaint = new SolidColorPaint(SKColors.Gray.WithAlpha(100)),
            };

            var pressureAxis = new Axis
            {
                Labeler = value => value.ToString("F1") + "MPa",
                MinLimit = 5,
                MaxLimit = 15,
                TextSize = 12,
                //Name = "压力",
                NameTextSize = 14,
                LabelsPaint = new SolidColorPaint(SKColors.White),
                SeparatorsPaint = new SolidColorPaint(SKColors.Gray.WithAlpha(100)),
                Position = LiveChartsCore.Measure.AxisPosition.End
            };

            // 将系列添加到图表
            PidChart.Series = new ISeries[]
            {
                _levelLineSeries,
                _feedwaterLineSeries,
                _steamLineSeries,
                _setpointLineSeries,
                _pressureLineSeries
            };

            // 设置坐标轴
            PidChart.XAxes = new[] { timeAxis };
            PidChart.YAxes = new[] { levelAxis, pressureAxis };

            // 添加图例
            PidChart.VisualElements = new[]
            {
                new LabelVisual
                {
                    //Text = "三冲量控制系统",
                    TextSize = 16,
                    Padding = new LiveChartsCore.Drawing.Padding(15),
                    Paint = new SolidColorPaint(SKColors.White),
                    VerticalAlignment = LiveChartsCore.Drawing.Align.Start,
                    HorizontalAlignment = LiveChartsCore.Drawing.Align.Start
                }
            };

            // 初始化图表数据
            ResetChartData();
        }

        private void RegisterEvents()
        {
            // 运行开关
            RunToggle.Toggled += OnRunToggleChanged;

            // 控制模式切换
            AutoManualToggle.Toggled += OnAutoManualToggleChanged;

            // 参数设置卡片切换
            PidTabButton.Clicked += (s, e) => ShowParamCard(PidParamsCard);
            ProcessTabButton.Clicked += (s, e) => ShowParamCard(ProcessParamsCard);

            // PID参数输入
            LevelKpEntry.TextChanged += OnPidParamChanged;
            LevelTiEntry.TextChanged += OnPidParamChanged;
            LevelTdEntry.TextChanged += OnPidParamChanged;
            FeedwaterKpEntry.TextChanged += OnPidParamChanged;
            FeedwaterTiEntry.TextChanged += OnPidParamChanged;
            FeedwaterTdEntry.TextChanged += OnPidParamChanged;
            SteamKpEntry.TextChanged += OnPidParamChanged;
            SteamTiEntry.TextChanged += OnPidParamChanged;
            SteamTdEntry.TextChanged += OnPidParamChanged;

            // 过程参数输入
            DrumVolumeEntry.TextChanged += OnProcessParamChanged;
            MaxFeedwaterFlowEntry.TextChanged += OnProcessParamChanged;
            MaxSteamFlowEntry.TextChanged += OnProcessParamChanged;
            SetpointEntry.TextChanged += OnSetpointChanged;
            FeedForwardGainEntry.TextChanged += OnProcessParamChanged;
            NoiseEntry.TextChanged += OnProcessParamChanged;
            PressureSetpointEntry.TextChanged += OnPressureSetpointChanged;

            // 按钮事件
            SteamDisturbanceButton.Clicked += OnSteamDisturbanceClicked;
            FeedwaterDisturbanceButton.Clicked += OnFeedwaterDisturbanceClicked;
            ResetButton.Clicked += OnResetClicked;

            // 手动控制滑块事件
            FeedwaterValveSlider.ValueChanged += OnManualSliderChanged;
            SteamValveSlider.ValueChanged += OnManualSliderChanged;
        }

        private void OnManualSliderChanged(object sender, ValueChangedEventArgs e)
        {
            if (!_isAutoMode)
            {
                _feedwaterValve = FeedwaterValveSlider.Value;
                _steamValve = SteamValveSlider.Value;
            }
        }

        // ======================== 事件处理方法 ========================
        private void OnRunToggleChanged(object sender, ToggledEventArgs e)
        {
            _isRunning = e.Value;

            if (_isRunning)
            {
                ResetPerformanceMetrics();
                _simulationTimer.Start();
            }
            else
            {
                _simulationTimer.Stop();
            }

            UpdateUiState();
        }

        private void OnAutoManualToggleChanged(object sender, ToggledEventArgs e)
        {
            _isAutoMode = e.Value;
            ManualControlPanel.IsVisible = !_isAutoMode;

            if (_isAutoMode)
            {
                // 切换到自动模式时，将手动滑块值同步到当前阀门开度
                FeedwaterValveSlider.Value = _feedwaterValve;
                SteamValveSlider.Value = _steamValve;
            }
            else
            {
                // 切换到手动模式时，使用手动滑块值控制阀门
                _feedwaterValve = FeedwaterValveSlider.Value;
                _steamValve = SteamValveSlider.Value;
            }

            UpdateUiState();
        }
        //pid参数显示切换
        private void OnControllerTabClicked(object sender, EventArgs e)
        {
            // 所有控制按钮
            var buttons = new[] { LevelControlButton, FeedwaterControlButton, SteamControlButton };

            // 对所有按钮设置为默认样式
            foreach (var btn in buttons)
            {
                btn.BackgroundColor = Color.FromArgb("#D1D5DB"); // 灰色
                btn.TextColor = Colors.Black;
            }

            // 隐藏所有参数区域
            LevelParamsGrid.IsVisible = false;
            FeedwaterParamsGrid.IsVisible = false;
            SteamParamsGrid.IsVisible = false;

            // 判断点击的是哪个按钮
            if (sender is Button selected)
            {
                // 设置选中按钮的高亮颜色
                if (selected == LevelControlButton)
                {
                    selected.BackgroundColor = Color.FromArgb("#EF4444"); // 红色
                    LevelParamsGrid.IsVisible = true;
                }
                else if (selected == FeedwaterControlButton)
                {
                    selected.BackgroundColor = Color.FromArgb("#10B981"); // 绿色
                    FeedwaterParamsGrid.IsVisible = true;
                }
                else if (selected == SteamControlButton)
                {
                    selected.BackgroundColor = Color.FromArgb("#F59E0B"); // 橙色
                    SteamParamsGrid.IsVisible = true;
                }

                selected.TextColor = Colors.White;
            }
        }
        private Button? _selectedButton;

        private void OnSectionSelected(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string section)
            {
                // ✅ 显示对应内容
                DrumParamsGrid.IsVisible = section == "Drum";
                FlowParamsGrid.IsVisible = section == "Flow";

                // ✅ 清除旧选中样式
                if (_selectedButton != null)
                {
                    _selectedButton.BackgroundColor = Color.FromArgb("#D1D5DB"); // 灰色
                    _selectedButton.TextColor = Colors.Black;
                }

                // ✅ 设置当前按钮高亮
                btn.BackgroundColor = Color.FromArgb("#2563EB"); // 高亮蓝
                btn.TextColor = Colors.White;
                _selectedButton = btn;
            }
        }






        private void OnSetpointChanged(object sender, TextChangedEventArgs e)
        {
            if (double.TryParse(SetpointEntry.Text, out double newSetpoint))
            {
                _setpoint = Math.Clamp(newSetpoint, 0, 100);
                _mainPid.Setpoint = _setpoint;
                UpdateUiState();
            }
        }

        private void OnPressureSetpointChanged(object sender, TextChangedEventArgs e)
        {
            if (double.TryParse(PressureSetpointEntry.Text, out double newPressureSetpoint))
            {
                _pressureSetpoint = Math.Clamp(newPressureSetpoint, 5, 15);
                _steamPid.Setpoint = _pressureSetpoint;
                UpdateUiState();
            }
        }

        private void OnSteamDisturbanceClicked(object sender, EventArgs e)
        {
            _steamDisturbanceActive = !_steamDisturbanceActive;
            SteamDisturbanceButton.BackgroundColor = _steamDisturbanceActive ?
                Color.FromArgb("#F59E0B") : Color.FromArgb("#3B82F6");
            SteamDisturbanceButton.Text = _steamDisturbanceActive ? "停止扰动" : "蒸汽扰动";
        }

        private void OnFeedwaterDisturbanceClicked(object sender, EventArgs e)
        {
            _feedwaterDisturbanceActive = !_feedwaterDisturbanceActive;
            FeedwaterDisturbanceButton.BackgroundColor = _feedwaterDisturbanceActive ?
                Color.FromArgb("#10B981") : Color.FromArgb("#3B82F6");
            FeedwaterDisturbanceButton.Text = _feedwaterDisturbanceActive ? "停止扰动" : "给水扰动";
        }

        private void OnResetClicked(object sender, EventArgs e)
        {
            ResetSystem();
        }

        private void OnPidParamChanged(object sender, TextChangedEventArgs e)
        {
            UpdatePidParamsFromUi();
        }

        private void OnProcessParamChanged(object sender, TextChangedEventArgs e)
        {
            UpdateProcessParamsFromUi();
        }

        // ======================== 控制逻辑核心 ========================
        // 三冲量控制逻辑
        private void UpdateThreeElementControl()
        {
            // 1. 主控制器（液位控制器）计算基本给水需求
            double baseFeedwater = _mainPid.Compute(_currentLevel);

            // 2. 单位统一转换（百分比）
            double steamPercent = (_steamFlow / _maxSteamFlow) * 100;
            double feedwaterPercent = (_feedwaterFlow / _maxFeedwaterFlow) * 100;

            // 3. 带压力补偿的前馈
            double pressureFactor = Math.Pow(_drumPressure / _pressureSetpoint, 0.8);
            double steamCompensation = steamPercent * _feedForwardGain * pressureFactor;

            // 4. 给水流量反馈
            double flowDeviation = feedwaterPercent - (baseFeedwater + steamCompensation);
            double feedwaterAdjustment = _feedwaterPid.Compute(flowDeviation);

            // 5. 计算最终给水阀开度
            _feedwaterValve = Math.Clamp(baseFeedwater + feedwaterAdjustment, 0, 100);

            // 6. 蒸汽压力控制
            _steamValve = _steamPid.Compute(_drumPressure);
        }

        // 物理模型更新
        private void UpdateDrumLevel()
        {
            // 应用扰动
            var random = new Random();
            if (_steamDisturbanceActive)
            {
                // 随机蒸汽流量扰动 (±20%)
                double steamDisturbance = (random.NextDouble() - 0.5) * 2 * _steamDisturbanceMagnitude;
                _steamFlow = Math.Clamp(_steamFlow + steamDisturbance, 0, _maxSteamFlow);
            }

            if (_feedwaterDisturbanceActive)
            {
                // 随机给水流量扰动 (±15%)
                double feedwaterDisturbance = (random.NextDouble() - 0.5) * 2 * _feedwaterDisturbanceMagnitude;
                _feedwaterFlow = Math.Clamp(_feedwaterFlow + feedwaterDisturbance, 0, _maxFeedwaterFlow);
            }

            // 更新流量（基于阀门开度）- 仅在自动模式更新
            if (_isAutoMode)
            {
                _feedwaterFlow = _feedwaterValve / 100.0 * _maxFeedwaterFlow;
                _steamFlow = _steamValve / 100.0 * _maxSteamFlow;
            }
            else
            {
                // 手动模式：使用滑块值
                _feedwaterFlow = FeedwaterValveSlider.Value / 100.0 * _maxFeedwaterFlow;
                _steamFlow = SteamValveSlider.Value / 100.0 * _maxSteamFlow;
            }

            // 非线性因素：蒸发效应
            double evaporationEffect = Math.Pow(_drumPressure / 10.0, 1.5) * 0.15;

            // 汽包液位变化 = (给水流量 - 蒸汽流量) * 时间步长 / 汽包容积
            double levelChange = (_feedwaterFlow * (1 - evaporationEffect) - _steamFlow) * TimeStep / _drumVolume;

            // 添加随机噪声
            double noise = (random.NextDouble() - 0.5) * 2 * _noiseAmplitude;

            // 更新液位 (0-100%)
            _currentLevel = Math.Clamp(_currentLevel + levelChange + noise, 0, 100);

            // 更新汽包压力（非线性模型）
            double pressureChange = (_steamFlow * 0.02 * (1 + 0.05 * random.NextDouble()))
                                 - (_feedwaterFlow * 0.01 * (1 + 0.03 * random.NextDouble()));
            _drumPressure = Math.Clamp(_drumPressure + pressureChange, 5, 15);
        }

        // ======================== 模拟定时器事件 ========================
        private void OnSimulationTimerElapsed(object sender, ElapsedEventArgs e)
        {
            if (!_isRunning) return;

            _simulationTime += TimeStep;

            // 三冲量控制
            if (_isAutoMode)
            {
                UpdateThreeElementControl();
            }

            // 物理模型更新
            UpdateDrumLevel();

            // 更新性能指标
            UpdatePerformanceMetrics();

            // 更新UI
            Device.BeginInvokeOnMainThread(() =>
            {
                UpdateChartData();
                UpdateUiState();
            });
        }

        // ======================== UI更新方法 ========================
        private void UpdateUiState()
        {
            // 更新液位显示
            CurrentLevelLabel.Text = $"{_currentLevel:F0}%";

            // 更新流量显示
            FeedwaterFlowLabel.Text = $"{_feedwaterFlow:F1} t/h";
            SteamFlowLabel.Text = $"{_steamFlow:F1} t/h";

            // 更新阀门显示
            //FeedwaterFlowLabel.Text += $"\n阀门: {_feedwaterValve:F0}%";
            //SteamFlowLabel.Text += $"\n阀门: {_steamValve:F0}%";

            // 更新压力显示
            DrumPressureLabel.Text = $"{_drumPressure:F1} MPa";

            // 更新设定值显示
            //SetpointLabel.Text = $"{_setpoint:F0}%";
            //PressureSetpointLabel.Text = $"{_pressureSetpoint:F1} MPa";

            // 更新性能指标
            RiseTimeLabel.Text = double.IsNaN(_riseTime) ? "--" : $"{_riseTime:F1}s";
            SettlingTimeLabel.Text = double.IsNaN(_settlingTime) ? "--" : $"{_settlingTime:F1}s";
            OvershootLabel.Text = double.IsNaN(_overshoot) ? "--" : $"{_overshoot:F1}%";
            IaeLabel.Text = $"{_iae:F1}";
            IseLabel.Text = $"{_ise:F1}";
            ItaeLabel.Text = $"{_itae:F1}";
        }

        private void UpdateChartData()
        {
            // 添加新数据点
            _levelData.Add(new ObservablePoint(_simulationTime, _currentLevel));
            _feedwaterData.Add(new ObservablePoint(_simulationTime, _feedwaterFlow));
            _steamData.Add(new ObservablePoint(_simulationTime, _steamFlow));
            _setpointData.Add(new ObservablePoint(_simulationTime, _setpoint));
            _pressureData.Add(new ObservablePoint(_simulationTime, _drumPressure));

            // 时间区间：显示 simulationTime - 120 ~ simulationTime
            double minX = Math.Max(0, _simulationTime - 120);
            double maxX = _simulationTime + 2;

            // 更新X轴范围
            if (PidChart.XAxes.FirstOrDefault() is Axis timeAxis)
            {
                timeAxis.MinLimit = minX;
                timeAxis.MaxLimit = maxX;
            }

            // 移除旧数据
            while (_levelData.Count > 0 && _levelData[0].X < minX)
            {
                _levelData.RemoveAt(0);
                _feedwaterData.RemoveAt(0);
                _steamData.RemoveAt(0);
                _setpointData.RemoveAt(0);
                _pressureData.RemoveAt(0);
            }
        }

        private void ResetChartData()
        {
            _levelData.Clear();
            _feedwaterData.Clear();
            _steamData.Clear();
            _setpointData.Clear();
            _pressureData.Clear();

            // 添加初始点
            _levelData.Add(new ObservablePoint(0, _currentLevel));
            _feedwaterData.Add(new ObservablePoint(0, _feedwaterFlow));
            _steamData.Add(new ObservablePoint(0, _steamFlow));
            _setpointData.Add(new ObservablePoint(0, _setpoint));
            _pressureData.Add(new ObservablePoint(0, _drumPressure));

            // 重置X轴范围
            if (PidChart.XAxes.FirstOrDefault() is Axis timeAxis)
            {
                timeAxis.MinLimit = 0;
                timeAxis.MaxLimit = 30;
            }
        }

        // ======================== 辅助方法 ========================
        private void ShowParamCard(Frame cardToShow)
        {
            PidParamsCard.IsVisible = cardToShow == PidParamsCard;
            ProcessParamsCard.IsVisible = cardToShow == ProcessParamsCard;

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
            // 液位控制器参数
            if (double.TryParse(LevelKpEntry.Text, out double lvlKp)) _mainPid.Kp = lvlKp;
            if (double.TryParse(LevelTiEntry.Text, out double lvlTi)) _mainPid.Ti = lvlTi;
            if (double.TryParse(LevelTdEntry.Text, out double lvlTd)) _mainPid.Td = lvlTd;

            // 给水控制器参数
            if (double.TryParse(FeedwaterKpEntry.Text, out double fwKp)) _feedwaterPid.Kp = fwKp;
            if (double.TryParse(FeedwaterTiEntry.Text, out double fwTi)) _feedwaterPid.Ti = fwTi;
            if (double.TryParse(FeedwaterTdEntry.Text, out double fwTd)) _feedwaterPid.Td = fwTd;

            // 蒸汽控制器参数
            if (double.TryParse(SteamKpEntry.Text, out double steamKp)) _steamPid.Kp = steamKp;
            if (double.TryParse(SteamTiEntry.Text, out double steamTi)) _steamPid.Ti = steamTi;
            if (double.TryParse(SteamTdEntry.Text, out double steamTd)) _steamPid.Td = steamTd;
        }

        private void UpdateProcessParamsFromUi()
        {
            if (double.TryParse(DrumVolumeEntry.Text, out double vol)) _drumVolume = vol;
            if (double.TryParse(MaxFeedwaterFlowEntry.Text, out double maxFw)) _maxFeedwaterFlow = maxFw;
            if (double.TryParse(MaxSteamFlowEntry.Text, out double maxStm)) _maxSteamFlow = maxStm;
            if (double.TryParse(FeedForwardGainEntry.Text, out double ffGain)) _feedForwardGain = ffGain;
            if (double.TryParse(NoiseEntry.Text, out double noise)) _noiseAmplitude = noise;
            if (double.TryParse(PressureSetpointEntry.Text, out double pressSet))
            {
                _pressureSetpoint = Math.Clamp(pressSet, 5, 15);
                _steamPid.Setpoint = _pressureSetpoint;
            }
        }

        private void UpdatePerformanceMetrics()
        {
            double error = _setpoint - _currentLevel;
            double absError = Math.Abs(error);

            // 积分指标
            _iae += absError * TimeStep;
            _ise += error * error * TimeStep;
            _itae += _simulationTime * absError * TimeStep;

            const double RISE_THRESHOLD = 0.90; // 90%

            // 精确计算上升时间 (首次达到90%设定值)
            if (double.IsNaN(_riseTime))
            {
                if (_prevLevel < RISE_THRESHOLD * _setpoint &&
                    _currentLevel >= RISE_THRESHOLD * _setpoint)
                {
                    // 线性插值
                    double fraction = (RISE_THRESHOLD * _setpoint - _prevLevel)
                                   / (_currentLevel - _prevLevel);
                    _riseTime = _simulationTime - TimeStep + fraction * TimeStep;
                }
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

            _prevLevel = _currentLevel; // 保存当前值用于下次计算
        }

        private void ResetPerformanceMetrics()
        {
            _riseTime = double.NaN;
            _settlingTime = double.NaN;
            _overshoot = double.NaN;
            _iae = 0;
            _ise = 0;
            _itae = 0;
            _prevLevel = _currentLevel; // 重置上升时间参考值
        }

        // ======================== 系统重置方法 ========================
        private void ResetSystem()
        {
            // 停止模拟
            _simulationTimer.Stop();
            _isRunning = false;
            RunToggle.IsToggled = false;

            // 重置状态变量
            _currentLevel = 50;
            _feedwaterValve = 50;
            _steamValve = 50;
            _feedwaterFlow = 10;
            _steamFlow = 10;
            _drumPressure = 10;
            _simulationTime = 0;

            // 重置扰动状态
            _steamDisturbanceActive = false;
            _feedwaterDisturbanceActive = false;
            SteamDisturbanceButton.BackgroundColor = Color.FromArgb("#3B82F6");
            SteamDisturbanceButton.Text = "蒸汽扰动";
            FeedwaterDisturbanceButton.BackgroundColor = Color.FromArgb("#3B82F6");
            FeedwaterDisturbanceButton.Text = "给水扰动";

            // 重置控制器
            _mainPid.Reset();
            _feedwaterPid.Reset();
            _steamPid.Reset();

            // 重置性能指标
            ResetPerformanceMetrics();

            // 重置图表
            ResetChartData();

            // 更新UI
            UpdateUiState();
        }
    }

    // ======================== PID控制器实现 ========================
    public class PidController1
    {
        // PID参数
        public double Kp { get; set; } = 1.0;       // 比例增益
        public double Ti { get; set; } = double.MaxValue; // 积分时间 (秒)
        public double Td { get; set; } = 0.0;        // 微分时间 (秒)
        public double OutputMin { get; set; } = 0;    // 输出下限
        public double OutputMax { get; set; } = 100;  // 输出上限
        public double N { get; set; } = 10.0;        // 微分滤波系数
        public double Deadband { get; set; } = 0.5;  // 死区宽度
        public double Setpoint { get; set; } = 0;     // 设定值

        // 状态变量
        private double _prevError = 0;               // 上一次误差
        private double _prevProcessValue = 0;        // 上一次过程值
        private double _integral = 0;                // 积分项累积
        private double _lastDerivative = 0;          // 上次滤波后的微分项
        private double _lastOutput = 0;              // 上次输出值
        private readonly Stopwatch _dtTimer = new(); // 计算时间间隔

        public PidController1()
        {
            _dtTimer.Start();
        }

        public double Compute(double processValue)
        {
            // 计算时间增量 (秒)
            double dt = _dtTimer.Elapsed.TotalSeconds;
            _dtTimer.Restart();

            // 确保时间增量合理
            if (dt <= 0 || dt > 1.0) dt = 0.1;

            // 计算误差
            double error = Setpoint - processValue;

            // 死区处理
            if (Math.Abs(error) < Deadband) error = 0;

            // 比例项
            double proportional = Kp * error;

            // 积分项 (避免积分饱和)
            _integral += error * dt;
            double integralTerm = (Ti > 0 && Ti < double.MaxValue) ?
                Kp / Ti * _integral : 0;

            // 微分项 (过程变量微分 - 避免设定值突变冲击)
            double derivativeTerm = 0;
            if (Td > 0 && dt > 0)
            {
                double dInput = (processValue - _prevProcessValue) / dt;
                _prevProcessValue = processValue;
                derivativeTerm = -Kp * Td * dInput; // 负号表示抑制变化
            }

            // 计算PID输出
            double output = proportional + integralTerm + derivativeTerm;

            // 输出限幅
            output = Math.Clamp(output, OutputMin, OutputMax);

            // 保存当前误差用于下次计算
            _prevError = error;

            return output;
        }

        public void Reset()
        {
            _prevError = 0;
            _prevProcessValue = 0;
            _integral = 0;
            _lastDerivative = 0;
            _lastOutput = 0;
            _dtTimer.Restart();
        }
    }
}