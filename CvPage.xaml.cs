using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace MauiApp2.page
{
    public partial class CvPage : ContentPage
    {
        private string selectedFluidType = "液体";
        private string calculationInfo = string.Empty;
        private bool Xz = false;
        private bool isInitialized = false;

        // 阀门选项数据
        private List<ValveOption> valveOptions = new()
        {
            new() { ValveType = "单座", TrimType = "柱塞形", FlowDirection = "流开", FL = 0.90, xT = 0.72 },
            new() { ValveType = "单座", TrimType = "柱塞形", FlowDirection = "流闭", FL = 0.80, xT = 0.55 },
            new() { ValveType = "单座", TrimType = "套筒形", FlowDirection = "流开", FL = 0.90, xT = 0.75 },
            new() { ValveType = "单座", TrimType = "套筒形", FlowDirection = "流闭", FL = 0.80, xT = 0.70 },
            new() { ValveType = "角形", TrimType = "套筒形", FlowDirection = "流开", FL = 0.85, xT = 0.65 },
            new() { ValveType = "角形", TrimType = "套筒形", FlowDirection = "流闭", FL = 0.80, xT = 0.60 },
            new() { ValveType = "角形", TrimType = "柱塞形", FlowDirection = "流开", FL = 0.90, xT = 0.72 },
            new() { ValveType = "角形", TrimType = "柱塞形", FlowDirection = "流闭", FL = 0.80, xT = 0.65 },
            new() { ValveType = "双座", TrimType = "柱塞形", FlowDirection = "任意", FL = 0.85, xT = 0.70 },
            new() { ValveType = "双座", TrimType = "V形", FlowDirection = "任意", FL = 0.90, xT = 0.75 },
            new() { ValveType = "偏心旋转阀", TrimType = "偏心", FlowDirection = "流开", FL = 0.85, xT = 0.61 },
            new() { ValveType = "蝶阀", TrimType = "90°全开", FlowDirection = "任意", FL = 0.55, xT = 0.20 },
            new() { ValveType = "蝶阀", TrimType = "60°全开", FlowDirection = "任意", FL = 0.68, xT = 0.38 },
            new() { ValveType = "球阀", TrimType = "标准O形", FlowDirection = "任意", FL = 0.55, xT = 0.15 },
        };

        // 气体和蒸汽条件数据
        private List<SteamOrGasCondition> steamOrGasCondition = new()
        {
            new SteamOrGasCondition { Name = "乙炔", Name1 = "C2H2", M = "26.04", Gamma = 1.30, Fγ = 0.929, Pc = 6140, Pt = 309 },
            new SteamOrGasCondition { Name = "空气", M = "28.97", Gamma = 1.40, Fγ = 1.000, Pc = 3771, Pt = 133 },
            new SteamOrGasCondition { Name = "氨", Name1 = "NH3", M = "17.03", Gamma = 1.32, Fγ = 0.943, Pc = 11400, Pt = 406 },
            new SteamOrGasCondition { Name = "氩", Name1 = "Ar", M = "39.948", Gamma = 1.67, Fγ = 1.191, Pc = 4870, Pt = 151 },
            new SteamOrGasCondition { Name = "苯", Name1 = "C6H6", M = "78.11", Gamma = 1.12, Fγ = 0.800, Pc = 4924, Pt = 562 },
            new SteamOrGasCondition { Name = "异丁烷", Name1 = "C4H9", M = "58.12", Gamma = 1.10, Fγ = 0.784, Pc = 3638, Pt = 408 },
            new SteamOrGasCondition { Name = "丁烷", Name1 = "C1H20", M = "58.12", Gamma = 1.11, Fγ = 0.793, Pc = 3800, Pt = 425 },
            new SteamOrGasCondition { Name = "异丁烯", Name1 = "C1H2", M = "56.11", Gamma = 1.11, Fγ = 0.790, Pc = 4000, Pt = 418 },
            new SteamOrGasCondition { Name = "二氧化碳", Name1 = "CO2", M = "44.01", Gamma = 1.30, Fγ = 0.929, Pc = 7387, Pt = 304 },
            new SteamOrGasCondition { Name = "一氧化碳", Name1 = "CO", M = "28.01", Gamma = 1.40, Fγ = 1.000, Pc = 3496, Pt = 133 },
            new SteamOrGasCondition { Name = "氯气", Name1 = "Cl2", M = "70.906", Gamma = 1.31, Fγ = 0.934, Pc = 7980, Pt = 417 },
            new SteamOrGasCondition { Name = "乙烷", Name1 = "C2H4", M = "30.07", Gamma = 1.22, Fγ = 0.871, Pc = 4884, Pt = 305 },
            new SteamOrGasCondition { Name = "乙烯", Name1 = "C2H4", M = "28.05", Gamma = 1.22, Fγ = 0.871, Pc = 5040, Pt = 283 },
            new SteamOrGasCondition { Name = "氟", Name1 = "F2", M = "18.998", Gamma = 1.36, Fγ = 0.970, Pc = 5215, Pt = 144 },
            new SteamOrGasCondition { Name = "氟里昂11", Name1 = "CCI3F", M = "137.37", Gamma = 1.14, Fγ = 0.811, Pc = 4409, Pt = 471 },
            new SteamOrGasCondition { Name = "氟里昂12", Name1 = "CCI2F2", M = "120.91", Gamma = 1.13, Fγ = 0.807, Pc = 4114, Pt = 385 },
            new SteamOrGasCondition { Name = "氟里昂13", Name1 = "CCIF", M = "104.46", Gamma = 1.14, Fγ = 0.814, Pc = 3869, Pt = 302 },
            new SteamOrGasCondition { Name = "氟里昂22", Name1 = "CHCIF2", M = "80.47", Gamma = 1.18, Fγ = 0.846, Pc = 4977, Pt = 369 },
            new SteamOrGasCondition { Name = "氦", Name1 = "He", M = "4.003", Gamma = 1.66, Fγ = 1.186, Pc = 229, Pt = 5.25 },
            new SteamOrGasCondition { Name = "庚烷", Name1 = "C2H36", M = "100.20", Gamma = 1.05, Fγ = 0.750, Pc = 2736, Pt = 540 },
            new SteamOrGasCondition { Name = "氢", Name1 = "H2", M = "2.016", Gamma = 1.41, Fγ = 1.007, Pc = 1297, Pt = 33.25 },
            new SteamOrGasCondition { Name = "氯化氢", Name1 = "HCl", M = "36.46", Gamma = 1.41, Fγ = 1.007, Pc = 8319, Pt = 325 },
            new SteamOrGasCondition { Name = "氟化氢", Name1 = "HF", M = "20.01", Gamma = 0.97, Fγ = 0.691, Pc = 6485, Pt = 461 },
            new SteamOrGasCondition { Name = "甲烷", Name1 = "CH4", M = "16.04", Gamma = 1.32, Fγ = 0.943, Pc = 4600, Pt = 191 },
            new SteamOrGasCondition { Name = "天然气", M = "17.74", Gamma = 1.27, Fγ = 0.907, Pc = 4634, Pt = 203 },
            new SteamOrGasCondition { Name = "氖", Name1 = "Ne", M = "20.179", Gamma = 1.64, Fγ = 1.171, Pc = 2726, Pt = 44.45 },
            new SteamOrGasCondition { Name = "氮", Name1 = "N2", M = "28.013", Gamma = 1.40, Fγ = 1.000, Pc = 3394, Pt = 126 },
            new SteamOrGasCondition { Name = "氧", Name1 = "O2", M = "32", Gamma = 1.40, Fγ = 1.000, Pc = 5040, Pt = 155 },
            new SteamOrGasCondition { Name = "二氧化硫", Name1 = "SO2", M = "64.06", Gamma = 1.26, Fγ = 0.900, Pc = 7822, Pt = 430 },
            new SteamOrGasCondition { Name = "饱和蒸汽", M = "18.016", Gamma = 1.25, Fγ = 0.893, Pc = 22119, Pt = 647 , Note = 1.32},
            new SteamOrGasCondition { Name = "过热蒸汽", M = "18.016", Gamma = 1.315, Fγ = 0.939, Pc = 22119, Pt = 647 , Note = 0.943},
            new SteamOrGasCondition { Name = "饱和蒸汽（100℃）",  M = "18.016"   ,    Gamma = 1.31, Fγ = 0.939, Pc = 22119, Pt = 647,  },
            new SteamOrGasCondition { Name = "过热蒸汽（150℃）",  M = "18.016"   ,    Gamma = 1.29, Fγ = 0.935, Pc = 22119, Pt = 647,  },
            new SteamOrGasCondition { Name = "过热蒸汽（200℃）",  M = "18.016"   ,     Gamma = 1.28, Fγ = 0.931, Pc = 22119, Pt = 647,  },
            new SteamOrGasCondition { Name = "过热蒸汽（250℃）",  M = "18.016"   ,    Gamma = 1.27, Fγ = 0.927, Pc = 22119, Pt = 647,  },
        };

        // 通过DllImport调用CoolProp库中的PropsSI函数计算物性
        [DllImport("libCoolProp.so", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        public static extern double PropsSI(string output, string name1, double value1, string name2, double value2, string fluid);

        public CvPage()
        {
            InitializeComponent();

            // 设置初始状态
            SelectFluid("液体");
            FormulaImage.Source = ImageSource.FromFile("formula_water.png");
            isInitialized = true;
            s1.IsVisible = false;
        }

        private void UpdateButtonVisualState(Button button, bool isSelected)
        {
            VisualStateManager.GoToState(button, isSelected ? "Selected" : "Normal");
        }

        private void OnFluidTypeSelected(object sender, EventArgs e)
        {
            if (sender is Button button && button != null)
            {
                SelectFluid(button.Text);
                s2.IsVisible = true;
                s1.IsVisible = false;
            }
        }

        private void SelectFluid(string fluidType)
        {
            selectedFluidType = fluidType;

            // 更新按钮状态
            UpdateButtonVisualState(WaterButton, fluidType == "液体");
            UpdateButtonVisualState(SteamButton, fluidType == "蒸汽");
            UpdateButtonVisualState(GasButton, fluidType == "气体");

            // 更新参数卡片可见性
            WaterParamsCard.IsVisible = fluidType == "液体";
            SteamParamsCard.IsVisible = fluidType == "蒸汽";
            GasParamsCard.IsVisible = fluidType == "气体";

            // 更新公式图片
            UpdateFormulaImage(fluidType);

            // 清空结果
            ResultLabel.Text = "";
        }

        private void UpdateFormulaImage(string fluidType)
        {
            string imageName = fluidType switch
            {
                "液体" => "formula_water.png",
                "蒸汽" => "formula_steam.png",
                "气体" => "formula_gas.png",
                _ => "formula_water.png"
            };

            if (!string.IsNullOrEmpty(imageName))
            {
                FormulaImage.Source = ImageSource.FromFile(imageName);
            }
        }

        private void TextChangedFunction(object sender, TextChangedEventArgs e)
        {
            if (!isInitialized) return;

            // 仅当在蒸汽或气体参数卡片中时处理
            if (SteamParamsCard.IsVisible || GasParamsCard.IsVisible)
            {
                if (sender == γγ || sender == γγ_Gas)
                {
                    Entry entry = sender as Entry;
                    if (string.IsNullOrWhiteSpace(entry.Text))
                    {
                        Fy.Text = string.Empty;
                        Fy_Gas.Text = string.Empty;
                        return;
                    }

                    if (double.TryParse(entry.Text, out double γ))
                    {
                        double Fγ = γ / 1.4;
                        if (SteamParamsCard.IsVisible) Fy.Text = Fγ.ToString("F3");
                        if (GasParamsCard.IsVisible) Fy_Gas.Text = Fγ.ToString("F3");
                    }
                    else
                    {
                        if (SteamParamsCard.IsVisible) Fy.Text = string.Empty;
                        if (GasParamsCard.IsVisible) Fy_Gas.Text = string.Empty;
                    }
                }
            }
        }

        private async void OnValveOptionClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            if (button == null || !button.IsEnabled) return;

            button.IsEnabled = false;
            var result = await DisplayActionSheet("选择阀门选项", "取消", null,
                valveOptions.ConvertAll(v => v.Display).ToArray());

            if (!string.IsNullOrEmpty(result) && result != "取消")
            {
                var selectedOption = valveOptions.Find(v => v.Display == result);
                if (selectedOption != null)
                {
                    // 更新FL和xT值
                    FL.Text = selectedOption.FL.ToString("F2");

                    // 根据当前流体类型更新对应的xT控件
                    if (WaterParamsCard.IsVisible)
                    {
                        // 液体不需要xT
                    }
                    else if (SteamParamsCard.IsVisible)
                    {
                        xT.Text = selectedOption.xT.ToString("F2");
                    }
                    else if (GasParamsCard.IsVisible)
                    {
                        xT_Gas.Text = selectedOption.xT.ToString("F2");
                    }
                }
            }
            button.IsEnabled = true;
        }

        private async void OnConditionClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            if (button == null || !button.IsEnabled) return;

            button.IsEnabled = false;
            var result = await DisplayActionSheet("选择气体/蒸汽条件", "取消", null,
                steamOrGasCondition.ConvertAll(c => c.Display).ToArray());

            if (!string.IsNullOrEmpty(result) && result != "取消")
            {
                var selectedCondition = steamOrGasCondition.Find(c => c.Display == result);
                if (selectedCondition != null)
                {
                    // 根据当前流体类型更新对应的控件
                    if (SteamParamsCard.IsVisible)
                    {
                        γγ.Text = selectedCondition.Gamma.ToString("F3");
                        Fy.Text = selectedCondition.Fγ.ToString("F3");
                    }
                    else if (GasParamsCard.IsVisible)
                    {
                        γγ_Gas.Text = selectedCondition.Gamma.ToString("F3");
                        Fy_Gas.Text = selectedCondition.Fγ.ToString("F3");
                    }
                }
            }
            button.IsEnabled = true;
        }

        private void OnCalculateClicked(object sender, EventArgs e)
        {

            FormulaImage.Source = "";
            s1.IsVisible = true;
            s2.IsVisible = false;
            try
            {
                double Cv = 0;
                double Kv = 0;
                calculationInfo = $"[{selectedFluidType}] 计算路径：\n";

                switch (selectedFluidType)
                {
                    case "液体":
                        Cv = CalculateWaterCv();
                        break;
                    case "蒸汽":
                        Cv = CalculateSteamCv();
                        break;
                    case "气体":
                        Cv = CalculateGasCv();
                        break;
                }

                Kv = Cv * 0.865;
                ResultLabel.Text = $"{calculationInfo}\n计算结果：\nCv = {Cv:F3}\nKv = {Kv:F3}";
            }
            catch (Exception ex)
            {
                ResultLabel.Text = $"错误：{ex.Message}";
            }
        }

        private double CalculateWaterCv()
        {
            // 获取输入值
            double Qw = GetDoubleValue(this.Qw, "体积流量");
            double p1 = GetDoubleValue(this.P1, "上游压力");
            double p2 = GetDoubleValue(this.P2, "下游压力");
            double T1 = GetDoubleValue(this.T, "入口温度");
            double ρ = GetDoubleValue(this.ρ, "流体密度");

            // 查询当前条件下水的密度
            double T_K = T1 + 273.15;
            double P_Pa = p1 * 1000;
            double referenceDensity = PropsSI("D", "T", T_K, "P", P_Pa, "Water");

            // 计算比重 SG = ρ液体 / ρ水
            double SG = ρ / referenceDensity;
            calculationInfo += $"比重 SG: {SG:F4}\n";

            double deltaP = p1 - p2;
            calculationInfo += $"压差 ΔP: {deltaP:F2} kPa\n";

            if (CorrectionCheckBox.IsChecked)
            {
                double FL = GetDoubleValue(this.FL, "压力恢复系数");
                double Pv = GetDoubleValue(this.P, "饱和蒸汽压");
                double Pc = GetDoubleValue(this.Pc, "临界压力");

                //calculationInfo += $"压力恢复系数 FL: {FL:F2}\n";
                //calculationInfo += $"饱和蒸汽压 Pv: {Pv:F2} kPa\n";
                //calculationInfo += $"临界压力 Pc: {Pc:F2} kPa\n";

                double FF = 0.96 - 0.28 * Math.Sqrt(Pv / Pc);
                double criticalDeltaP = FL * FL * (p1 - FF * Pv);
                calculationInfo += $"临界压差 ΔPc: {criticalDeltaP:F2} kPa\n";

                if (deltaP < criticalDeltaP)
                {
                    calculationInfo += "→ 流动状态: 一般流动 (ΔP < ΔPc)\n";
                    calculationInfo += "公式: Cv = Qw / 0.0865 * √(SG / ΔP)\n";
                    return Qw / 0.0865 * Math.Sqrt(SG / deltaP);
                }
                else
                {
                    calculationInfo += "→ 流动状态: 发生汽蚀 (ΔP ≥ ΔPc)\n";
                    calculationInfo += "公式: Cv = Qw / (0.0865 * FL) * √(SG / (p1 - FF·Pv))\n";
                    return Qw / (0.0865 * FL) * Math.Sqrt(SG / (p1 - FF * Pv));
                }
            }
            else
            {
                calculationInfo += "→ 流动状态: 一般计算 (未使用汽蚀修正)\n";
                calculationInfo += "公式: Cv = Qw / 0.0865 * √(SG / ΔP)\n";
                return Qw / 0.0865 * Math.Sqrt(SG / deltaP);
            }
        }

        private double CalculateSteamCv()
        {
            // 获取输入值
            double ms = GetDoubleValue(this.ms, "质量流量");
            double p1 = GetDoubleValue(this.P1_Steam, "上游压力");
            double p2 = GetDoubleValue(this.P2_Steam, "下游压力");
            double ρ = GetDoubleValue(this.ρ_Steam, "流体密度");
            double xT = GetDoubleValue(this.xT, "压差比系数");
            double Fγ = GetDoubleValue(this.Fy, "比热比系数");

            //calculationInfo += $"质量流量: {ms:F2} kg/h\n";
            //calculationInfo += $"上游压力: {p1:F2} kPa\n";
            //calculationInfo += $"下游压力: {p2:F2} kPa\n";
            //calculationInfo += $"流体密度: {ρ:F4} kg/m³\n";
            //calculationInfo += $"压差比系数 xT: {xT:F3}\n";
            //calculationInfo += $"比热比系数 Fγ: {Fγ:F3}\n";

            double deltaP = p1 - p2;
            double ratio = deltaP / p1;
            double criticalRatio = Fγ * xT;
            calculationInfo += $"压差 ΔP: {deltaP:F2} kPa\n";
            calculationInfo += $"压差比: {ratio:F3}\n";
            calculationInfo += $"临界压差比: {criticalRatio:F3}\n";

            if (ratio < criticalRatio)
            {
                calculationInfo += "→ 流动状态: 亚临界流 (正常流动)\n";
                calculationInfo += "公式: Cv = ms / [2.73 * (1 - ΔP/(3·Fγ·xT)) * √(ΔP·ρ)]\n";
                double denominator = 2.73 * (1 - (ratio / (3 * Fγ * xT))) * Math.Sqrt(deltaP * ρ);
                return ms / denominator;
            }
            else
            {
                calculationInfo += "→ 流动状态: 阻塞流 (临界压降)\n";
                calculationInfo += "公式: Cv = ms / [0.66 * 2.73 * √(Fγ·xT·p1·ρ)]\n";
                double denominator = 0.66 * 2.73 * Math.Sqrt(Fγ * xT * p1 * ρ);
                return ms / denominator;
            }
        }

        private double CalculateGasCv()
        {
            // 获取输入值
            double Qa = GetDoubleValue(this.Qa, "体积流量");
            double Ta = GetDoubleValue(this.T_Gas, "入口温度");
            double p1 = GetDoubleValue(this.P1_Gas, "上游压力");
            double p2 = GetDoubleValue(this.P2_Gas, "下游压力");
            double xT = GetDoubleValue(this.xT_Gas, "压差比系数");
            double Fγ = GetDoubleValue(this.Fy_Gas, "比热比系数");

            //calculationInfo += $"体积流量: {Qa:F2} Nm³/h\n";
            //calculationInfo += $"入口温度: {Ta:F2} ℃\n";
            //calculationInfo += $"上游压力: {p1:F2} kPa\n";
            //calculationInfo += $"下游压力: {p2:F2} kPa\n";
            //calculationInfo += $"压差比系数 xT: {xT:F3}\n";
            //calculationInfo += $"比热比系数 Fγ: {Fγ:F3}\n";

            double deltaP = p1 - p2;
            double ratio = deltaP / p1;
            double criticalRatio = Fγ * xT;
            calculationInfo += $"压差 ΔP: {deltaP:F2} kPa\n";
            calculationInfo += $"压差比: {ratio:F3}\n";
            calculationInfo += $"临界压差比: {criticalRatio:F3}\n";

            // 转换为标准单位
            Qa = Qa / 60; // Nm³/h -> Nm³/min
            double T_K = Ta + 273.15; // ℃ -> K

            if (ratio < criticalRatio)
            {
                calculationInfo += "→ 流动状态: 亚临界流 (正常流动)\n";
                calculationInfo += "公式: Cv = [60·Qa·√((T+273.15)/(ΔP/p1))] / [4.17·p1·(1 - ΔP/p1/(3·Fγ·xT))]\n";
                double numerator = 60 * Qa * Math.Sqrt(T_K / (deltaP / p1));
                double denominator = 4.17 * p1 * (1 - (deltaP / p1) / (3 * Fγ * xT));
                return numerator / denominator;
            }
            else
            {
                calculationInfo += "→ 流动状态: 阻塞流 (临界压降)\n";
                calculationInfo += "公式: Cv = [60·Qa] / [0.667·4.17·p1·√((T+273.15)/(Fγ·xT))]\n";
                double numerator = 60 * Qa;
                double denominator = 0.667 * 4.17 * p1 * Math.Sqrt(T_K / (Fγ * xT));
                return numerator / denominator;
            }
        }

        private double GetDoubleValue(Entry entry, string paramName)
        {
            if (entry == null)
                throw new InvalidOperationException($"{paramName}输入控件未初始化");

            if (string.IsNullOrWhiteSpace(entry.Text))
                throw new InvalidOperationException($"{paramName}不能为空");

            if (double.TryParse(entry.Text, out double result))
                return result;

            throw new FormatException($"{paramName}值 '{entry.Text}' 无效");
        }
    }

    public class ValveOption
    {
        public string ValveType { get; set; }
        public string TrimType { get; set; }
        public string FlowDirection { get; set; }
        public double FL { get; set; }
        public double xT { get; set; }
        public string Display => $"{ValveType} - {TrimType} ({FlowDirection}) FL={FL:F2}, xT={xT:F2}";
    }

    public class SteamOrGasCondition
    {
        public string Name { get; set; }
        public string Name1 { get; set; }
        public string M { get; set; }
        public double Gamma { get; set; }
        public double Fγ { get; set; }
        public double Pc { get; set; }
        public double Pt { get; set; }
        public double? Note { get; set; }
        public string Display => $"{Name} (γ={Gamma:F3}, Fγ={Fγ:F3})";
    }
}