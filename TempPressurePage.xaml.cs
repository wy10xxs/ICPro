using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Maui;
using LiveChartsCore.Defaults;
using System.Collections.ObjectModel;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System.Timers;
using static MauiApp2.page.QueryPage;

namespace MauiApp2.page
{
    public partial class TempPressurePage : ContentPage
    {
        private readonly Random _random = new Random();
        private System.Timers.Timer _simulateTimer;
        private bool _isSimulating = false;

        // 图表数据
        private ObservableCollection<ObservablePoint> _flowBeforePoints = new();
        private ObservableCollection<ObservablePoint> _flowAfterPoints = new();
        private int _timeCounter = 0;
        private const int MaxDataPoints = 30;

        // 图表绑定属性
        public ISeries[] FlowSeries { get; set; }
        public Axis[] XAxes { get; set; }
        public Axis[] YAxes { get; set; }

        public TempPressurePage()
        {
            InitializeComponent();
            ShowDefaultFormula();

            PStdEntry.Text = "0.3";
            TStdEntry.Text = "150";
            MolarMassEntry.Text = "0.10325";

            // 初始化图表
            InitializeChart();
            BindingContext = this;
            KBCheckBox.CheckedChanged += OnTypeChanged;
            WJCheckBox.CheckedChanged += OnTypeChanged;
        }

        //切换输入参数
        private void OnShowWorkClicked(object sender, EventArgs e)
        {
            WorkFrame.IsVisible = true;
            StdFrame.IsVisible = false;
            ShowWorkButton.BackgroundColor = Color.FromArgb("#2563EB");
            ShowWorkButton.TextColor = Colors.White;
            ShowStdButton.BackgroundColor = Color.FromArgb("#E5E7EB");
            ShowStdButton.TextColor = Color.FromArgb("#1E293B");
        }

        private void OnShowStdClicked(object sender, EventArgs e)
        {
            WorkFrame.IsVisible = false;
            StdFrame.IsVisible = true;
            ShowStdButton.BackgroundColor = Color.FromArgb("#2563EB");
            ShowStdButton.TextColor = Colors.White;
            ShowWorkButton.BackgroundColor = Color.FromArgb("#E5E7EB");
            ShowWorkButton.TextColor = Color.FromArgb("#1E293B");
        }
        bool _isKB = true;
        //流量计切换
        private void OnTypeChanged(object sender, CheckedChangedEventArgs e)
        {
            if (sender == KBCheckBox && e.Value)
            {
                WJCheckBox.IsChecked = false;
                _isKB = true;
            }
            else if (sender == WJCheckBox && e.Value)
            {
                KBCheckBox.IsChecked = false;
                _isKB = false;
            }

            vl.Text = _isGas ? "体积流量" : "质量流量";
            ul.Text = _isGas ? "m³/h" : "kg/h";
            //  //根据是否为涡街设置流量单位提示
            //if (!_isKB) // 涡街
            //{
            //    vl.Text = "体积流量";
            //    ul.Text = _isGas ? "m³/h" : "m³/h"; // 蒸汽也显示体积单位（涡街测体积）
            //}
            //else // 孔板：按介质设置（气体 = 体积流量，蒸汽 = 质量流量）
            //{
            //    vl.Text = _isGas ? "体积流量" : "质量流量";
            //    ul.Text = _isGas ? "m³/h" : "kg/h";
            //}
        }

        private bool _isGas = true; // true 表示气体，false 表示蒸汽
        private void OnSwitchToggled(object sender, ToggledEventArgs e)
        {
            _isGas = e.Value;
            CK.Text = _isGas ? "气体" : "蒸汽";
            vl.Text = _isGas ? "体积流量" : "质量流量";
            ul.Text = _isGas ? "m³/h" : "kg/h";

            //// 根据当前流量计类型设置单位
            //if (!_isKB) // 涡街
            //{
            //    vl.Text = "体积流量";
            //    ul.Text = "m³/h";
            //}
            //else // 孔板
            //{
            //    vl.Text = _isGas ? "体积流量" : "质量流量";
            //    ul.Text = _isGas ? "m³/h" : "kg/h";
            //}

        }


        private void InitializeChart()
        {
            // 清除旧数据
            _flowBeforePoints.Clear();
            _flowAfterPoints.Clear();
            _timeCounter = 0;

            // 创建系列
            FlowSeries = new ISeries[]
            {
                new LineSeries<ObservablePoint>
                {
                    Name = "补偿前流量",
                    Values = _flowBeforePoints,
                    Stroke = new SolidColorPaint(SKColors.CornflowerBlue) { StrokeThickness = 3 },
                    Fill = null,
                     GeometrySize = 0, // 取消小圆点
                    //GeometrySize = 8,
                    GeometryStroke = new SolidColorPaint(SKColors.CornflowerBlue) { StrokeThickness = 2 },
                    GeometryFill = new SolidColorPaint(SKColors.White)
                },
                new LineSeries<ObservablePoint>
                {
                    Name = "补偿后流量",
                    Values = _flowAfterPoints,
                    Stroke = new SolidColorPaint(SKColors.IndianRed) { StrokeThickness = 3 },
                    Fill = null,
                    GeometrySize = 0,
                    GeometryStroke = new SolidColorPaint(SKColors.IndianRed) { StrokeThickness = 2 },
                    GeometryFill = new SolidColorPaint(SKColors.White)
                }
            };

            // 坐标轴设置
            XAxes = new Axis[]
            {
                new Axis
                {
                    Name = "t(s)",
                    NameTextSize = 10,
                    TextSize = 9,
                    NamePadding = new LiveChartsCore.Drawing.Padding(0, 15),
                    Labeler = value => $"{value:F0}s"
                }
            };

            YAxes = new Axis[]
 {
    new Axis
    {
        //Name = " (m³/h)",
        NameTextSize = 10,  // 减小标题字体大小
        TextSize = 9,       // 减小刻度标签字体大小
        NamePadding = new LiveChartsCore.Drawing.Padding(0, 0, 0, 0),  // 移除额外内边距
        Padding = new LiveChartsCore.Drawing.Padding(5, 0, 0, 0),  // 减小整体内边距
        Labeler = value => $"{value:F0}",
        MinLimit = 0,
        SeparatorsAtCenter = false  // 避免分隔线占据额外空间
    }
 };

            // 初始添加几个点
            for (int i = 0; i < 3; i++)
            {
                AddDataPoint(0, 0);
            }
        }

        private void AddDataPoint(double before, double after)
        {
            // 限制数据点数量
            if (_flowBeforePoints.Count >= MaxDataPoints)
            {
                _flowBeforePoints.RemoveAt(0);
                _flowAfterPoints.RemoveAt(0);
            }

            // 添加新点
            _flowBeforePoints.Add(new ObservablePoint(_timeCounter, before));
            _flowAfterPoints.Add(new ObservablePoint(_timeCounter, after));

            _timeCounter++;

            // 通知图表更新
            OnPropertyChanged(nameof(FlowSeries));
        }
        //
        private void ShowDefaultFormula()
        {
 
        }

        private void OnCalculateClicked(object sender, EventArgs e)
        {
            try
            {
                double P_work = ParseEntry(PWorkEntry.Text, "工况压力", true);//表压
                double T_work = ParseEntry(TWorkEntry.Text, "工况温度", false);//摄氏度
                double Q_work = ParseEntry(VWorkEntry.Text, "工况体积流量", false);

                double P_std = ParseEntry(PStdEntry.Text, "设计压力", true);
                double T_std = ParseEntry(TStdEntry.Text, "设计温度", false);
                double p0 = ParseEntry(MolarMassEntry.Text, "大气压力", false);

                double P_work_Pa = P_work * 1e6;
                double P_std_Pa = P_std * 1e6;
                double T_work_K = T_work + 273.15;
                double T_std_K = T_std + 273.15;

                double PA0= p0 * 1e6;

                string resultText = "【详细计算结果】\n";
                resultText += "------------------------------\n";

                if (T_work_K < 0 || T_std_K < 0)
                    throw new Exception("温度转换后不能小于0K");
                double Q_std=0;
                double rho_std=0, rho_work=0;

                if (_isKB)
                {
                    if (_isGas)
                    {

                        Q_std = Q_work * Math.Sqrt(((P_work + p0) * T_std_K) / ((P_std + p0) * T_work_K));
                        resultText += $"孔板  ||  气体\n";
                        resultText += $"• 补偿表达式： Q₁ × sqrt[(P₁ + P₀)×T₂ / (P₂ + P₀)×T₁]\n";
                    }
                    else
                    {
                        // === 蒸汽 ===（用 CoolProp 查密度）
                        rho_std = CoolPropInterop.PropsSI("D", "T", T_std_K, "P", P_std_Pa + PA0, "Water");
                        rho_work = CoolPropInterop.PropsSI("D", "T", T_work_K, "P", P_work_Pa + PA0, "Water");

                        resultText += $"孔板  ||  蒸汽\n";
                        resultText += $"• 设计密度: {rho_std:F4} kg/m³\n";
                        // 判定密度是否异常（非蒸汽状态）
                        if (rho_std > 50 || rho_work > 50)
                        {
                            resultText += $"❌ 蒸汽计算错误：当前状态密度超出蒸汽范围。\n";
                            resultText += "请提高温度或降低压力以获得蒸汽状态。\n";
                            ResultLabel.Text = resultText;
                        }

                        Q_std = Q_work * Math.Sqrt(rho_work / rho_std); // 质量流量补偿//孔板差压流量
                        resultText += $"• 补偿表达式： Q₁ × sqrt(ρ₂ / ρ₁  )\n";  //
                    }
                }
                else // 涡街流量计  ,,,让Q 输入为zhiliang流量。。。
                {
                    if (_isGas)
                    {
                        resultText += $"涡街  || 气体\n";

                        // 理想气体温压补偿（tiji流量）
                        Q_std = Q_work * ((P_work + p0) / (P_std + p0)) * (T_std_K / T_work_K);

                        resultText += $"• 补偿方式：温压双变量（理想气体假设）\n";
                        resultText += $"• 补偿表达式：Q₁ × (P₁ + P₀) / (P₂ + P₀)× (T₂ /T₁)\n";
                    }
                    else // 蒸汽
                    {
                        resultText += $"涡街  || 蒸汽\n";


                        // === 科学蒸汽补偿 ===
                        // 1. 计算绝对压力

                        // 2. 计算工况密度
                        rho_work = CoolPropInterop.PropsSI("D", "T", T_work_K, "P", P_work_Pa + PA0, "Water");

                        // 3. 计算设计密度
                        rho_std = CoolPropInterop.PropsSI("D", "T", T_std_K, "P", P_std_Pa + PA0, "Water");

                        // 4. 密度验证
                        if (rho_std > 50 || rho_work > 50) // 更严格的阈值 (kg/m³)
                        {
                            resultText += "❌ 蒸汽计算错误：密度异常（可能为液态）。\n";
                            resultText += "请提高温度或降低压力以获得蒸汽状态。\n";
                            ResultLabel.Text = resultText;
                           //return; // 终止计算
                        }

                        // 5. 状态判断
                        double Tsat_K = CoolPropInterop.PropsSI("T", "P", P_work_Pa + PA0, "Q", 0, "Water");
                        double superheat = T_work_K - Tsat_K;
                        const double SATURATION_TOL = 5.0;
                        bool isSaturated = Math.Abs(superheat) < SATURATION_TOL;

                        //// 6. 计算补偿质量流量 m₂ = q₁ × ρ₂
                        //double mass_flow = Q_work * rho_std;
                        //Q_std = mass_flow; // 输出为质量流量 (kg/h)
                        // 6. 计算补偿体积流量 v₂ = q₁ / ρ₂
                        double v_flow = Q_work/ rho_std;
                        Q_std = v_flow* rho_work;

                        //补偿前的质量流量

                       // Q_work = Q_work;

                        // 7. 结果信息
                        resultText += isSaturated ?
                            $"• 饱和蒸汽 (过热度: {superheat:F2}K)\n" :
                            $"• 过热蒸汽 (过热度: {superheat:F2}K)\n";

                        //resultText += $"• 工况密度: {rho_work:F4} kg/m³\n";
                        resultText += $"• 设计密度: {rho_std:F4} kg/m³\n";
                        //resultText += $"• 质量流量: {mass_flow:F2} kg/h\n";

                        // 8. 安全警告
                        if (!isSaturated && superheat < 30)
                        {
                            resultText += $"⚠️ 提示：过热度 {superheat:F1}K < 30K，可能存在液滴风险\n";
                            resultText += "建议：增加过热度或选用其他流量计\n";
                        }
                    }
                }





                double changePercent = (Q_std -Q_work) / Q_work * 100;
                FlowChangeLabel.Text = $"{changePercent:F1}% ({GetChangeDescription(changePercent)})";

                
                
                if (!_isGas)//蒸汽
                {
                    resultText += $"• 工况密度: {rho_work:F4} kg/m³\n";
                    FlowBeforeLabel.Text = $"{Q_work:F2} kg/h";
                    FlowAfterLabel.Text = $"{Q_std:F2} kg/h";
                }
                else
                {
                    FlowBeforeLabel.Text = $"{Q_work:F2} m³/h";
                    FlowAfterLabel.Text = $"{Q_std:F2} m³/h";
                }
                       

                ResultLabel.Text = resultText;

                // 只有在模拟时才添加到图表
                if (_isSimulating)
                {
                    AddDataPoint(Q_work, Q_std);
                }
            }
            catch (Exception ex)
            {
                ResultLabel.Text = $"❌ 错误：{ex.Message}";
            }
        }

        private string GetChangeDescription(double percent)
        {
            if (percent > 50) return "显著增加";
            if (percent > 10) return "明显增加";
            if (percent > 0) return "略有增加";
            if (percent < -50) return "显著减少";
            if (percent < -10) return "明显减少";
            if (percent < 0) return "略有减少";
            return "基本不变";
        }

        private int _simulationStep = 0;
  
        //随机模拟
        private void OnRandomSimulateClicked(object sender, EventArgs e)
        {
            if (_isSimulating)
            {
                // 停止模拟
                _simulateTimer?.Stop();
                _simulateTimer?.Dispose();
                _simulateTimer = null;
                _isSimulating = false;
                RandomButton.Text = "随机模拟";
            }
            else
            {
                // 启动模拟
                _isSimulating = true;
                RandomButton.Text = "停止模拟";
                _simulationStep = 0;

                InitializeChart(); // 如果有曲线图，清空数据

                _simulateTimer = new System.Timers.Timer(1500); // 每 1.5 秒一次
                _simulateTimer.Elapsed += (s, args) =>
                {
                    _simulationStep++;
                    Dispatcher.Dispatch(() =>
                    {
                        // 获取标准值
                        double P_std = ParseEntry(PStdEntry.Text, "设计压力", true); // MPa
                        double T_std = ParseEntry(TStdEntry.Text, "设计温度", false); // ℃

                        // 安全默认值（若未填写或0，使用工程常见标准）
                        if (P_std <= 0) P_std = 0.101325;
                        if (T_std < -100 || T_std > 300) T_std = 20;

                        // 计算波动范围（±20%）
                        double pRange = P_std * 0.2;
                        double tRange = T_std * 0.2;

                        // 平滑正弦 + 扰动
                        double t = _simulationStep;

                        
                        double P_work = P_std + pRange * Math.Sin(0.1 * t) + RandomNoise(pRange * 0.1);
                        double T_work = T_std + tRange * Math.Sin(0.07 * t + 1.5) + RandomNoise(tRange * 0.2);

                        // 流量围绕某个基准（例如 200 m³/h）
                        double V_base = 200;
                        double V_work = V_base + 60 * Math.Sin(0.05 * t + 0.7) + RandomNoise(10);

                        // 限制范围
                        P_work = Math.Clamp(P_work, 0.1, 10.0);
                        T_work = Math.Clamp(T_work, 0.0, 200.0);
                        V_work = Math.Clamp(V_work, 0.0, 500.0);

                        // 更新 UI 输入
                        PWorkEntry.Text = P_work.ToString("F2");
                        TWorkEntry.Text = T_work.ToString("F1");
                        VWorkEntry.Text = V_work.ToString("F0");

                        // 执行计算
                        OnCalculateClicked(s, args);
                    });
                };
                _simulateTimer.Start();
            }
        }

        private double RandomNoise(double amplitude)
        {
            return (_random.NextDouble() * 2 - 1) * amplitude; // ±amplitude
        }


        private double ParseEntry(string text, string name, bool allowZero = false)
        {
            if (string.IsNullOrWhiteSpace(text) || !double.TryParse(text, out double val))
                throw new Exception($"{name} 输入无效");

            if (val < 0 || (!allowZero && val == 0))
                throw new Exception($"{name} 必须{(allowZero ? "大于等于0" : "大于0")}");

            return val;
        }
    }
}