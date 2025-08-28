using System;
using Microsoft.Maui.Controls;

namespace MauiApp2.page
{
    public partial class ValveOpeningPage : ContentPage
    {
        public static List<CvDataEntry> CvDataList = new List<CvDataEntry>
    {
        // 表1
        new CvDataEntry { NominalDiameter = 20, ValveSeatDiameter = 10, Cv_EQP = 2.5, Cv_Linear = 0, Stroke = 16 },
        new CvDataEntry { NominalDiameter = 20, ValveSeatDiameter = 15, Cv_EQP = 4.0, Cv_Linear = 0, Stroke = 16 },
        new CvDataEntry { NominalDiameter = 20, ValveSeatDiameter = 20, Cv_EQP = 8.0, Cv_Linear = 10, Stroke = 16 },

        new CvDataEntry { NominalDiameter = 25, ValveSeatDiameter = 15, Cv_EQP = 4.0, Cv_Linear = 0, Stroke = 16 },
        new CvDataEntry { NominalDiameter = 25, ValveSeatDiameter = 20, Cv_EQP = 8.0, Cv_Linear = 10, Stroke = 16 },
        new CvDataEntry { NominalDiameter = 25, ValveSeatDiameter = 25, Cv_EQP = 13.0, Cv_Linear = 16, Stroke = 16 },

        new CvDataEntry { NominalDiameter = 32, ValveSeatDiameter = 20, Cv_EQP = 8.0, Cv_Linear = 10, Stroke = 16 },
        new CvDataEntry { NominalDiameter = 32, ValveSeatDiameter = 25, Cv_EQP = 13.0, Cv_Linear = 16, Stroke = 16 },
        new CvDataEntry { NominalDiameter = 32, ValveSeatDiameter = 32, Cv_EQP = 20.0, Cv_Linear = 25, Stroke = 16 },

        new CvDataEntry { NominalDiameter = 40, ValveSeatDiameter = 25, Cv_EQP = 13.0, Cv_Linear = 16, Stroke = 25 },
        new CvDataEntry { NominalDiameter = 40, ValveSeatDiameter = 32, Cv_EQP = 20.0, Cv_Linear = 25, Stroke = 25 },
        new CvDataEntry { NominalDiameter = 40, ValveSeatDiameter = 40, Cv_EQP = 30.0, Cv_Linear = 35, Stroke = 25 },

        new CvDataEntry { NominalDiameter = 50, ValveSeatDiameter = 32, Cv_EQP = 20.0, Cv_Linear = 25, Stroke = 25 },
        new CvDataEntry { NominalDiameter = 50, ValveSeatDiameter = 40, Cv_EQP = 30.0, Cv_Linear = 35, Stroke = 25 },
        new CvDataEntry { NominalDiameter = 50, ValveSeatDiameter = 50, Cv_EQP = 46.0, Cv_Linear = 55, Stroke = 25 },

        new CvDataEntry { NominalDiameter = 65, ValveSeatDiameter = 40, Cv_EQP = 30.0, Cv_Linear = 35, Stroke = 40 },
        new CvDataEntry { NominalDiameter = 65, ValveSeatDiameter = 50, Cv_EQP = 46.0, Cv_Linear = 55, Stroke = 40 },
        new CvDataEntry { NominalDiameter = 65, ValveSeatDiameter = 65, Cv_EQP = 75.0, Cv_Linear = 85, Stroke = 40 },

        new CvDataEntry { NominalDiameter = 80, ValveSeatDiameter = 50, Cv_EQP = 46.0, Cv_Linear = 55, Stroke = 40 },
        new CvDataEntry { NominalDiameter = 80, ValveSeatDiameter = 65, Cv_EQP = 75.0, Cv_Linear = 85, Stroke = 40 },
        new CvDataEntry { NominalDiameter = 80, ValveSeatDiameter = 80, Cv_EQP = 110.0, Cv_Linear = 135, Stroke = 40 },

        new CvDataEntry { NominalDiameter = 100, ValveSeatDiameter = 65, Cv_EQP = 75.0, Cv_Linear = 85, Stroke = 40 },
        new CvDataEntry { NominalDiameter = 100, ValveSeatDiameter = 80, Cv_EQP = 110.0, Cv_Linear = 135, Stroke = 40 },
        new CvDataEntry { NominalDiameter = 100, ValveSeatDiameter = 100, Cv_EQP = 185.0, Cv_Linear = 210, Stroke = 40 },

        new CvDataEntry { NominalDiameter = 125, ValveSeatDiameter = 80, Cv_EQP = 110.0, Cv_Linear = 135, Stroke = 60 },
        new CvDataEntry { NominalDiameter = 125, ValveSeatDiameter = 100, Cv_EQP = 185.0, Cv_Linear = 210, Stroke = 60 },
        new CvDataEntry { NominalDiameter = 125, ValveSeatDiameter = 125, Cv_EQP = 280.0, Cv_Linear = 310, Stroke = 60 },

        new CvDataEntry { NominalDiameter = 150, ValveSeatDiameter = 100, Cv_EQP = 185.0, Cv_Linear = 210, Stroke = 60 },
        new CvDataEntry { NominalDiameter = 150, ValveSeatDiameter = 125, Cv_EQP = 280.0, Cv_Linear = 310, Stroke = 60 },
        new CvDataEntry { NominalDiameter = 150, ValveSeatDiameter = 150, Cv_EQP = 365.0, Cv_Linear = 425, Stroke = 60 },

        new CvDataEntry { NominalDiameter = 200, ValveSeatDiameter = 125, Cv_EQP = 280.0, Cv_Linear = 310, Stroke = 60 },
        new CvDataEntry { NominalDiameter = 200, ValveSeatDiameter = 150, Cv_EQP = 365.0, Cv_Linear = 425, Stroke = 60 },
        new CvDataEntry { NominalDiameter = 200, ValveSeatDiameter = 200, Cv_EQP = 650.0, Cv_Linear = 700, Stroke = 60 },

        new CvDataEntry { NominalDiameter = 250, ValveSeatDiameter = 150, Cv_EQP = 365.0, Cv_Linear = 425, Stroke = 100 },
        new CvDataEntry { NominalDiameter = 250, ValveSeatDiameter = 200, Cv_EQP = 650.0, Cv_Linear = 700, Stroke = 100 },
        new CvDataEntry { NominalDiameter = 250, ValveSeatDiameter = 250, Cv_EQP = 960.0, Cv_Linear = 1050, Stroke = 100 },

        new CvDataEntry { NominalDiameter = 300, ValveSeatDiameter = 200, Cv_EQP = 650.0, Cv_Linear = 700, Stroke = 100 },
        new CvDataEntry { NominalDiameter = 300, ValveSeatDiameter = 250, Cv_EQP = 960.0, Cv_Linear = 1050, Stroke = 100 },
        new CvDataEntry { NominalDiameter = 300, ValveSeatDiameter = 300, Cv_EQP = 1300.0, Cv_Linear = 1500, Stroke = 100 },

        new CvDataEntry { NominalDiameter = 350, ValveSeatDiameter = 350, Cv_EQP = 1600.0, Cv_Linear = 1900, Stroke = 130 },

        new CvDataEntry { NominalDiameter = 400, ValveSeatDiameter = 400, Cv_EQP = 1800.0, Cv_Linear = 2000, Stroke = 130 },

        new CvDataEntry { NominalDiameter = 450, ValveSeatDiameter = 450, Cv_EQP = 2250.0, Cv_Linear = 2450, Stroke = 130 }
    };

        public ValveOpeningPage()
        {
            InitializeComponent();
            // 示例：初始化 DN 下拉框
            var dnList = CvDataList.Select(x => x.NominalDiameter).Distinct().OrderBy(x => x).ToList();
            DnPicker.ItemsSource = dnList;

            ValveTypePicker.ItemsSource = ValveData.ValveTypeList;
        }



        // 通径选择改变时：更新对应的阀座直径选项
        private void DnPicker_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (DnPicker.SelectedItem is int selectedDN)
            {
                var seatDiameters = CvDataList
                    .Where(x => x.NominalDiameter == selectedDN)
                    .Select(x => x.ValveSeatDiameter)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                DsPicker.ItemsSource = seatDiameters;
                DsPicker.SelectedIndex = -1; // 清空选择
            }
        }

        // 任意选择变更时，尝试更新 Cv 值
        private void AnySelectionChanged(object sender, EventArgs e)
        {
            if (DnPicker.SelectedItem is int dn && DsPicker.SelectedItem is double seat)
            {
                var match = CvDataList.FirstOrDefault(x => x.NominalDiameter == dn && x.ValveSeatDiameter == seat);
                if (match != null)
                {
                    if (CharacteristicPicker.SelectedItem?.ToString().Contains("等百分比") == true)
                        CvRatedEntry.Text = match.Cv_EQP.ToString("F2");
                    else if (CharacteristicPicker.SelectedItem?.ToString().Contains("线性") == true)
                        CvRatedEntry.Text = match.Cv_Linear.ToString("F2");
                    else
                        CvRatedEntry.Text = ""; // 快开型需手动填写
                }
            }
        }

        //根据阀门类型选择R
        private void ValveTypePicker_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ValveTypePicker.SelectedItem is ValveTypeInfo selected)
            {
                RangeabilityEntry.Text = selected.RValue.ToString();
            }
        }

        // 计算按钮点击事件
        private async void OnCalculateClicked(object sender, EventArgs e)
        {
            try
            {
                // 读取用户输入参数
                double cv = double.Parse(CvEntry.Text);
                double cvRated = double.Parse(CvRatedEntry.Text);
                double R = double.Parse(RangeabilityEntry.Text);

                // 防止非法输入
                if (cv <= 0 || cvRated <= 0 || R <= 1)
                {
                    await DisplayAlert("错误", "请确保 Cv、Cvₙ > 0 且 R > 1。", "确定");
                    return;
                }

                // 不同流量特性的开度计算公式
                string characteristic = CharacteristicPicker.SelectedItem?.ToString() ?? "";

                double opening = 0;

                if (characteristic.Contains("等百分比"))
                {
                    // 等百分比开度公式：Cv = Cvₙ * (R ^ (h - 1))
                    opening = Math.Log(cv / cvRated) / Math.Log(R) + 1;
                    opening = Math.Clamp(opening * 100, 0, 100); // 这里需要乘 100
                }
                else if (characteristic.Contains("线性"))
                {
                    // 使用经验公式反解归一化开度 h，再转为百分比
                    // Q/Qmax = Cv / Cvₙ = (1/R) * [1 + (R - 1) * h]
                    // => h = (R * (Cv / Cvₙ) - 1) / (R - 1)

                    double y = cv / cvRated; // Cv / Cvₙ

                    double denominator = R - 1;
                    double numerator = R * y - 1;

                    if (denominator <= 0 || numerator < 0)
                    {
                        await DisplayAlert("错误", "输入值导致非法计算，请检查 Cv、Cvₙ 和 R 的输入。", "确定");
                        return;
                    }

                    double h = numerator / denominator; // 归一化开度
                    opening = Math.Clamp(h * 100, 0, 100); // 转换为百分比并限制范围
                }
                else if (characteristic.Contains("快开型"))
                {
                    // 快开型简化处理：Cv = Cvₙ * h^0.5
                    opening = Math.Sqrt(cv / cvRated);
                    opening = Math.Clamp(opening * 100, 0, 100); // 这里需要乘 100
                }
                else
                {
                    await DisplayAlert("错误", "请选择流量特性。", "确定");
                    return;
                }

                // 显示结果
                OpeningResultLabel.Text = $"{opening:F3} %";
                    
                ResultFrame.IsVisible = true;
            }
            catch (Exception ex)
            {
                await DisplayAlert("错误", $"输入格式错误，请检查所有字段。\n{ex.Message}", "确定");
            }
        }
    }
}
public class CvDataEntry
{
    public int NominalDiameter { get; set; } // 公称通径 DN
    public double ValveSeatDiameter { get; set; } // 阀座直径
    public double Cv_EQP { get; set; } // 等百分比 EQ%
    public double Cv_Linear { get; set; } // 线性 Linear
    public int Stroke { get; set; } // 额定行程 mm
}

public class ValveTypeInfo
{
    public string Name { get; set; }
    public int RValue { get; set; }

    public override string ToString() => Name;
}

public static class ValveData
{
    public static List<ValveTypeInfo> ValveTypeList { get; } = new()
    {
        new ValveTypeInfo { Name = "单座阀", RValue = 30 },
        new ValveTypeInfo { Name = "双座阀", RValue = 50 },
        new ValveTypeInfo { Name = "套筒阀", RValue = 50 },
        new ValveTypeInfo { Name = "球阀", RValue = 300 },
        new ValveTypeInfo { Name = "蝶阀", RValue = 20 },
        new ValveTypeInfo { Name = "偏心旋转阀", RValue = 100 },
        new ValveTypeInfo { Name = "三通分流、合流阀", RValue = 10 },
        new ValveTypeInfo { Name = "阀体分离阀", RValue = 30 },
        new ValveTypeInfo { Name = "精小型P、M，CV300系列", RValue = 50 },
        new ValveTypeInfo { Name = "轻小型P、N、M、S", RValue = 30 },
        new ValveTypeInfo { Name = "多级降压式套筒", RValue = 50 }
    };
}
