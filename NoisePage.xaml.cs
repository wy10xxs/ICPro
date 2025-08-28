using NPOI.SS.Formula.Functions;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System.Text;
using MathNet.Numerics.Distributions;


namespace MauiApp2.page;

public partial class NoisePage : ContentPage

{
    private string selectedFluidType = string.Empty;
    private string calculationInfo = string.Empty;
    // private Dictionary<string, Entry> parameterEntries = new();
    private Dictionary<string, Button> fluidButtons = new();
    // 控件映射字典：参数名 => Entry 控件
    private readonly Dictionary<string, Entry> _parameterMap = new();

    public NoisePage()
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


    private void OnFluidTypeSelected(object sender, EventArgs e)
    {
        if (sender is Button button)
        {
            SelectFluid(button.Text);
        }
    }
    //在 OnAppearing 或构造函数中注册控件（确保 x:Name 控件已实例化）
    protected override void OnAppearing()
    {
        base.OnAppearing();

        // 安全注册 Entry 控件
  
        RegisterParameter("p1", P1Entry);
        RegisterParameter("p2", P2Entry);
        RegisterParameter("Cv", CvEntry);
        RegisterParameter("T1", TempEntry);
        RegisterParameter("ρ", DensityEntry);
        RegisterParameter("S", SoundSpeedEntry);
        RegisterParameter("Di", DiameterEntry);
        RegisterParameter("do", doEntry);
        RegisterParameter("d", dEntry);
        RegisterParameter("FL", FLEntry);
        RegisterParameter("xT", xTEntry);
        RegisterParameter("Fd", FdEntry);
        RegisterParameter("rw", rwEntry);
        RegisterParameter("Pv", PvEntry);
        RegisterParameter("Fγ", γEntry);
        RegisterParameter("γ", γEntry);
        RegisterParameter("tp", tpEntry);
        RegisterParameter("Mm", Mm);
        RegisterParameter("dH", dH);
        RegisterParameter("No", No);
        RegisterParameter("M", MEntry);
        RegisterParameter("Ps", PsEntry);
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

    private void SelectFluid(string fluidType)
    {
        selectedFluidType = fluidType;
        HighlightSelectedButton(fluidType);
        ResultLabel.Text = string.Empty;
        UpdateGrid(fluidType);
        UpdateGrid1();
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

    //更新隐藏显示输入选项参数
    

    private void UpdateGrid(string fluidType)
    {
        int[] waterHiddenRows = { 4,12,15,16,18,19};
        int[] steamHiddenRows = { 6, 9, 10, 16,17,20 };
        int[] gasHiddenRows = { 6, 9, 10,  16, 17,20};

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
    private void UpdateGrid1()
    {
        int[] HiddenRows = { 21, 22 };

        foreach (var child in ParameterInputArea.Children)
        {
            if (child is VisualElement element)
            {
                int rowIndex = Grid.GetRow(element);
                if (HiddenRows.Contains(rowIndex))
                {
                    element.IsVisible = Isvalve;
                }
            }
        }
    }

    private bool Isvalve=false;
    private void OnCheckBoxCheckedChanged(object sender, CheckedChangedEventArgs e)
    {
        Isvalve = e.Value;
        UpdateGrid1();
    }

    private void OnCalculateClicked(object sender, EventArgs e)
    {
        try
        {
            // 添加调试信息
            ResultLabel.Text = "开始计算...";
            // 获取基本参数
            double Cv = GetParameter("Cv");
            double p1 = GetParameter("p1");
            double p2 = GetParameter("p2");
            double T = GetParameter("T1");
            double ρ = GetParameter("ρ");
            double S= GetParameter("S");//speed
            double Di = GetParameter("Di");//管内径
            double Do = GetParameter("do");//阀座直径
            double d = GetParameter("d");//阀门入口直径
            double FL = GetParameter("FL");
            double xT = GetParameter("xT");
            double Fd = GetParameter("Fd");
            double rw = GetParameter("rw");
            double γ = GetParameter("γ");
            double Fγ = GetParameter("Fγ");
            double Mm = GetParameter("Mm");//// 质量流量 (kg/s) - 需要从用户输入获取
            double tp = GetParameter("tp");//// 管壁厚度 (m) - 需要从用户输入获取
            double Pv = GetParameter("Pv");//// 汽化压力 (Pa) - 需要从用户输入获取
            double M= GetParameter("M");
            double Ps = GetParameter("Ps");
            // 单位转换
            p1 = p1 * 1000;
            p2 = p2 * 1000;
            Pv = Pv * 1000;
            Di = Di / 1000.0;    // mm to m
            Do= Do / 1000.0;
            d = d / 1000.0; // mm to m
            tp = tp / 1000;
            Mm = Mm / 3600;
            

            //double Ps = 101325; // 大气压力 (Pa)

            string result = "";
            double LpAe_1m = 0;
            // 添加参数日志
            Console.WriteLine($"流体类型: {selectedFluidType}");
            Console.WriteLine($"p1={p1} Pa, p2={p2} Pa, Pv={Pv} Pa");
            Console.WriteLine($"Di={Di} m, d_valve={d} m");

            if (selectedFluidType == "液体")
            {
                Console.WriteLine("执行液体噪声计算");
                // 液体噪声计算 (IEC 60534-8-4)
                //double Pv = 2339; // 水的汽化压力 (Pa) - 需要从用户输入获取

                var liquidResult = CLiquid_noise(
                    p1, p2, Mm, FL, ρ, rw, Di, Cv, Fd, tp, Pv,S,Do,d);

                // 使用StringBuilder构建格式化的结果
                var sb = new StringBuilder();
                sb.AppendLine("=== 液体噪声计算结果 ===");
                sb.AppendLine($"声压级 (1m处): {liquidResult.LpAe1m:F4} dB(A)");
                sb.AppendLine($"状态: {liquidResult.stateT} ({liquidResult.LT_MT})");
                sb.AppendLine();

                sb.AppendLine("=== 关键参数 ===");
                sb.AppendLine($"压差比 xF: {liquidResult.Xf:F4}");
                sb.AppendLine($"阻塞压差 ΔPc: {liquidResult.ΔPc / 1000:F4} kPa");
                sb.AppendLine($"特征压力比率 xFz: {liquidResult.XFz:F4}");
                sb.AppendLine($"校正特征压力比率 xFzp1: {liquidResult.XFzp1:F4}");
                sb.AppendLine($"射流直径 Dj: {liquidResult.Dj:F4} m" );
                sb.AppendLine($"缩流断面速度 Uvc: {liquidResult.Uvc:F4} m/s");
                sb.AppendLine($"机械功率 Wm: {liquidResult.Wm:F4} W");
                sb.AppendLine();

                sb.AppendLine("=== 声学参数 ===");
                sb.AppendLine($"湍流声效系数 ηt: {liquidResult.ηt:F6}");
                sb.AppendLine($"空化声效系数 ηc: {liquidResult.ηc:F6}");
                sb.AppendLine($"声功率 Wa: {liquidResult.Wa:F4} W");
                sb.AppendLine($"内部声压级 Lpi: {liquidResult.Lpi:F4} dB");
                sb.AppendLine();

                sb.AppendLine("=== 频率参数 ===");
                sb.AppendLine($"湍流峰值频率 fp_turb: {liquidResult.FpTurb:F4} Hz");
                sb.AppendLine($"空化峰值频率 fp_cav: {liquidResult.FpCav:F4} Hz");
                sb.AppendLine($"参考频率 fr: {liquidResult.Fr:F4} Hz");
                sb.AppendLine();

                sb.AppendLine("=== 传输损失 ===");
                sb.AppendLine($"参考频率传输损失 TLfr: {liquidResult.TLfr:F4} dB");
                sb.AppendLine($"湍流频率传输损失修正 ΔTLfp_turb: {liquidResult.ΔTLfpTurb:F4} dB");
                sb.AppendLine($"湍流传输损失 TL_turb: {liquidResult.TLturb:F4} dB");
                sb.AppendLine($"空化传输损失 TL_cav: {liquidResult.TLcav:F4} dB");

                result = sb.ToString();

                LpAe_1m = liquidResult.LpAe1m;
                Console.Write("液体");
            }
            else
            {
                // 气体/蒸汽噪声计算
                var gasResult = CL_noise(
                    p1, p2, Mm, T + 273.15, γ, FL, ρ, rw,
                    Di, M, Cv, Fd, tp, Ps);

                // 使用StringBuilder构建格式化的结果
                var sb = new StringBuilder();
                sb.AppendLine("=== 气体/蒸汽噪声计算结果 ===");
                sb.AppendLine($"运行状态: {gasResult.State}");
                sb.AppendLine($"声压级 (1m处): {gasResult.LpAe1m:F3} dB(A)");
                sb.AppendLine();

                sb.AppendLine("=== 关键参数 ===");
                sb.AppendLine($"临界压力 Pvc: {gasResult.Pvc / 1000:F3} kPa");
                sb.AppendLine($"缩流断面压力 Pvcc:{gasResult.Pvcc / 1000:F3} kPa");
                sb.AppendLine($"下游临界压力 P2c: {gasResult.P2c / 1000:F3} kPa");
                sb.AppendLine($"恢复修正系数 α: {gasResult.alpha:F3}");
                sb.AppendLine($"缩流断面速度 Uvc: {gasResult.Uvc:F3} m/s");
                sb.AppendLine($"射流马赫数 Mj: {gasResult.Mj:F3}");
                sb.AppendLine($"射流直径 Dj: {gasResult.Dj:F3}");
                sb.AppendLine();

                sb.AppendLine("=== 声学参数 ===");
                sb.AppendLine($"声功率 Wa: {gasResult.Wa:F1} W");
                sb.AppendLine($"流体流动功率 Wms: {gasResult.Wms:E1} W");
                sb.AppendLine($"声效系数 η: {gasResult.Eta:E1}");
                sb.AppendLine($"内部声压级 Lpi: {gasResult.Lpi:F3} dB");
                sb.AppendLine($"内部声压级 LpAe: {gasResult.LpAe:F3} dB");
                sb.AppendLine($"传输损失 TL: {gasResult.TL:F3} dB");
                sb.AppendLine($"管道速度修正 Lg: {gasResult.Lg:F3} dB");
                sb.AppendLine();

                sb.AppendLine("=== 频率参数 ===");
                sb.AppendLine($"峰值频率 fp: {gasResult.Fp:F3} Hz");
                sb.AppendLine($"参考频率 fr: {5000 / (Di * Math.PI):F0} Hz");
                sb.AppendLine($"下游声速 C2: {gasResult.C2:F3} m/s");

                result = sb.ToString();
                LpAe_1m = gasResult.LpAe1m;
            }

            // 添加安全评估
            string safetyAssessment = LpAe_1m switch
            {
                < 85 => "安全 (低于85 dB)",
                >= 85 and < 90 => "注意 (可能需听力保护)",
                >= 90 and < 100 => "警告 (需听力保护)",
                >= 100 => "危险 (需工程控制措施)"
            };

            ResultLabel.Text = $"{result}\n\n安全评估: {safetyAssessment}";
            // 启用滚动查看完整结果
            EnableResultScrolling();
        }
        catch (Exception ex)
        {
            ResultLabel.Text = $"计算错误: {ex.Message}";
        }
    }

    // 气体/蒸汽噪声计算方法 (IEC 60534-8-3)
    // 气体噪声计算结果类
    public class GasNoiseResult
    {
        public string State { get; set; } = "未定义状态";
        public double Lpi { get; set; }          // 内部声压级 (dB)
        public double LpAe { get; set; }         // 管道外径处A加权声压级 (dB(A))
        public double LpAe1m { get; set; }       // 管壁1m处A加权声压级 (dB(A))
        public double TL { get; set; }           // 传输损失 (dB)
        public double Wa { get; set; }           // 声功率 (W)
        public double Dj { get; set; }           // 缩流断面射流直径 (m)
        public double Pvc { get; set; }          // 临界压力 (Pa)
        public double Pvcc { get; set; }         // 缩流断面压力 (Pa)
        public double P2c { get; set; }          // 下游临界压力 (Pa)
        public double Uvc { get; set; }          // 缩流断面速度 (m/s)
        public double Mj { get; set; }           // 射流马赫数
        public double T_vcc { get; set; }        // 缩流断面温度 (K)
        public double C_vcc { get; set; }        // 缩流断面声速 (m/s)
        public double Wms { get; set; }          // 流体流动功率 (W)
        public double Fp { get; set; }           // 峰值频率 (Hz)
        public double Rho2 { get; set; }         // 下游密度 (kg/m³)
        public double C2 { get; set; }           // 下游声速 (m/s)
        public double Eta { get; set; }          // 声效系数
        public double Lg { get; set; }           // 下游管道速度修正 (dB)
        public double alpha { get; set; }            // // 恢复修正系数
    }

    // 气体噪声计算 (IEC 60534-8-3)
    private GasNoiseResult CL_noise(
        double P_1, double P_2, double Mm, double T1, double gamma, double FL,
        double rho1, double Rw, double Di, double M, double C, double Fd,
        double tp, double Ps)
    {
        var result = new GasNoiseResult();
        const double R = 8314; // 气体常数 (J/(kmol·K))
        const double N14 = 4.6e-3; // 常数

        // ========== 1. 基础参数计算 ==========
        double gamma0 = gamma / (gamma - 1);   // 比热比修正值
        double gamma1 = (gamma - 1) / gamma;   // 比热比修正值

        // 临界压力参数
        result.Pvc = P_1 - (P_1 - P_2) / (FL * FL);
        result.Pvcc = P_1 * Math.Pow(2 / (gamma + 1), gamma0); // 缩流断面压力
        result.P2c = P_1 - FL * FL * (P_1 - result.Pvcc);      // 下游临界压力
        result.alpha = result.Pvcc / result.P2c;                // 恢复修正系数
        double P_2b = (P_1 / result.alpha) * Math.Pow(1 / gamma, gamma0); // 下游断点压力
        double P_2ce = P_1 / (22 * result.alpha);                     // IV状态起始压力

        // 缩流断面参数
        result.T_vcc = 2 * T1 / (gamma + 1);           // 缩流断面温度
        result.C_vcc = Math.Sqrt(gamma * R * result.T_vcc / M); // 缩流断面声速
        result.Wms = (Mm * result.C_vcc * result.C_vcc) / 2;    // 流体流动功率
        result.Dj = N14 * Fd * Math.Sqrt(C * FL);       // 缩流断面射流直径

        // ========== 2. 状态判断与计算 ==========
        if (P_2 >= result.P2c)
        {
            // 状态 I: 未实现亚音速
            result.State = "I (亚音速流动)";

            // 缩流断面参数计算
            result.Uvc = Math.Sqrt((2 * gamma0 * P_1 / rho1) *
                          (1 - Math.Pow(result.Pvc / P_1, gamma1)));
            double Wm = Mm * result.Uvc * result.Uvc / 2;
            double Tvc = T1 * Math.Pow(result.Pvc / P_1, gamma1);
            double Cvc = Math.Sqrt(gamma * R * Tvc / M);
            double Mvc = result.Uvc / Cvc;

            // 声效系数和声功率
            result.Eta = 0.0001 * Math.Pow(Mvc, 3.6);
            result.Wa = result.Eta * Rw * Wm * FL * FL;

            // 下游参数
            result.Rho2 = rho1 * P_2 / P_1;
            result.C2 = Math.Sqrt(gamma * R * T1 / M);
            result.Fp = 0.2 * result.Uvc / result.Dj; // 湍流峰值频率
        }
        else if (result.P2c > P_2 && P_2 >= result.Pvcc)
        {
            // 状态 II: 实现亚音速
            result.State = "II (激波作用，紊流阻塞流产生)";

            // 射流马赫数计算
            result.Mj = Math.Sqrt(2 * (Math.Pow(P_1 / (result.alpha * P_2), gamma1) - 1) / (gamma - 1));

            // 声效系数和声功率
            result.Eta = 0.0001 * Math.Pow(result.Mj, 6.6 * FL * FL);
            result.Wa = result.Eta * Rw * result.Wms * ((P_1 - P_2) / (P_1 - result.Pvc));

            // 下游参数
            result.Rho2 = rho1 * P_2 / P_1;
            result.C2 = Math.Sqrt(gamma * R * T1 / M);
            result.Fp = 0.2 * result.Mj * result.C_vcc / result.Dj; // 峰值频率
        }
        else if (result.Pvcc > P_2 && P_2 >= P_2b)
        {
            // 状态 III
            result.State = "III(超音速流动,剪切紊流作用为主)";

            // 射流马赫数计算
            double Mj_1 = Math.Pow(P_1 / (result.alpha * P_2), gamma1) - 1;
            result.Mj = Math.Sqrt(2 * Mj_1 / (gamma - 1));

            // 声效系数和声功率
            double eta0 = 6.6 * FL * FL;
            result.Eta = 0.0001 * Math.Pow(result.Mj, eta0);
            result.Wa = result.Eta * Rw * result.Wms;

            // 下游参数
            result.Rho2 = rho1 * P_2 / P_1;
            result.C2 = Math.Sqrt(gamma * R * T1 / M);
            result.Fp = 0.2 * result.Mj * result.C_vcc / result.Dj; // 峰值频率
        }
        else if (P_2b > P_2 && P_2 >= P_2ce)
        {
            // 状态 IV
            result.State = "IV(马赫面形成,激波紊流作用为主)";

            // 射流马赫数计算
            double Mj_1 = Math.Pow(P_1 / (result.alpha * P_2), gamma1) - 1;
            result.Mj = Math.Sqrt(2 * Mj_1 / (gamma - 1));

            // 声效系数和声功率
            double eta0 = 6.6 * FL * FL;
            result.Eta = (0.0001 * result.Mj * result.Mj / 2) * Math.Pow(Math.Sqrt(2), eta0);
            result.Wa = result.Eta * Rw * result.Wms;

            // 下游参数
            result.Rho2 = rho1 * P_2 / P_1;
            result.C2 = Math.Sqrt(gamma * R * T1 / M);
            result.Fp = 0.35 * result.C_vcc / (1.25 * result.Dj * Math.Sqrt(result.Mj * result.Mj - 1)); // 峰值频率
        }
        else if (P_2ce > P_2)
        {
            // 状态 V
            result.State = "V(噪声达到极限)";

            // 射流马赫数计算
            double Mj_1 = Math.Pow(22, gamma1) - 1;
            result.Mj = Math.Sqrt(2 * Mj_1 / (gamma - 1));

            // 声效系数和声功率
            double eta0 = 6.6 * FL * FL;
            result.Eta = (0.0001 * result.Mj * result.Mj / 2) * Math.Pow(Math.Sqrt(2), eta0);
            result.Wa = result.Eta * Rw * result.Wms;

            // 下游参数
            result.Rho2 = rho1 * P_2 / P_1;
            result.C2 = Math.Sqrt(gamma * R * T1 / M);
            result.Fp = 0.35 * result.C_vcc / (1.25 * result.Dj * Math.Sqrt(result.Mj * result.Mj - 1)); // 峰值频率
        }

        // ========== 3. 通用计算部分 ==========
        // 内部声压级 (所有状态通用)
        result.Lpi = 10 * Math.Log10(3.2e9 * result.Wa * result.Rho2 * result.C2 / (Di * Di));

        // 频率相关参数
        double fr = 5000 / (Di * Math.PI);
        double fo = (fr / 4) * (result.C2 / 343);
        double fg = Math.Sqrt(3) * 343 * 343 / (5000 * tp * Math.PI);

        // Gx和Gy系数计算
        double Gx, Gy;
        if (result.Fp < fo)
        {
            Gx = Math.Pow(fo / fr, 2.0 / 3) * Math.Pow(result.Fp / fo, 4);
            Gy = (fo < fg) ? fo / fg : 1;
        }
        else
        {
            Gx = (result.Fp < fr) ? Math.Pow(result.Fp / fr, 2.0 / 3) : 1;
            Gy = (result.Fp < fg) ? result.Fp / fg : 1;
        }

        // 传输损失计算
        double denominator = (result.Rho2 * result.C2 / (451 * Gy)) + 1;
        result.TL = 10 * Math.Log10(7.67e-7 * Math.Pow(result.C2 / (tp * result.Fp), 2) *
                    Gx * Ps / (101325 * denominator));

        // 下游管道速度修正
        double M2 = 4 * Mm / (Math.PI * Di * Di * result.Rho2 * result.C2);
        result.Lg = 16 * Math.Log10(1 / (1 - M2));

        // 管道外径处A加权声压级
        result.LpAe = 5 + result.Lpi + result.TL + result.Lg;

        // 1m处A加权声压级
        double pipeOuterDia = Di + 2 * tp;
        result.LpAe1m = result.LpAe - 10 * Math.Log10((pipeOuterDia + 2) / pipeOuterDia);

        return result;
    }

    // 液体噪声结果类
    public class LiquidNoiseResult
    {
        public double Xf { get; set; }
        public double ΔPc { get; set; }
        public double XFz { get; set; }
        public double XFzp1 { get; set; }
        public double Dj { get; set; }
        public double Uvc { get; set; }
        public double Wm { get; set; }
        public double Wa { get; set; }
        public double ηt { get; set; }
        public double ηc { get; set; }
        public double Lpi { get; set; }
        public double LpAe1m { get; set; }
        public double Wa_t { get; set; }
        public double Wa_c { get; set; }
        public string stateT { get; set; } = "未定义";
        public string LT_MT { get; set; } = "未定义";
        public double Nstr { get; set; }
        public double FpTurb { get; set; }
        public double FpCav { get; set; }
        public double Fr { get; set; }
        public double TLfr { get; set; }
        public double ΔTLfpTurb { get; set; }
        public double TLturb { get; set; }
        public double TLcav { get; set; }

    }
    // 液体噪声计算方法 (IEC 60534-8-4)
    private LiquidNoiseResult CLiquid_noise(
        double P_1, double P_2, double Mm, double FL, double ρ1, double Rw,
        double Di, double C, double Fd, double tp, double Pv, double S,double Do, double d )
    {
       //   // 初始化结果对象
       // var result = new LiquidNoiseResult();
        // 计算基本参数
        double xF = (P_1 - P_2) / (P_1 - Pv);///将这些double 改成  新建的类。。。。。。。。。。。。。。。。。。。
        double ΔPc = Math.Min(P_1 - P_2, FL * FL * (P_1 - Pv));
        double XFz = 0.9 / Math.Sqrt(1 + 3 * Fd * Math.Sqrt(C / (1.17 * FL)));///////需要核验
        Console.Write($"XFz{XFz}");
        if (Isvalve )
        {
            double dH = GetParameter("dH")/1000;//多孔修整孔径,  unit  (m)

            double No = GetParameter("No");//阀内件或节流级中独立且相同的流道数量
            XFz = 1 / Math.Sqrt(4.5 + 1650 * No * dH * dH / FL);//用于多孔装饰的阀
        }

        double XFzp1 = XFz * Math.Pow((6 * 100000 / P_1), 0.125);
        double Dj = Fd * 0.0046 * Math.Sqrt(C * FL);
        double Uvc = Math.Sqrt(2 * ΔPc / ρ1) / FL;
        double Wm = Mm * Uvc * Uvc * FL * FL / 2;

        double Wa = 0.0;
        //double Wa_t = 0;
        //double Wa_c = 0;
        double ηc = 0.0;
        double ηt = Math.Pow(10, -4) * Uvc / S;

        
       // double Δp = 0;
        string LT_MT = "";
        string stateT = "";
        //double Δp1 = 0;


        // 状态判断和计算
        if (P_1 - P_2 < XFzp1 * (P_1 - Pv))
        {
            stateT = "湍流";
            LT_MT = "<";
           // ηt = Math.Pow(10, -4) * Uvc / S; // S=1400为默认声速
            Wa = ηt * Wm * Rw;
           // Wa_t = Wa;
        }
        else if (P_1 - P_2 >= XFzp1 * (P_1 - Pv) && xF < 1.0)
        {
           stateT = "空化";

            Console.Write($"result.stateT{stateT}");
            LT_MT = "≥";
            //ηt = Math.Pow(10, -4) * Uvc / S;
            ηc = 0.32 * ηt * Math.Sqrt((P_1 - P_2) / (ΔPc * XFzp1)) *
              Math.Pow(Math.E, 5 * XFzp1) *
              Math.Pow((1 - XFzp1) / (1 - xF), 0.5) *
              Math.Pow((xF / XFzp1), 5) *
              Math.Pow((xF - XFzp1), 1.5);
            Wa = (ηt + ηc) * Wm * Rw;
            //Wa_c = result.Wa;
        }

        // 声压级计算
        double Lpi = 10 * Math.Log10(3.2e9 * Wa * ρ1 * S / (Di * Di));


        double ρp = 7800;//Density of pipe material (= 7 800 for steel) 
        double ρo = 1239;//空气密度
        double Cp = 5000;//Speed of sound in pipe (for steel pipe 5 000)
        double Co = 343; //Speed of sound in air = 343m / s
        double LpAe1m = 0;


        double Nstr = (0.02 * FL * FL * C) / (1.17 * Math.Pow(XFzp1, 1.5) * d * Do ) * Math.Pow(1 / (P_1 - Pv), 0.57);//chuyi 1000000由mm转m
        double fp_turb = Nstr * Uvc / Dj;
        double fp_cav = 6 * fp_turb * Math.Pow((1 - xF) / (1 - XFzp1), 2) * Math.Pow(XFzp1 / xF, 2.5);
        double fr = Cp / (Math.PI * Di);
        double TLfr = -10 - 10 * Math.Log10((1000 * Cp * ρp * tp) / (Co * ρo * Di));
        double ΔTLfp_turb = -20 * Math.Log10(fr / fp_turb + Math.Pow(fp_turb / fr, 15));
        double TL_turb = TLfr + ΔTLfp_turb;
        double TLcav = TL_turb + 10 * Math.Log10(250 * ηc * Math.Pow(fp_cav, 1.5) / ((ηc + ηt) * Math.Pow(fp_turb, 2)));

        if (xF < XFz)
        {
            LpAe1m = Lpi + TL_turb - 10 * Math.Log10((Di + 2 * tp + 2) / (Di + 2 * tp));
        }
        else if (XFzp1 < xF && xF <= 1)
        {
            LpAe1m = Lpi + TLcav - 10 * Math.Log10((Di + 2 * tp + 2) / (Di + 2 * tp));
        }
        // ... 其他计算 (保持原逻辑)

        return new LiquidNoiseResult
        {
            Xf = xF,
            ΔPc = ΔPc,
            XFz = XFz,
            XFzp1 = XFzp1,
            Dj = Dj,
            Uvc = Uvc,
            Wm = Wm,
            Wa = Wa,
            ηt = ηt,
            ηc = ηc,
            Nstr = Nstr,
            FpTurb = fp_turb,
            FpCav = fp_cav,
            Fr = fr,
            TLfr = TLfr,
            ΔTLfpTurb = ΔTLfp_turb,
            TLturb = TL_turb,
            TLcav = TLcav,
            LpAe1m = LpAe1m,
            Lpi = Lpi,

            stateT = string.IsNullOrEmpty(stateT) ? "未定义" : stateT,
            LT_MT = string.IsNullOrEmpty(LT_MT) ? "未定义" : LT_MT
        };
    }

    
    // 启用结果滚动功能
    private void EnableResultScrolling()
    {
        // 在MAUI中，Label本身不支持滚动，但可以放在ScrollView中
        // 我们已经将Label放在ScrollView中（见XAML）
        // 这里只需要确保文本可以完整显示
        ResultLabel.LineBreakMode = LineBreakMode.WordWrap;
        ResultLabel.VerticalOptions = LayoutOptions.Fill;
        ResultLabel.HorizontalOptions = LayoutOptions.Fill;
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
            FLEntry.Text = fl.ToString("0.00");
            xTEntry.Text = xt.ToString("0.00");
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
            FγEntry.Text = Fγ.ToString("0.000");
            γEntry.Text = γ.ToString("0.000");
            //ValveOptionButton.Text = display;  note 
        }));
    }
}