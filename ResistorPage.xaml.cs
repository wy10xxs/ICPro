using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MauiApp2.page
{
    public partial class ResistorPage : ContentPage
    {
        // 中文颜色名称定义（包含粉色和无色）
        private readonly List<string> _colorOrder = new()
        {
            "黑色", "棕色", "红色", "橙色", "黄色",
            "绿色", "蓝色", "紫色", "灰色", "白色",
            "金色", "银色", "粉色", "无色"
        };

        // 中文颜色到十六进制值的映射（包含粉色和无色）
        private readonly Dictionary<string, Color> _colorMap = new()
        {
            {"黑色", Color.FromArgb("#000000")},
            {"棕色", Color.FromArgb("#795548")},
            {"红色", Color.FromArgb("#F44336")},
            {"橙色", Color.FromArgb("#FF9800")},
            {"黄色", Color.FromArgb("#FFEB3B")},
            {"绿色", Color.FromArgb("#4CAF50")},
            {"蓝色", Color.FromArgb("#2196F3")},
            {"紫色", Color.FromArgb("#9C27B0")},
            {"灰色", Color.FromArgb("#9E9E9E")},
            {"白色", Color.FromArgb("#FFFFFF")},
            {"金色", Color.FromArgb("#D4AF37")},  // 更真实的金色
            {"银色", Color.FromArgb("#C0C0C0")},  // 标准银色
            {"粉色", Color.FromArgb("#FFC0CB")},  // 粉色
            {"无色", Color.FromArgb("#FFFFFF")}   // 无色（用白色表示）
        };

        private readonly Dictionary<string, int> _digitValues = new()
        {
            {"黑色", 0}, {"棕色", 1}, {"红色", 2}, {"橙色", 3},
            {"黄色", 4}, {"绿色", 5}, {"蓝色", 6}, {"紫色", 7},
            {"灰色", 8}, {"白色", 9},
        };

        private readonly Dictionary<string, double> _multipliers = new()
        {
            {"黑色", 1}, {"棕色", 10}, {"红色", 100}, {"橙色", 1_000},
            {"黄色", 10_000}, {"绿色", 100_000}, {"蓝色", 1_000_000},
            {"紫色", 10_000_000}, {"灰色", 100_000_000}, {"白色", 1_000_000_000},
            {"金色", 0.1}, {"银色", 0.01}, {"粉色", 0.001} 
        };

        private readonly Dictionary<string, double> _tolerances = new()
        {
            {"棕色", 1}, {"红色", 2}, {"绿色", 0.5}, {"蓝色", 0.25},
            {"紫色", 0.1}, {"灰色", 0.01}, {"金色", 5}, {"银色", 10},
            {"无色", 20}, {"黄色", 0.02},{"橙色", 0.05},
        };

        // 温度系数 (PPM) 映射
        private readonly Dictionary<string, int> _ppmValues = new()
        {
            {"棕色", 100}, {"红色", 50}, {"橙色", 15}, {"黄色", 25},
            {"蓝色", 10}, {"紫色", 5}, {"灰色", 1},
            {"绿色", 20}, {"黑色", 250},
        };

        private int _bandCount = 4;
        private readonly List<Frame> _bandFrames = new();
        private readonly List<Label> _meaningLabels = new();
        private int _selectedBandIndex = -1;
        private Button _activeBandButton;

        public ResistorPage()
        {
            InitializeComponent();
            GenerateBands(_bandCount);
            InitializeColorPicker();
            SetActiveBandButton(Btn4Band); // 默认选中4环
        }

        private void InitializeColorPicker()
        {
            int row = 0, col = 0;
            foreach (var colorName in _colorOrder)
            {
                var colorBtn = new Button
                {
                    BackgroundColor = _colorMap[colorName],
                    CornerRadius = 8,
                    HeightRequest = 40,
                    TextColor = GetContrastColor(_colorMap[colorName]),
                    Text = colorName,
                    FontSize = 14
                };

                // 特殊处理无色按钮（添加虚线边框）
                if (colorName == "无色")
                {
                    colorBtn.BorderColor = Colors.Gray;
                    colorBtn.BorderWidth = 1;
                    colorBtn.BackgroundColor = Colors.Transparent;
                }

                colorBtn.Clicked += (s, e) =>
                {
                    if (_selectedBandIndex >= 0 && _selectedBandIndex < _bandFrames.Count)
                    {
                        // 特殊处理无色环（添加虚线边框）
                        if (colorName == "无色")
                        {
                            _bandFrames[_selectedBandIndex].BorderColor = Colors.Gray;
                            _bandFrames[_selectedBandIndex].BackgroundColor = Colors.Transparent;
                        }
                        else
                        {
                            _bandFrames[_selectedBandIndex].BorderColor = Colors.Transparent;
                            _bandFrames[_selectedBandIndex].BackgroundColor = _colorMap[colorName];
                        }

                        UpdateResistance();
                        ColorPickerGrid.IsVisible = false;
                        ColorPickerFrame.IsVisible = false;
                    }
                };

                ColorPickerGrid.Children.Add(colorBtn);
                Grid.SetRow(colorBtn, row);
                Grid.SetColumn(colorBtn, col);

                col++;
                if (col >= 5)
                {
                    col = 0;
                    row++;
                }
            }
        }

        private Color GetContrastColor(Color bgColor)
        {
            var luminance = (0.299 * bgColor.Red + 0.587 * bgColor.Green + 0.114 * bgColor.Blue);
            return luminance > 0.5 ? Colors.Black : Colors.White;
        }

        private void SetActiveBandButton(Button activeButton)
        {
            // 重置所有按钮颜色
            Btn3Band.BackgroundColor = Color.FromArgb("#3498db");
            Btn4Band.BackgroundColor = Color.FromArgb("#3498db");
            Btn5Band.BackgroundColor = Color.FromArgb("#3498db");
            Btn6Band.BackgroundColor = Color.FromArgb("#3498db");

            // 设置活动按钮颜色
            activeButton.BackgroundColor = Color.FromArgb("#27e7df");
            _activeBandButton = activeButton;
        }

        private void OnBandButtonClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.CommandParameter?.ToString(), out int band))
            {
                _bandCount = band;
                _selectedBandIndex = -1;
                GenerateBands(band);
                SetActiveBandButton(btn);
                ColorPickerGrid.IsVisible = false;
                ColorPickerFrame.IsVisible = false;

            }
        }

        private void GenerateBands(int count)
        {
            ColorBandsLayout.Children.Clear();
            ColorBandsLayout.ColumnDefinitions.Clear();
            BandMeaningGrid.Children.Clear();
            BandMeaningGrid.ColumnDefinitions.Clear();
            _bandFrames.Clear();
            _meaningLabels.Clear();

            // 根据环数调整间距
            double spacing = count switch
            {
                3 => 10,
                4 => 8,
                5 => 6,
                6 => 4,
                _ => 5
            };
            ColorBandsLayout.ColumnSpacing = spacing;
            BandMeaningGrid.ColumnSpacing = spacing;

            // 根据环数设置列定义
            for (int i = 0; i < count; i++)
            {
                ColorBandsLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                BandMeaningGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            }

            // 创建色环和含义标签
            for (int i = 0; i < count; i++)
            {
                // 默认颜色设置
                string defaultColor = "黑色";
                if (i == count - 1 && count > 3) defaultColor = "金色"; // 最后环默认为金色（公差）
                if (i == count - 2 && count > 3) defaultColor = "黑色"; // 乘数环默认为黑色
                if (count == 6 && i == 5) defaultColor = "棕色"; // 六环电阻的温度系数默认为棕色

                // 创建色环
                var bandFrame = new Frame
                {
                    BackgroundColor = _colorMap[defaultColor],
                    CornerRadius = 2,
                    WidthRequest = 10,
                    HeightRequest = 50, // 等于电阻高度
                    Padding = 0,
                    HasShadow = false,
                    BorderColor = Colors.Transparent
                };

                // 添加点击事件
                var tapGesture = new TapGestureRecognizer();
                int index = i;
                tapGesture.Tapped += (s, e) =>
                {
                    OnBandTapped(index);
                };
                bandFrame.GestureRecognizers.Add(tapGesture);

                _bandFrames.Add(bandFrame);
                ColorBandsLayout.Children.Add(bandFrame);
                Grid.SetColumn(bandFrame, i);

                // 创建含义标签
                var meaningLabel = new Label
                {
                    Text = "",
                    FontSize = 12,
                    TextColor = Colors.Black,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                   
                };

                _meaningLabels.Add(meaningLabel);
                BandMeaningGrid.Children.Add(meaningLabel);
                Grid.SetColumn(meaningLabel, i);
            }

            UpdateResistance();
        }

        private void OnBandTapped(int bandIndex)
        {
            try
            {
                if (bandIndex < 0 || bandIndex >= _bandFrames.Count)
                    return;

                // 高亮当前选中的色环
                foreach (var frame in _bandFrames)
                {
                    frame.BorderColor = Colors.Transparent;
                }

                _bandFrames[bandIndex].BorderColor = Colors.White;
                _selectedBandIndex = bandIndex;

                // 显示颜色选择器
                ColorPickerGrid.IsVisible = true;
                ColorPickerFrame.IsVisible = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"错误: {ex.Message}");
            }
        }

        private void UpdateResistance()
        {
            try
            {
                if (_bandFrames.Count < 3) return;

                // 重置PPM显示
                PpmLabel.Text = "";

                // 获取色环颜色名称
                List<string> colors = new();
                foreach (var frame in _bandFrames)
                {
                    var frameColor = frame.BackgroundColor;

                    // 特殊处理无色环
                    if (frame.BackgroundColor == Colors.Transparent)
                    {
                        colors.Add("无色");
                        continue;
                    }

                    string colorName = _colorMap.FirstOrDefault(x =>
                        x.Value.Red == frameColor.Red &&
                        x.Value.Green == frameColor.Green &&
                        x.Value.Blue == frameColor.Blue).Key ?? "黑色";
                    colors.Add(colorName);
                }

                // 更新含义标签
                UpdateMeaningLabels(colors);

                // 计算电阻值
                int value = 0;
                double multiplier = 1;
                double tolerance = 20; // 默认公差20%
                int ppm = 0; // 温度系数
                string toleranceText = "±20%";

                if (_bandCount == 3)
                {
                    value = _digitValues[colors[0]] * 10 + _digitValues[colors[1]];
                    multiplier = _multipliers[colors[2]];
                    tolerance = 5; // 3环默认公差5%
                    toleranceText = "±5%";
                }
                else if (_bandCount == 4)
                {
                    value = _digitValues[colors[0]] * 10 + _digitValues[colors[1]];
                    multiplier = _multipliers[colors[2]];
                    if (_tolerances.TryGetValue(colors[3], out double tol))
                    {
                        tolerance = tol;
                        toleranceText = $"±{tol}%";
                    }
                }
                else if (_bandCount >= 5)
                {
                    value = _digitValues[colors[0]] * 100 +
                            _digitValues[colors[1]] * 10 +
                            _digitValues[colors[2]];
                    multiplier = _multipliers[colors[3]];
                    if (_tolerances.TryGetValue(colors[4], out double tol))
                    {
                        tolerance = tol;
                        toleranceText = $"±{tol}%";
                    }

                    // 六环电阻的温度系数
                    if (_bandCount == 6 && colors.Count >= 6)
                    {
                        if (_ppmValues.TryGetValue(colors[5], out int ppmValue))
                        {
                            ppm = ppmValue;
                            PpmLabel.Text = $"温度系数: {ppm} ppm";
                        }
                    }
                }

                double resistance = value * multiplier;
                ResultLabel.Text = FormatResistance(resistance);
                ToleranceLabel.Text = $"公差: {toleranceText}";
            }
            catch (Exception ex)
            {
                ResultLabel.Text = "无法计算";
                ToleranceLabel.Text = $"错误: {ex.Message}";
            }
        }

        private void UpdateMeaningLabels(List<string> colors)
        {
            for (int i = 0; i < colors.Count; i++)
            {
                string meaning = "";

                // 根据环的位置确定含义
                if (_bandCount == 3)
                {
                    if (i == 0 || i == 1)
                        meaning = _digitValues.ContainsKey(colors[i]) ? _digitValues[colors[i]].ToString() : "?";
                    else if (i == 2)
                        meaning = $"×{_multipliers[colors[i]]}";
                }
                else if (_bandCount == 4)
                {
                    if (i == 0 || i == 1)
                        meaning = _digitValues.ContainsKey(colors[i]) ? _digitValues[colors[i]].ToString() : "?";
                    else if (i == 2)
                        meaning = $"×{_multipliers[colors[i]]}";
                    else if (i == 3)
                        meaning = _tolerances.ContainsKey(colors[i]) ? $"±{_tolerances[colors[i]]}%" : "?";
                }
                else if (_bandCount == 5)
                {
                    if (i < 3)
                        meaning = _digitValues.ContainsKey(colors[i]) ? _digitValues[colors[i]].ToString() : "?";
                    else if (i == 3)
                        meaning = $"×{_multipliers[colors[i]]}";
                    else if (i == 4)
                        meaning = _tolerances.ContainsKey(colors[i]) ? $"±{_tolerances[colors[i]]}%" : "?";
                }
                else if (_bandCount == 6)
                {
                    if (i < 3)
                        meaning = _digitValues.ContainsKey(colors[i]) ? _digitValues[colors[i]].ToString() : "?";
                    else if (i == 3)
                        meaning = $"×{_multipliers[colors[i]]}";
                    else if (i == 4)
                        meaning = _tolerances.ContainsKey(colors[i]) ? $"±{_tolerances[colors[i]]}%" : "?";
                    else if (i == 5)
                        meaning = _ppmValues.ContainsKey(colors[i]) ? $"{_ppmValues[colors[i]]} ppm" : "?";
                }

                _meaningLabels[i].Text = meaning;
            }
        }

        private string FormatResistance(double value)
        {
            if (value >= 1_000_000)
                return $"{value / 1_000_000:F2} MΩ";
            if (value >= 1_000)
                return $"{value / 1_000:F2} kΩ";
            if (value < 1)
                return $"{value:F2} Ω";
            return $"{value:F0} Ω";
        }
    }
}