using System;
using System.Text;
using Microsoft.Maui.Controls;

namespace MauiApp2.page
{
    public partial class SignalPage : ContentPage
    {
        private string _currentScale = "线性";
        private bool _isCalculating = false;
        private bool _reverseMode = false;

        public SignalPage()
        {
            InitializeComponent();

            LinearButton.BackgroundColor = Colors.Blue;
            // 刻度按钮绑定
            LinearButton.Clicked += (s, e) => SetScaleType("线性");
            SquareRootButton.Clicked += (s, e) => SetScaleType("平方根");
            SquareButton.Clicked += (s, e) => SetScaleType("平方");
            LogarithmicButton.Clicked += (s, e) => SetScaleType("对数");

            // 输入事件
            SignalMinEntry.TextChanged += OnAnyInputChanged;
            SignalMaxEntry.TextChanged += OnAnyInputChanged;
            RangeMinEntry.TextChanged += OnAnyInputChanged;
            RangeMaxEntry.TextChanged += OnAnyInputChanged;
            SignalInputEntry.TextChanged += OnSignalInputChanged;
            ResultEntry.Focused += (s, e) => _reverseMode = true;
            ResultEntry.Unfocused += (s, e) => _reverseMode = false;
            ResultEntry.TextChanged += OnResultChanged;

            PersentEntry.Focused += (s, e) => _reverseMode = true;
            PersentEntry.Unfocused += (s, e) => _reverseMode = false;
            PersentEntry.TextChanged += OnPercentageChanged;
            // 正反比互斥逻辑
            AscendingCheckBox.CheckedChanged += (s, e) =>
            {
                if (AscendingCheckBox.IsChecked)
                    DescendingCheckBox.IsChecked = false;
                Calculate(forward: !_reverseMode, type);
            };
            DescendingCheckBox.CheckedChanged += (s, e) =>
            {
                if (DescendingCheckBox.IsChecked)
                    AscendingCheckBox.IsChecked = false;
                Calculate(forward: !_reverseMode, type);
            };

            ShowMessage("请输入完整参数以开始计算...");

            // Android平台移除输入框下划线
            Device.BeginInvokeOnMainThread(async () =>
            {
                await Task.Delay(150);
                RemoveEntryUnderline();
            });
            // 初始化时显示刻度关系的适用情况
            DisplayScaleTypeDescriptions();
        }

        private void DisplayScaleTypeDescriptions()
        {
           
            string description = "线性：适用于如压力，液位等大多数线性关系。\n";
            description += "平方根：适用于如用于差压流量计等。\n";
            description += "平方：适用于平方关系的信号转换。\n";
            description += "对数：如声音强度，PH等。\n";

            CalculationStepsEditor.Text = description;
        }

        #region UI辅助方法
        private void RemoveEntryUnderline()
        {
#if ANDROID
            RemoveUnderlineForEntry(SignalMinEntry);
            RemoveUnderlineForEntry(SignalMaxEntry);
            RemoveUnderlineForEntry(RangeMinEntry);
             RemoveUnderlineForEntry(RangeMaxEntry);
            RemoveUnderlineForEntry(SignalMaxEntry);
            RemoveUnderlineForEntry(SignalInputEntry);
            RemoveUnderlineForEntry(ResultEntry);
            RemoveUnderlineForEntry(PersentEntry);
#endif
        }

        private void RemoveUnderlineForEntry(Entry entry)
        {
#if ANDROID
            if (entry?.Handler?.PlatformView is Android.Widget.EditText editText)
            {
                editText.Background = null;
                editText.SetPadding(0, 0, 0, 0);
            }
#endif
        }


        #endregion

        private void OnScaleButtonClicked(object sender, EventArgs e)
        {
            // 将所有按钮背景颜色恢复为默认颜色
            LinearButton.BackgroundColor = Color.FromHex("#0D3B66");
            SquareRootButton.BackgroundColor = Color.FromHex("#0D3B66");
            SquareButton.BackgroundColor = Color.FromHex("#0D3B66");
            LogarithmicButton.BackgroundColor = Color.FromHex("#0D3B66");

            // 将被点击的按钮背景颜色设置为蓝色
            Button clickedButton = sender as Button;
            if (clickedButton != null)
            {
                clickedButton.BackgroundColor = Colors.Blue;
            }
        }


        int type = 0;

        private void SetScaleType(string scaleType)
        {
            _currentScale = scaleType;
            //SelectedScaleLabel.Text = $"当前选择: {scaleType}";
            Calculate(forward: !_reverseMode, type);
        }

        private void OnAnyInputChanged(object sender, TextChangedEventArgs e)
        {
            type = 0;
            if (!_reverseMode)
                Calculate(forward: true, type);
        }

        private void OnSignalInputChanged(object sender, TextChangedEventArgs e)
        {
            type = 0;
            if (!_reverseMode)
                Calculate(forward: true, type);
        }

        private void OnResultChanged(object sender, TextChangedEventArgs e)
        {
            type = 0;
            if (_reverseMode)
                Calculate(forward: false, type);


        }
        // 百分比变化事件
        private void OnPercentageChanged(object sender, TextChangedEventArgs e)
        {
            type = 1;
            if (_reverseMode)
                Calculate(forward: false, type);
        }


        private void Calculate(bool forward, int Type)
        {
            if (_isCalculating) return;
            _isCalculating = true;
            StringBuilder steps = new();

            try
            {
                if (!TryGetEntry(SignalMinEntry, out double sMin, steps, "信号最小值") ||
                    !TryGetEntry(SignalMaxEntry, out double sMax, steps, "信号最大值") ||
                    !TryGetEntry(RangeMinEntry, out double rMin, steps, "工程最小值") ||
                    !TryGetEntry(RangeMaxEntry, out double rMax, steps, "工程最大值"))
                {
                    ShowSteps(steps, "请输入完整范围参数");
                    return;
                }

                bool isAscending = AscendingCheckBox.IsChecked;

                if (sMin >= sMax || rMin >= rMax)
                {
                    ShowSteps(steps, "最小值必须小于最大值");
                    return;
                }

                if (forward)//正向
                {
                    if (!TryGetEntry(SignalInputEntry, out double sVal, steps, "信号值"))
                    {
                        ShowSteps(steps, "请输入信号值");
                        return;
                    }

                    double norm = (sVal - sMin) / (sMax - sMin);
                    steps.AppendLine($"标准化: ({sVal} - {sMin}) / ({sMax - sMin}) = {norm:F4}");

                    if (!isAscending) norm = 1 - norm;
                    double scaled = ApplyScale(norm, steps);
                    double result = rMin + scaled * (rMax - rMin);
                    steps.AppendLine($"工程值 = {rMin} + {scaled:F4} × ({rMax - rMin}) = {result:F2}");

                    ResultEntry.Text = result.ToString("F2");
                    double percent = (result - rMin) / (rMax - rMin) * 100;
                    steps.AppendLine($"百分比 =（{result}-{rMin}）/  ({rMax} - {rMin}) = {percent:F2}%");
                    PersentEntry.Text = percent.ToString("F2");
                }
                else
                {
                    if (Type == 0)
                    {

                        if (!TryGetEntry(ResultEntry, out double eVal, steps, "工程值"))
                        {
                            ShowSteps(steps, "请输入工程值");
                            return;
                        }

                        double norm = (eVal - rMin) / (rMax - rMin);
                        steps.AppendLine($"标准化: ({eVal} - {rMin}) / ({rMax - rMin}) = {norm:F4}");

                        double scaled = ApplyReverseScale(norm, steps);
                        if (!isAscending) scaled = 1 - scaled;
                        double signal = sMin + scaled * (sMax - sMin);
                        steps.AppendLine($"信号值 = {sMin} + {scaled:F4} × {sMax - sMin} = {signal:F2}");

                        SignalInputEntry.Text = signal.ToString("F2");

                        double percent = norm * 100;
                        PersentEntry.Text = percent.ToString("F2");
                    }
                    else   //type==1
                    {
                        if (!TryGetEntry(PersentEntry, out double pVal, steps, "百分比"))
                        {
                            ShowSteps(steps, "请输入百分比");
                            return;
                        }

                        double norm = pVal / 100;
                        steps.AppendLine($"标准化: {pVal}  / 100 = {norm:F4}");

                        double result = norm * (rMax - rMin) + rMin;
                        ResultEntry.Text = result.ToString("F2");
                        steps.AppendLine($"工程值 = {norm} * （{rMax} - {rMin}） + {rMin} = {result:F2}");

                        double scaled = ApplyReverseScale(norm, steps);
                        if (!isAscending) scaled = 1 - scaled;
                        double signal = sMin + scaled * (sMax - sMin);
                        steps.AppendLine($"信号值 = {sMin} + {scaled:F4} × {sMax - sMin}= {signal:F2}");

                        SignalInputEntry.Text = signal.ToString("F2");


                    }
                }

                steps.AppendLine("✅ 计算完成！");
            }
            catch (Exception ex)
            {
                steps.AppendLine($"❌ 错误: {ex.Message}");
            }
            finally
            {
                ShowSteps(steps);
                _isCalculating = false;
            }
        }

        private bool TryGetEntry(Entry entry, out double value, StringBuilder steps, string name)
        {
            if (double.TryParse(entry.Text, out value)) return true;
            steps.AppendLine($"无效输入: {name} = \"{entry.Text}\"");
            value = 0;
            return false;
        }

        private double ApplyScale(double x, StringBuilder steps)
        {
            return _currentScale switch
            {
                "平方根" => Math.Sqrt(x),
                "平方" => x * x,
                "对数" => Math.Log10(x * 9 + 1),
                _ => x
            };
        }

        private double ApplyReverseScale(double y, StringBuilder steps)
        {
            return _currentScale switch
            {
                "平方根" => y * y,
                "平方" => Math.Sqrt(y),
                "对数" => (Math.Pow(10, y) - 1) / 9,
                _ => y
            };
        }

        private void ShowSteps(StringBuilder sb, string fallback = "")
        {
            CalculationStepsEditor.Text = sb.Length > 0 ? sb.ToString() : fallback;
        }

        private void ShowMessage(string msg)
        {
            CalculationStepsEditor.Text = msg;
        }
    }
}
