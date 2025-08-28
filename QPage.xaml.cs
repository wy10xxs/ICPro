using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using NPOI.SS.Formula.Functions;
using Org.BouncyCastle.Math.EC;
using Org.BouncyCastle.Tls;
using Org.BouncyCastle.Utilities.Zlib;
using SixLabors.Fonts.Tables.TrueType;
using static System.Net.WebRequestMethods;


namespace MauiApp2.page;

public partial class QPage : ContentPage
{
    private string selectedFluidType = string.Empty;
    private string calculationInfo = string.Empty;

    // private Dictionary<string, Entry> parameterEntries = new();
    private Dictionary<string, Button> fluidButtons = new();

    // 控件映射字典：参数名 => Entry 控件
    private readonly Dictionary<string, Entry> _parameterMap = new();

    // 通过DllImport调用CoolProp库中的PropsSI函数计算物性
    [DllImport("libCoolProp.so", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern double PropsSI(string output, string name1, double value1, string name2, double value2, string fluid);


    public QPage()
	{
		InitializeComponent();

        // 初始化按钮字典
        fluidButtons["液体"] = WaterButton;
        fluidButtons["蒸汽"] = SteamButton;
        fluidButtons["气体"] = GasButton;

        // 页面加载默认选择“水”
        SelectFluid("液体");
        UpdateGrid("液体");
        UpdateGrid1();
    }
    //在 OnAppearing 或构造函数中注册控件（确保 x:Name 控件已实例化）
    protected override void OnAppearing()
    {
        base.OnAppearing();
        SetButtonState(CvButton);
        // 初始化为 C1 勾选，C2 不勾选（或反之）
        C1.IsChecked = true;
        C2.IsChecked = false;

        UpdateN9Value(); // 初始化常数

        // 安全注册 Entry 控件
        RegisterParameter("Cv", Cv);
        RegisterParameter("p1", P1);
        RegisterParameter("p2", P2);
        RegisterParameter("FL", FL);
        RegisterParameter("Pc", Pc);
        RegisterParameter("Pv", P);
        RegisterParameter("T1", T);
        RegisterParameter("ρ", ρ);
        RegisterParameter("xT", xT);
        RegisterParameter("Fγ", Fy);
        RegisterParameter("γ", γγ);
        RegisterParameter("d", d);
        RegisterParameter("Z", Z);
        RegisterParameter("M", M);
        RegisterParameter("Fp", Fp);
        RegisterParameter("FLp", FLp);
        RegisterParameter("U", U);
        RegisterParameter("Fd", Fd);
        RegisterParameter("Zs", Zs);
        RegisterParameter("Q", Q);
    }
    //注册函数封装
    private void RegisterParameter(string key, Entry entry)
    {
        if (!_parameterMap.ContainsKey(key) && entry != null)
        {
            _parameterMap[key] = entry;
        }
    }
    //解析参数
    private double GetParameter(string key)
    {
        if (_parameterMap.TryGetValue(key, out Entry entry))
        {
            if (string.IsNullOrWhiteSpace(entry.Text))
                throw new InvalidOperationException($"参数 '{key}' 不能为空。");

            if (double.TryParse(entry.Text, out double result))
                return result;

            throw new FormatException($"参数 '{key}' 的值 '{entry.Text}' 无法解析为数值。");
        }

        throw new KeyNotFoundException($"参数 '{key}' 未注册。");
    }



    private void OnFluidTypeSelected(object sender, EventArgs e)
    {
        if (sender is Button button)
        {
            SelectFluid(button.Text);
        }
    }

    private void SelectFluid(string fluidType)
    {
        selectedFluidType = fluidType;
        HighlightSelectedButton(fluidType);
        ResultLabel.Text = string.Empty;
        UpdateGrid(fluidType);
        UpdateGrid1();
        SetButtonState(CvButton);
    }

    private void HighlightSelectedButton(string selectedType)
    {
        foreach (var pair in fluidButtons)
        {
            if (pair.Key == selectedType)
            {
                pair.Value.BackgroundColor = Colors.DodgerBlue;
                pair.Value.TextColor = Colors.White;
            }
            else
            {
                pair.Value.BackgroundColor = Colors.DarkBlue;
                pair.Value.TextColor = Colors.White;
            }
        }
    }

    private void OnCvorQSelected(object sender, EventArgs e)
    {
        if (sender is Button clickedButton)
        {
            SetButtonState(clickedButton);
        }
    }
    bool isCvSelected = true;
    private void SetButtonState(Button selectedButton)
    {
            // 互斥逻辑：点击一个按钮，另一个按钮取消选中
             isCvSelected = selectedButton == CvButton;

            CvButton.BackgroundColor = isCvSelected ? Colors.DodgerBlue : Colors.White;
            QButton.BackgroundColor = isCvSelected ? Colors.White : Colors.DarkBlue;
            CvButton.TextColor = isCvSelected ? Colors.White : Colors.Black;
            QButton.TextColor = isCvSelected ? Colors.Black : Colors.White;

        if (isCvSelected)
        {
            Cv.IsVisible = cvlable.IsVisible = false;

            Q.IsVisible = qq3.IsVisible = qq1.IsVisible = true;

        }
        else 
        {
            Cv.IsVisible = cvlable.IsVisible = true;

            Q.IsVisible = qq3.IsVisible = qq1.IsVisible = false;
        }
    }






    //更新隐藏显示输入选项参数

    private bool Isvalve = false;
    private void OnCheckBoxCheckedChanged(object sender, CheckedChangedEventArgs e)
    {
        Isvalve = e.Value;
        UpdateGrid1();
    }
    private void UpdateGrid1()
    {

        int[] HiddenRows = { 15,16,17,18,20 };
        int[] gasHiddenRows = { 15,17,18,19};
        foreach (var child in ParameterInputArea.Children)
        {
            if (child is VisualElement element)
            {
                int rowIndex = Grid.GetRow(element);
                if (selectedFluidType == "液体" && HiddenRows.Contains(rowIndex) ||
                    (selectedFluidType == "蒸汽" && gasHiddenRows.Contains(rowIndex)) ||
                    (selectedFluidType == "气体" && gasHiddenRows.Contains(rowIndex)))
                {
                    element.IsVisible = Isvalve;
                }
            }
        }
    }
    private void UpdateGrid(string fluidType)
    {
        int[] waterHiddenRows = { 3,8, 9, 10, 12, 13,19,20 };
        int[] steamHiddenRows = { 6,7,16 };
        int[] gasHiddenRows = { 6,7,16 };

        foreach (var child in ParameterInputArea.Children)
        {
            if (child is VisualElement element)
            {
                int rowIndex = Grid.GetRow(element);
                element.IsVisible = true; // 先全部显示

                if ((fluidType == "液体" && waterHiddenRows.Contains(rowIndex)) ||
                    (fluidType == "蒸汽" && steamHiddenRows.Contains(rowIndex)) ||
                    (fluidType == "气体" && gasHiddenRows.Contains(rowIndex)))
                {
                    element.IsVisible = false;
                }
            }
        }

        // 同时调整 RowDefinitions 高度
        for (int i = 0; i < ParameterInputArea.RowDefinitions.Count; i++)
        {
            ParameterInputArea.RowDefinitions[i].Height = GridLength.Auto; // 默认恢复所有行

            if ((fluidType == "液体" && waterHiddenRows.Contains(i)) ||
                (fluidType == "蒸汽" && steamHiddenRows.Contains(i)) ||
                (fluidType == "气体" && gasHiddenRows.Contains(i)))
            {
                ParameterInputArea.RowDefinitions[i].Height = 0; // 彻底隐藏
            }
        }
    }

    //TextChangedFunction
    private void TextChangedFunction(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(γγ.Text))
        {
            Fy.Text = string.Empty;
            return;
        }

        if (double.TryParse(γγ.Text, out double γ))
        {
            double Fγ = γ / 1.4;
            Fy.Text = Fγ.ToString("F3");
        }
        else
        {
            Fy.Text = string.Empty;
        }
    }


    double N1 = 8.65e-2;
    double N2 = 2.14e-3;//*10的三次方
    double N4 = 7.6e-2;
    double N8 = 0.948;
    double N18 = 1;
    double N9 = 2.12 * 10;//

    private bool isUpdating = false;

    private void OnCheckBoxCheckedChanged1(object sender, CheckedChangedEventArgs e)
    {
        if (isUpdating) return;

        isUpdating = true;

        if (sender == C1)
        {
            C2.IsChecked = !e.Value ? true : false;
        }
        else if (sender == C2)
        {
            C1.IsChecked = !e.Value ? true : false;
        }

        // 更新 N9
        UpdateN9Value();

        isUpdating = false;
    }

    // 提取N9更新逻辑
    private void UpdateN9Value()
    {
        if (CK?.Text == "Kv")
        {
            N9 = C1.IsChecked ? 24.6 : 26.0;
        }
        else // Cv模式或默认
        {
            N9 = C1.IsChecked ? 21.2 : 22.5;
        }
    }




    private void OnSwitchToggled(object sender, ToggledEventArgs e)
    {
        if (CK != null) // 确保 Label 存在
        {
            CK.Text = e.Value ? "Cv" : "Kv"; // 根据 Switch 状态切换文本
        }
        if (!e.Value)  //CK.Text == "Kv"
        {
            N1 = 0.1;
            N2 = 1.6e-3;
            N4 = 7.07e-2;
            N8 = 1.10;
            N18 = 0.865;
            UpdateN9Value();
            CvButton.Text = "Kv 计算";

            // 检查 CK 是否为空且为有效数字
            double cvValue;
            if (!string.IsNullOrWhiteSpace(Cv.Text) && double.TryParse(Cv.Text, out cvValue))
            {
                // 执行计算逻辑
                double Kv = cvValue * 0.865;
                Cv.Text = Kv.ToString("F3");
            }
            else
            {
                // CK 不合法时的处理逻辑
                Cv.Text = "";
            }
        }
        else
        {
            N1 = 8.65e-2;
            N2 = 2.14e-3;//*10的三次方
            N4 = 7.6e-2;
            N8 = 0.948;
            N18 = 1;
            UpdateN9Value();
            CvButton.Text = "Cv 计算";
            double kvValue;
            if (!string.IsNullOrWhiteSpace(Cv.Text) && double.TryParse(Cv.Text, out kvValue))
            {
                // 执行计算逻辑
                double CvValue = kvValue /0.865;
                Cv.Text = CvValue.ToString("F3");
            }
            else
            {
                // CK 不合法时的处理逻辑
                Cv.Text = "";
            }
        }

    }





    private void OnCalculateClicked(object sender, EventArgs e)
    {
        try
        {
            double Q = selectedFluidType switch
            {
                "液体" => CalculateWater(),
                "蒸汽" => CalculateGas(),
                "气体" => CalculateGas(),
                _ => throw new Exception("请选择流体类型。")
            };

            ResultLabel.Text = calculationInfo ;

        }
        catch (Exception ex)
        {
            ResultLabel.Text = $"错误：{ex.Message}";
        }

    }


    private double CalculateWater()
    {
        calculationInfo = "[不可压缩流体] 计算路径：\n";

        // 通用参数（两个分支都会用到的）
        double p1 = GetParameter("p1");
        double p2 = GetParameter("p2");
        double FL = GetParameter("FL");
        double Pc = GetParameter("Pc");
        double Pv = GetParameter("Pv");
        double ρ = GetParameter("ρ");
        double d = GetParameter("d");

        // 查询水的参考密度（15℃）
        double T_K = 15 + 273.15;
        double P_Pa = p1 * 1000;
        double ρ0 = PropsSI("D", "T", T_K, "P", P_Pa, "Water");

        double Ff = 0.96 - 0.28 * Math.Sqrt(Pv / Pc);

        double Fp = 1;
        double ΔPchoked;

        if (!Isvalve)
        {
            ΔPchoked = FL * FL * (p1 - Ff * Pv);
        }
        else
        {
            Fp = GetParameter("Fp");
            double FLp = GetParameter("FLp");
            ΔPchoked = Math.Pow(FLp / Fp, 2) * (p1 - Ff * Pv);
        }

        double ΔP = p1 - p2;
        double ΔPsizing = ΔP < ΔPchoked ? ΔP : ΔPchoked;

        calculationInfo += ΔP < ΔPchoked
            ? $"→ 判定：正常流动（ΔP = {ΔP:F2} < ΔPchoked = {ΔPchoked:F2}）\n"
            : $"→ 判定：汽蚀临界流动（ΔP = {ΔP:F2} ≥ ΔPchoked = {ΔPchoked:F2}）\n";
        calculationInfo += $"采用 ΔPsizing = {ΔPsizing:F2} kPa\n";

        if (!isCvSelected)
        {
            // ✅ 模式 1：已知 Cv，计算 Q
            double C = GetParameter("Cv");

            double A = C / (N18 * d * d);
            if (A>= 0.047)
            {
                calculationInfo += "⚠️ 出现较大偏差：Cv/(N18·d²) ≥ 0.047\n";
                calculationInfo += $"建议控制在 Cv/({N18}·d²) < 0.047\n";
            }
            else { calculationInfo += $"在标准可接受范围 Cv/({N18}·d²) ={A:F5}< 0.047\n"; }

                double Q = C * N1 * Fp * Math.Sqrt(ΔPsizing / (ρ / ρ0));
            calculationInfo += $"实际体积流量 Q = {Q:F3} m³/h\n";

            if (Isvalve)
                AddReynoldsInfo(Q, C, FL, d);

            return Q;
        }
        else
        {
            // ✅ 模式 2：已知 Q，反推 Cv
            double Q = GetParameter("Q");

            double C = Q / (N1 * Fp * Math.Sqrt(ΔPsizing / (ρ / ρ0)));
     
                calculationInfo += $"计算得到{CK.Text.ToString()}  = {C:F3}\n";

            double A = C / (N18 * d * d);
            if (A >= 0.047)
            {
                calculationInfo += "⚠️ 出现较大偏差：Cv/(N18·d²) ≥ 0.047\n";
                calculationInfo += $"建议控制在 Cv/({N18}·d²) < 0.047\n";
            }
            else { calculationInfo += $"在标准可接受范围 Cv/({N18}·d²) ={A:F5}< 0.047\n"; }
            if (Isvalve)
                AddReynoldsInfo(Q, C, FL, d);

            return C;
        }
    }


    private double CalculateGas()
    {
        calculationInfo = "[可压缩流体] 计算路径：\n";
        double p1 = GetParameter("p1");
        double p2 = GetParameter("p2");
        double Fγ = GetParameter("Fγ");
        double xT = GetParameter("xT");
        double γ = GetParameter("γ");
        double d = GetParameter("d");
        //double C = GetParameter("Cv");
        double T1 = GetParameter("T1") + 273.15;  // ℃ → K
        double Z1 = GetParameter("Z");
        double M = GetParameter("M");
        //double ρ = GetParameter("ρ");

        if (xT > 0.84)
        {
            calculationInfo += "⚠️ xT > 0.84 可能产生偏差\n";
        }
        if (γ <= 1.08 || γ >= 1.65)
        {
            calculationInfo += $"⚠️ γ={γ:F2} 超出推荐范围 (1.08, 1.65)\n";
        }



        // ======== 3. 阻塞流判定 ========
        calculationInfo += "\n1. 阻塞流判定:\n";
        double x = (p1 - p2) / p1;
        double Xchoked = Fγ * xT;  // 修正Fγ作用

        calculationInfo += $"  实际压差比 x = {x:F4}\n";
        calculationInfo += $"  临界压差比 Xchoked = {Xchoked:F4} (Fγ*xT)\n";

        double Xsizing, Y;
        if (x >= Xchoked)
        {
            Xsizing = Xchoked;
            calculationInfo += "  ⚠️ 阻塞流状态 (x ≥ Xchoked)\n";
        }
        else
        {
            Xsizing = x;
            calculationInfo += "  非阻塞流状态 (x < Xchoked)\n";
        }

        // ======== 4. 膨胀系数计算 ========
        Y = 1 - Xsizing / (3 * Fγ * xT);  // 标准公式
        calculationInfo += $"  膨胀系数 Y = {Y:F4}\n";

        double Fp = 1.0;// 附件修正因子（通常为1）
        if (Isvalve)
        { Fp= GetParameter("Fp"); }

        double C, Qs, W;

        if (!isCvSelected)
        {
            // ✅ 模式 1：已知 Cv，计算流量
            C = GetParameter("Cv");

            double A = C / (N18 * d * d);
            if (A >= 0.047)
            {
                calculationInfo += $"⚠️ 出现较大偏差：{CK.Text.ToString()}/(N18·d²) ≥ 0.047\n";
                calculationInfo += $"建议控制在 {CK.Text.ToString()}/({N18}·d²) < 0.047\n";
            }
            else { calculationInfo += $"在标准可接受范围 {CK.Text.ToString()}/({N18}·d²) ={A:F5}< 0.047\n"; }

            Qs = C * N9 * Fp * p1 * Y * Math.Sqrt(Xsizing / (M * T1 * Z1));
            W = C * N8 * Fp * p1 * Y * Math.Sqrt((Xsizing * M) / (T1 * Z1));

            calculationInfo += "\n2. 流量计算:\n";
            calculationInfo += $"标准体积流量 Qs = {Qs:F3} Nm³/h\n";
            calculationInfo += $"质量流量 W = {W:F3} Kg/h\n";
        }
        else
        {
            // ✅ 模式 2：已知流量，反推 Cv
            Qs = GetParameter("Q");

            C = Qs / (N9 * Fp * p1 * Y * Math.Sqrt(Xsizing / (M * T1 * Z1)));

            W = C * N8 * Fp * p1 * Y * Math.Sqrt((Xsizing * M) / (T1 * Z1)); // 可顺带计算质量流量

            calculationInfo += $"\n2.  {CK.Text.ToString()} 计算:\n";
            calculationInfo += $"  {CK.Text.ToString()} = {C:F3}\n";
            calculationInfo += $"质量流量 W= {W:F3}\n";

            double A = C / (N18 * d * d);
            if (A >= 0.047)
            {
                calculationInfo += $"⚠️ 出现较大偏差：{CK.Text.ToString()}/(N18·d²) ≥ 0.047\n";
                calculationInfo += $"建议控制在 {CK.Text.ToString()}/({N18}·d²) < 0.047\n";
            }
            else { calculationInfo += $"在标准可接受范围 {CK.Text.ToString()}/({N18}·d²) ={A:F5}< 0.047\n"; }
        }

        // ======== 5. 雷诺数验证 ========
        if (Isvalve)
        {
            double Zs = GetParameter("Zs");
            double Ps = 101.325;//标准大气压KPa
            double Ts = 0 + 273.15;//0摄氏度参比温度K
            if (C2.IsChecked)
            {
              Ts=15+ 273.15;//15摄氏度参比温度K
            }
            double Q = Qs * (Ps / (Zs * Ts)) *( Z1 * T1 / p1);//实际体积流量
            calculationInfo += $"实际体积流量 Q = {Q:F3} m³/h\n";

            double FL = GetParameter("FL");
            AddReynoldsInfo(Q, C, FL, d);

        }
        return Qs;
    }

    private void AddReynoldsInfo(double Q, double C, double FL, double d)
    {
        calculationInfo += "\n雷诺数验证:\n";
        //double Zs = GetParameter("Zs");
        //double Ps = 101.325;
        //double Ts = C2.IsChecked ? (15 + 273.15) : (0 + 273.15);
        double v = GetParameter("U"); // 动力粘度（单位：cSt）
        double Fd = GetParameter("Fd");

        double term = (FL * FL * C * C) / (N2 * Math.Pow(d, 4)) + 1;
        double Rev = (N4 * Fd * Q) / (v * Math.Sqrt(C * FL)) * Math.Pow(term, 0.25);
        calculationInfo += $"  Rev = {Rev:F0} ";

        if (Rev < 10000)
            calculationInfo += "⚠️ 雷诺数 < 10000，结果不可靠!\n";
        else
            calculationInfo += "≥10000 (有效)\n";
    }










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
    //...  按钮展开
    private async void OnValveOptionClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button == null || !button.IsEnabled) return; // 防止重复点击

        button.IsEnabled = false; // 禁用按钮，防止多次点击
        await Navigation.PushModalAsync(new ValveSelectorPage(valveOptions, (fl, xt, display) =>
        {
            FL.Text = fl.ToString("0.00");
            xT.Text = xt.ToString("0.00");
            //ValveOptionButton.Text = display;
        }));
    }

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
    private async void OnConditionClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button == null || !button.IsEnabled) return; // 防止重复点击

        button.IsEnabled = false; // 禁用按钮，防止多次点击
        await Navigation.PushModalAsync(new ConditionPage(steamOrGasCondition, (γ, Fγ, note, pc, display) =>
        {
            Fy.Text = Fγ.ToString("0.000");
            γγ.Text = γ.ToString("0.000");
            //ValveOptionButton.Text = display;  note 
        }));
    }


}



