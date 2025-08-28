using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.Xml;
using System.Text.RegularExpressions;

namespace MauiApp2.page
{
    public partial class SO2SimPage : ContentPage
    {
        // 温度绘图对象

        private TemperatureDrawable _temperatureDrawable;

       
       

        public SO2SimPage()
        {
            InitializeComponent();

            // 初始化温度绘图对象
            _temperatureDrawable = new TemperatureDrawable();
            TempGraph.Drawable = _temperatureDrawable;

           

            // 绑定事件处理程序
            CounterFlowCheckBox.CheckedChanged += OnFlowTypeChanged;
            ParallelFlowCheckBox.CheckedChanged += OnFlowTypeChanged;
            LMTDCheckBox.CheckedChanged += OnCalcMethodChanged;
            NTUCheckBox.CheckedChanged += OnCalcMethodChanged;
        }

      

        // 流动方式切换
        private void OnFlowTypeChanged(object sender, CheckedChangedEventArgs e)
        {
            if (sender == CounterFlowCheckBox && e.Value)
            {
                ParallelFlowCheckBox.IsChecked = false;
                //FlowDiagram.Source = "counterflow.png";
            }
            else if (sender == ParallelFlowCheckBox && e.Value)
            {
                CounterFlowCheckBox.IsChecked = false;
                //FlowDiagram.Source = "parallelflow.png";
            }

        }

        // 计算方法切换
        private void OnCalcMethodChanged(object sender, CheckedChangedEventArgs e)
        {
            if (sender == LMTDCheckBox && e.Value)
                NTUCheckBox.IsChecked = false;
            else if (sender == NTUCheckBox && e.Value)
                LMTDCheckBox.IsChecked = false;
        }


        private  void OnCalculateClicked(object sender, EventArgs e)
        {
            string resultText = "【换热器面积计算结果】\n";
            resultText += "------------------------------------------\n";
            // 先隐藏图形
            TempGraph.IsVisible = false;
            try
            {
                // === 参数读取 ===
                double U = ParseEntry(UEntry.Text, "总传热系数");
                double ThIn = ParseEntry(ThInEntry.Text, "热流体入口温度");
                double ThOut = ParseEntry(ThOutEntry.Text, "热流体出口温度");
                double TcIn = ParseEntry(TcInEntry.Text, "冷流体入口温度");
                double TcOut = ParseEntry(TcOutEntry.Text, "冷流体出口温度");
                double mHot = ParseEntry(HotFlowEntry.Text, "热流体流量");
                double cpHot = ParseEntry(HotCpEntry.Text, "热流体比热容");
                double mCold = ParseEntry(ColdFlowEntry.Text, "冷流体流量");
                double cpCold = ParseEntry(ColdCpEntry.Text, "冷流体比热容");

                bool isCounterFlow = CounterFlowCheckBox.IsChecked;
                bool useLMTD = LMTDCheckBox.IsChecked;

                string method = useLMTD ? "LMTD 法" : "NTU-ε 法";
                string flowType = isCounterFlow ? "逆流" : "顺流";

                resultText += $"• 方法类型: {method}\n";
                resultText += $"• 流动方式: {flowType}\n";

                // === 热负荷计算 ===
                double Q_hot = mHot * cpHot * (ThIn - ThOut);
                double Q_cold = mCold * cpCold * (TcOut - TcIn);
                double Q = (Q_hot + Q_cold) / 2;

                double balanceError = Math.Abs(Q_hot - Q_cold) / Math.Max(Q_hot, Q_cold);
                resultText += $"• 热平衡误差: {balanceError * 100:F1}%\n";
                if (balanceError > 0.1)
                {
                    resultText += "⚠️ 热平衡误差超过10%，请检查温度或流量输入\n";
                }

                double area = 0, NTU = 0, LMTD = 0, effectiveness = 0, Cr = 0, Cmin = 0;  

                if (useLMTD)
                {
                    // === LMTD 法 ===
                    double deltaT1 = isCounterFlow ? ThIn - TcOut : ThIn - TcIn;
                    double deltaT2 = isCounterFlow ? ThOut - TcIn : ThOut - TcOut;

                    if (deltaT1 <= 0 || deltaT2 <= 0)
                    {
                        resultText += $"❌ 无效的温差：ΔT1={deltaT1:F1}℃，ΔT2={deltaT2:F1}℃\n";
                        ResultLabel.Text = resultText;
                        return;
                    }

                    LMTD = Math.Abs(deltaT1 - deltaT2) < 1e-4
                        ? (deltaT1 + deltaT2) / 2
                        : (deltaT1 - deltaT2) / Math.Log(deltaT1 / deltaT2);

                    area = Q / (U * LMTD);

                    resultText += $"• 对数平均温差 LMTD: {LMTD:F2} ℃\n";

                }
                else
                {
                    // === NTU-ε 法 ===
                    double C_hot = mHot * cpHot;
                    double C_cold = mCold * cpCold;
                    Cmin = Math.Min(C_hot, C_cold);
                    double Cmax = Math.Max(C_hot, C_cold);
                    Cr = Cmin / Cmax;

                    double Qmax = Cmin * (ThIn - TcIn);
                    effectiveness = Q / Qmax;

                    resultText += $"• 热效能 ε: {effectiveness:F4} (理论范围: 0 ~ 1)\n";

                    if (effectiveness <= 0 || effectiveness >= 1)
                    {
                        resultText += $"❌ 热效能超出理论范围，检查温差或热负荷输入\n";
                        ResultLabel.Text = resultText;
                        return;
                    }

                    if (isCounterFlow)
                    {
                        // 使用数值法求解逆流 NTU
                        try
                        {
                            NTU = SolveNTU_CounterFlow(effectiveness, Cr);
                        }
                        catch (Exception solveEx)
                        {
                            // 尝试解析解法作为备选
                            try
                            {
                                NTU = SolveNTU_CounterFlowAnalytical(effectiveness, Cr);
                                resultText += "• 使用解析解计算NTU\n";
                            }
                            catch
                            {
                                resultText += $"❌ 逆流NTU求解失败：{solveEx.Message}\n";
                                ResultLabel.Text = resultText;
                                return;
                            }
                        }
                    }
                    else
                    {
                        // 顺流解析解
                        double maxEffectiveness = 1 / (1 + Cr);
                        if (effectiveness >= maxEffectiveness)
                        {
                            resultText += $"❌ 顺流热效能超出理论极限 (最大 {maxEffectiveness:F4})\n";
                            ResultLabel.Text = resultText;
                            return;
                        }

                        double term = 1.0 - effectiveness * (1.0 + Cr);
                        if (term <= 0)
                        {
                            resultText += $"❌ 顺流 NTU 公式中 ln(x) 参数 ≤ 0，输入异常\n";
                            ResultLabel.Text = resultText;
                            return;
                        }

                        NTU = -Math.Log(term) / (1.0 + Cr);
                    }

                    area = NTU * Cmin / U;

                    resultText += $"• NTU 数值: {NTU:F3}\n";
                    

                }

                double areaRecommended = area * 1.15;

                resultText += $"• 计算换热面积 A: {area:F2} m²\n";
                resultText += $"• 推荐面积 (+15% 余量): {areaRecommended:F2} m²\n";
                resultText += $"• 热负荷 (热侧): {Q_hot / 1000:F2} kW\n";
                resultText += $"• 热负荷 (冷侧): {Q_cold / 1000:F2} kW\n";
                resultText += $"• 平均热负荷      : {Q / 1000:F2} kW\n";
           
                // 更新图形
                //TempGraph.Invalidate();
                // === 计算成功才更新并显示曲线 ===
                if (useLMTD)
                {
                    _temperatureDrawable.UpdateData(isCounterFlow, ThIn, ThOut, TcIn, TcOut,0,1);
                }
                else
                {
                    _temperatureDrawable.UpdateData(isCounterFlow, ThIn, ThOut, TcIn, TcOut,  NTU, Cr);
                }

                // 显示图形并触发重绘
                TempGraph.IsVisible = true;
                TempGraph.Invalidate();
            }
            catch (Exception ex)
            {
                resultText += $"❌ 错误：{ex.Message}\n";
            }

            // 显示最终结果
            ResultLabel.Text = resultText;

        }

        
        private double SolveNTU_CounterFlow(double epsilon, double Cr)
        {
            if (epsilon <= 0 || epsilon >= 1)
                throw new ArgumentException("热效能ε必须在0到1之间");
            if (Cr < 0 || Cr > 1)
                throw new ArgumentException("热容比Cr必须在0到1之间");

            // 处理特殊边界情况
            if (Math.Abs(Cr) < 1e-8) // Cr ≈ 0
                return -Math.Log(1 - epsilon);

            if (Math.Abs(Cr - 1.0) < 1e-6) // Cr ≈ 1
                return epsilon / (1 - epsilon);

            // 使用牛顿法（更快收敛）
            double tol = 1e-8;
            int maxIter = 50;
            double NTU = 1.0; // 初始猜测值

            for (int i = 0; i < maxIter; i++)
            {
                double expTerm = Math.Exp(-NTU * (1 - Cr));
                double f = (1 - expTerm) / (1 - Cr * expTerm) - epsilon;

                // 导数计算
                double df = (1 - Cr) * expTerm * (1 - Cr * expTerm - Cr * (1 - expTerm))
                            / Math.Pow(1 - Cr * expTerm, 2);

                // 避免除零
                if (Math.Abs(df) < 1e-12)
                    throw new Exception("导数接近零，无法收敛");

                double delta = f / df;
                NTU -= delta;

                if (Math.Abs(delta) < tol)
                    return NTU;
            }

            throw new Exception("牛顿法未收敛，尝试备选方法");
        }

        // 备选方法：解析解法
        private double SolveNTU_CounterFlowAnalytical(double epsilon, double Cr)
        {
            if (Math.Abs(Cr - 1.0) < 1e-6)
                return epsilon / (1 - epsilon);

            return Math.Log((1 - epsilon * Cr) / (1 - epsilon)) / (1 - Cr);
        }

        private double ParseEntry(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new Exception($"{fieldName}不能为空");

            if (!double.TryParse(value, out double result))
                throw new Exception($"{fieldName}格式无效");

            return result;
        }

        //private void UpdateTemperatureGraph()
        //{
        //    try
        //    {
        //        // 尝试更新温度曲线
        //        _temperatureDrawable.UpdateData(
        //            CounterFlowCheckBox.IsChecked,
        //            double.Parse(ThInEntry.Text),
        //            double.Parse(ThOutEntry.Text),
        //            double.Parse(TcInEntry.Text),
        //            double.Parse(TcOutEntry.Text));

        //        TempGraph.Invalidate();
        //    }
        //    catch
        //    {
        //        // 忽略更新错误
        //    }
        //}

        // 总传热系数信息按钮
        //private void OnUInfoClicked(object sender, EventArgs e)
        //{
        //    DisplayAlert("总传热系数参考",
        //        "常见流体总传热系数范围 (W/m²·K):\n\n" +
        //        "• 水-水: 800-1500\n" +
        //        "• 蒸汽-水: 1000-4000\n" +
        //        "• 气体-气体: 10-50\n" +
        //        "• 油-水: 100-400\n\n" +
        //        "• 列管式: 200~1000 \n" +
        //        "• 板式: 500~2000 \n" +
        //        "• 空气冷却器: 20~100 \n" +
        //        "• 实际值取决于流体性质、流速和换热器类型。",
        //        "确定");
        //}


        private readonly string[] URawDataLines =
{
    "水, 水, 4500.0–6500.0 W/K·m², 板式换热器",
"油, 水, 500.0–700.0 W/K·m², 板式换热器",
"水, 水, 1750.0–2210.0 W/K·m², 螺旋板式换热器",
"废液, 水, 1400.0–2100.0 W/K·m², 螺旋板式换热器",
"有机液, 水, 350.0–580.0 W/K·m², 螺旋板式换热器",
"中焦油, 水, 160.0–200.0 W/K·m², 螺旋板式换热器",
"中焦油, 水, 270.0–310.0 W/K·m², 螺旋板式换热器",
"高粘度油, 水, 230.0–350.0 W/K·m², 螺旋板式换热器",
"油, 油, 90.0–140.0 W/K·m², 螺旋板式换热器",
"气体, 气体, 30.0–47.0 W/K·m², 螺旋板式换热器",
"变压器油, 水, 327.0–550.0 W/K·m², 螺旋板式换热器",
"电解液, 水, 600.0–1900.0 W/K·m², 螺旋板式换热器",
"浓碱液, 水, 350.0–650.0 W/K·m², 螺旋板式换热器",
"浓硫酸, 水, 760.0–1380.0 W/K·m², 螺旋板式换热器",
"辛稀醛, 水, 270.0–300.0 W/K·m², 螺旋板式换热器",
"水蒸汽, 水, 1500.0–1700.0 W/K·m², 螺旋板式换热器",
"有机蒸汽, 水, 930.0–1160.0 W/K·m², 螺旋板式换热器",
"苯蒸气, 水蒸汽, 930.0–1160.0 W/K·m², 螺旋板式换热器",
"轻质有机物, 水, 620.0–620.0 W/K·m², 螺旋板式换热器",
"氨, 水, 1500.0–2260.0 W/K·m², 螺旋板式换热器",
"水, 润滑油, 140.0–350.0 W/K·m², 螺旋板式换热器",
"水, 盐水, 1160.0–1750.0 W/K·m², 螺旋板式换热器",
"20%硫酸, 水, 815.0–1400.0 W/K·m², 螺旋板式换热器",
"铜液, 铜液, 580.0–760.0 W/K·m², 螺旋板式换热器",
"液体, 盐水, 940.0–1800.0 W/K·m², 螺旋板式换热器",
"气体, 盐水, 35.0–70.0 W/K·m², 螺旋板式换热器",
"氨冷凝, 水, 1500.0–2260.0 W/K·m², 螺旋板式换热器",
"水蒸汽冷凝, 水, 1500.0–1950.0 W/K·m², 螺旋板式换热器",
"液体, 水蒸汽, 1500.0–3000.0 W/K·m², 螺旋板式换热器",
"水, 水, 1100.0–1490.0 W/K·m², 管壳式换热器",
"稀释沥青, 水, 57.0–110.0 W/K·m², 管壳式换热器",
"植物油, 水, 110.0–280.0 W/K·m², 管壳式换热器",
"乙醇胺, 水, 800.0–1100.0 W/K·m², 管壳式换热器",
"软化水, 水, 1700.0–2800.0 W/K·m², 管壳式换热器",
"燃料油, 水, 85.0–140.0 W/K·m², 管壳式换热器",
"燃料油, 油, 57.0–85.0 W/K·m², 管壳式换热器",
"汽油, 水, 340.0–910.0 W/K·m², 管壳式换热器",
"重油, 重油, 45.0–280.0 W/K·m², 管壳式换热器",
"重油, 水（冷）, 60.0–280.0 W/K·m², 管壳式换热器",
"富氢重整油, 富氢重整油, 510.0–880.0 W/K·m², 管壳式换热器",
"煤油, 水, 140.0–280.0 W/K·m², 管壳式换热器",
"煤油, 油, 110.0–200.0 W/K·m², 管壳式换热器",
"润滑油, 水, 140.0–280.0 W/K·m², 管壳式换热器",
"润滑油, 油, 60.0–110.0 W/K·m², 管壳式换热器",
"石脑油, 水, 280.0–400.0 W/K·m², 管壳式换热器",
"石脑油, 油, 140.0–900.0 W/K·m², 管壳式换热器",
"有机溶剂（热）, 盐水（冷）, 170.0–510.0 W/K·m², 管壳式换热器",
"有机溶剂, 有机溶剂, 110.0–340.0 W/K·m², 管壳式换热器",
"水, 烧碱溶液, 570.0–1420.0 W/K·m², 管壳式换热器",
"道生油, 重油, 45.0–340.0 W/K·m², 管壳式换热器",
"酒精蒸汽, 水, 570.0–1100.0 W/K·m², 管壳式换热器",
"沥青, 道生油蒸汽, 230.0–340.0 W/K·m², 管壳式换热器",
"道生油蒸汽, 道生油, 460.0–680.0 W/K·m², 管壳式换热器",
"煤气厂焦油, 水蒸汽, 230.0–280.0 W/K·m², 管壳式换热器",
"有机蒸汽, 水, 570.0–1100.0 W/K·m², 管壳式换热器",
"煤油蒸气, 水, 170.0–370.0 W/K·m², 管壳式换热器",
"煤油蒸气, 油, 110.0–170.0 W/K·m², 管壳式换热器",
"石脑油蒸气, 水, 280.0–430.0 W/K·m², 管壳式换热器",
"水蒸汽, 6#燃料油, 85.0–140.0 W/K·m², 管壳式换热器",
"水蒸汽, 2#燃料油, 340.0–510.0 W/K·m², 管壳式换热器",
"水蒸汽, 水, 1400.0–4200.0 W/K·m², 管壳式换热器",
"水蒸汽, 有机溶剂, 570.0–1100.0 W/K·m², 管壳式换热器",
"二氧化硫, 水, 850.0–1100.0 W/K·m², 管壳式换热器",
"水（直立式）, 甲醇蒸气, 640.0–640.0 W/K·m², 管壳式换热器",
"水（直立式）, CC14蒸气, 360.0–360.0 W/K·m², 管壳式换热器",
"水, 芳香族蒸气共佛物, 230.0–460.0 W/K·m², 管壳式换热器",
"空气, 水或盐水, 57.0–280.0 W/K·m², 管壳式换热器",
"空气等（压缩）, 水或盐水, 110.0–230.0 W/K·m², 管壳式换热器",
"空气等（大气压）, 水或盐水, 30.0–110.0 W/K·m², 管壳式换热器",
"气体, 道生油, 20.0–200.0 W/K·m², 管壳式换热器",
"水, 水, 3000.0–4500.0 W/K·m², 板翅式换热器",
"油, 油, 400.0–600.0 W/K·m², 板翅式换热器",
"油, 气体, 170.0–350.0 W/K·m², 板翅式换热器",
"气体, 气体, 70.0–200.0 W/K·m², 板翅式换热器",
"空气, 水, 80.0–200.0 W/K·m², 板翅式换热器",
"硫酸, 水, 870.0–870.0 W/K·m², 石墨管壳式换热器",
"氯气, 水, 35.0–170.0 W/K·m², 石墨管壳式换热器",
"焙烧SO2气体, 水, 350.0–470.0 W/K·m², 石墨管壳式换热器",
"21%盐酸蒸气, 水, 116.0–1700.0 W/K·m², 石墨管壳式换热器",
"有机介质蒸气, 水, 290.0–1160.0 W/K·m², 石墨管壳式换热器",
"水蒸汽, 饱和盐水, 700.0–1500.0 W/K·m², 石墨管壳式换热器",
"水蒸汽, 硫酸铜溶液, 930.0–1500.0 W/K·m², 石墨管壳式换热器",
"不凝性气体4.5～7.5m/s, 水蒸汽, 23.0–29.0 W/K·m², 石墨管壳式换热器",
"不凝性气体9～12m/s, 水蒸汽, 34.0–47.0 W/K·m², 石墨管壳式换热器",
"水蒸汽, 水, 1160.0–2910.0 W/K·m², 石墨管壳式换热器",
"20%盐酸, 水蒸汽, 1740.0–3500.0 W/K·m², 石墨管壳式换热器",
"金属氯化物, 水蒸汽, 930.0–1740.0 W/K·m², 石墨管壳式换热器",
"硫酸铜溶液, 水蒸汽, 810.0–1400.0 W/K·m², 石墨管壳式换热器",
"水, 水蒸汽, 850.0–1700.0 W/K·m², 石墨管壳式换热器"             ,
"水溶液, 水蒸汽, 450.0–1140.0 W/K·m², 夹套容器（不锈钢）"   ,
"有机液, 水蒸汽, 285.0–850.0 W/K·m², 夹套容器（不锈钢）"     ,
"轻油, 水蒸汽, 340.0–910.0 W/K·m², 夹套容器（不锈钢）"         ,
"重油, 盐水, 57.0–285.0 W/K·m², 夹套容器（不锈钢）"              ,
"水, 盐水, 230.0–1650.0 W/K·m², 夹套容器（不锈钢）"             ,
"水溶液, 盐水, 200.0–850.0 W/K·m², 夹套容器（不锈钢）"         ,
"有机液, 盐水, 170.0–680.0 W/K·m², 夹套容器（不锈钢）"         ,
"轻油, 盐水, 200.0–740.0 W/K·m², 夹套容器（不锈钢）"            ,
"重油, 传热油, 57.0–230.0 W/K·m², 夹套容器（不锈钢）"           ,
"水, 传热油, 285.0–1140.0 W/K·m², 夹套容器（不锈钢）"          ,
"水溶液, 传热油, 230.0–965.0 W/K·m², 夹套容器（不锈钢）"     ,
"有机液, 传热油, 170.0–680.0 W/K·m², 夹套容器（不锈钢）"     ,
"轻油, 传热油, 200.0–740.0 W/K·m², 夹套容器（不锈钢）"         ,
"重油, 水蒸汽, 57.0–230.0 W/K·m², 夹套容器（不锈钢）"           ,
"水, 水蒸汽, 400.0–570.0 W/K·m², 夹套容器（玻璃衬里碳钢）"  ,
"水溶液, 水蒸汽, 285.0–480.0 W/K·m², 夹套容器（玻璃衬里碳钢）",
"有机液, 水蒸汽, 170.0–400.0 W/K·m², 夹套容器（玻璃衬里碳钢）",
"轻油, 水蒸汽, 230.0–425.0 W/K·m², 夹套容器（玻璃衬里碳钢）"   ,
"重油, 盐水, 57.0–230.0 W/K·m², 夹套容器（玻璃衬里碳钢）"         ,
"水, 盐水, 170.0–450.0 W/K·m², 夹套容器（玻璃衬里碳钢）"          ,
"水溶液, 盐水, 140.0–400.0 W/K·m², 夹套容器（玻璃衬里碳钢）"   ,
"有机液, 盐水, 115.0–340.0 W/K·m², 夹套容器（玻璃衬里碳钢）"   ,
"轻油, 盐水, 140.0–370.0 W/K·m², 夹套容器（玻璃衬里碳钢）"       ,
"重油, 传热油, 57.0–200.0 W/K·m², 夹套容器（玻璃衬里碳钢）"     ,
"水, 传热油, 170.0–450.0 W/K·m², 夹套容器（玻璃衬里碳钢）"       ,
"水溶液, 传热油, 140.0–400.0 W/K·m², 夹套容器（玻璃衬里碳钢）",
"有机液, 传热油, 140.0–370.0 W/K·m², 夹套容器（玻璃衬里碳钢）",
"轻油, 传热油, 115.0–400.0 W/K·m², 夹套容器（玻璃衬里碳钢）"   ,
"重油, 水蒸汽, 57.0–200.0 W/K·m², 夹套容器（玻璃衬里碳钢）"     ,
"液体, 水蒸汽, 490.0–980.0 W/K·m², 蛇管式换热器—自然对流"      ,
"液体, 水蒸汽, 730.0–1340.0 W/K·m², 蛇管式换热器—强制对流"    ,
"轻油, 水蒸汽, 190.0–220.0 W/K·m², 蛇管式换热器—自然对流"      ,
"轻油, 水蒸汽, 290.0–540.0 W/K·m², 蛇管式换热器—强制对流"      ,
"润滑油, 水蒸汽, 170.0–200.0 W/K·m², 蛇管式换热器—自然对流"   ,
"润滑油, 水蒸汽, 240.0–490.0 W/K·m², 蛇管式换热器—强制对流"   ,
"重油, 水蒸汽, 73.0–150.0 W/K·m², 蛇管式换热器—自然对流"        ,
"重油, 水蒸汽, 290.0–390.0 W/K·m², 蛇管式换热器—强制对流"      ,
"焦油或沥青, 水蒸汽, 73.0–120.0 W/K·m², 蛇管式换热器—自然对流"   ,
"空气或煤气, 水蒸汽, 20.0–40.0 W/K·m², 蛇管式换热器—强制对流"     ,
"蜜糖, 水蒸汽, 73.0–150.0 W/K·m², 蛇管式换热器—自然对流"             ,
"蜜糖, 热水, 290.0–390.0 W/K·m², 蛇管式换热器—强制对流"              ,
"液体, 热水, 340.0–490.0 W/K·m², 蛇管式换热器—自然对流"              ,
"液体, 热油, 530.0–780.0 W/K·m², 蛇管式换热器—强制对流"              ,
"焦油或沥青, 热油, 49.0–98.0 W/K·m², 蛇管式换热器—自然对流"        ,
"焦油或沥青, 热油, 150.0–240.0 W/K·m², 蛇管式换热器—强制对流"    ,
"冷流体, 热流体, 350.0–2330.0 W/K·m², 蒸发器夹套式"                      ,
"冷流体, 热流体, 580.0–3000.0 W/K·m², 蒸发器-盘管式"                     ,
"冷流体, 热流体, 580.0–2330.0 W/K·m², 蒸发器—水平管式（蒸汽管内冷凝）",
"冷流体, 热流体, 580.0–4700.0 W/K·m², 蒸发器水平管式（蒸汽管外冷凝）",
"冷流体, 热流体, 580.0–3000.0 W/K·m², 蒸发器中央循环管式",
"冷流体, 热流体, 1200.0–5800.0 W/K·m², 蒸发器—带搅拌的中央循环管式",
"冷流体, 热流体, 580.0–3500.0 W/K·m², 蒸发器-悬筐式",
"冷流体, 热流体, 930.0–1750.0 W/K·m², 蒸发器旋液式",
"冷流体, 热流体, 1200.0–7000.0 W/K·m², 蒸发器强制循环型",
"冷流体, 热流体, 930.0–1750.0 W/K·m², 蒸发器-倾斜管式",
"冷流体, 热流体, 580.0–5800.0 W/K·m², 蒸发器-升膜式",
"冷流体, 热流体, 1200.0–3500.0 W/K·m², 蒸发器-降膜式",
"冷流体, 热流体, 1200.0–5800.0 W/K·m², 蒸发器外加热式",
"冷流体, 热流体, 1750.0–7000.0 W/K·m², 蒸发器—刮膜式（粘度1–100cP）",
"冷流体, 热流体, 3500.0–4700.0 W/K·m², 蒸发器—刮膜式（粘度1000–10000cP）",
"冷流体, 热流体, 700.0–1200.0 W/K·m², 蒸发器-叠片离心式"

};

        public class UReferenceItem
        {
            public string FluidHot { get; set; }
            public string FluidCold { get; set; }
            public double UMin { get; set; }
            public double UMax { get; set; }
            public string Type { get; set; }

            public double Recommended => (UMin + UMax) / 2;
            public string Display =>
                $"{FluidHot} - {FluidCold} | {UMin:F0}–{UMax:F0} W/m²·K | {Type}";
        }


        private List<UReferenceItem> _uReferenceData;

        private void OnUInfoClicked(object sender, EventArgs e)
        {
            UReferenceList.Children.Clear();

            foreach (var line in URawDataLines)
            {
                if (TryParseUReference(line, out var item))
                {
                    var label = new Label
                    {
                        Text = item.Display,
                        Padding = 3,
                        FontSize = 12,
                        TextColor = Colors.Black
                    };

                    var frame = new Frame
                    {
                        Content = label,
                        BackgroundColor = Color.FromArgb("#cef7c7"),
                        CornerRadius = 6,
                        Padding = new Thickness(6, 3),  // 更小的上下内边距
                        HasShadow = false,              // 去掉阴影
                        HeightRequest = 45,
                        GestureRecognizers =
                         {
                             new TapGestureRecognizer
                    {
                        Command = new Command(() =>
                        {
                            UEntry.Text = item.Recommended.ToString("F0");
                            UFloatPanel.IsVisible = false;
                        })
                    }
                         }
                    };

                    UReferenceList.Children.Add(frame);
                }
            }

            UFloatPanel.IsVisible = true;
        }


        private bool TryParseUReference(string line, out UReferenceItem item)
        {
            item = null;
            try
            {
                var parts = line.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length < 4) return false;

                var fluids = (parts[0], parts[1]);
                var rangePart = parts[2]; // e.g. "4500.0–6500.0 W/K·m²"
                var type = parts[3];

                var match = Regex.Match(rangePart, @"([\d.]+)[–-]([\d.]+)");
                if (!match.Success) return false;

                double uMin = double.Parse(match.Groups[1].Value);
                double uMax = double.Parse(match.Groups[2].Value);

                item = new UReferenceItem
                {
                    FluidHot = fluids.Item1,
                    FluidCold = fluids.Item2,
                    UMin = uMin,
                    UMax = uMax,
                    Type = type
                };

                return true;
            }
            catch
            {
                return false;
            }
        }


        private void OnUCloseClicked(object sender, EventArgs e)
        {
            UFloatPanel.IsVisible = false;
        }


    }
}


public class TemperatureDrawable : IDrawable
{
    public bool IsCounterFlow { get; set; }
    public double ThIn { get; set; } = 100;
    public double ThOut { get; set; } = 60;
    public double TcIn { get; set; } = 20;
    public double TcOut { get; set; } = 50;
    public double NTU { get; set; } = 0;
    public double Cr { get; set; } = 1;

    private DateTime _lastUpdate = DateTime.Now;
    private float _animationProgress = 0;



    //public void UpdateData(bool isCounterFlow, double thIn, double thOut, double tcIn, double tcOut, 
    //                      int ntu = 0, double cr = 1)
    //{
    //    IsCounterFlow = isCounterFlow;
    //    ThIn = thIn;
    //    ThOut = thOut;
    //    TcIn = tcIn;
    //    TcOut = tcOut;
    //    NTU = ntu;
    //    Cr = cr;
    //    _animationProgress = 0;
    //}

    public void UpdateData(bool isCounterFlow, double thIn, double thOut, double tcIn, double tcOut)
    {
        IsCounterFlow = isCounterFlow;
        ThIn = thIn;
        ThOut = thOut;
        TcIn = tcIn;
        TcOut = tcOut;
        NTU = 0;      // LMTD 法时 NTU = 0，使用直线
        Cr = 1;       // 默认热容比
    }

    /// <summary>
    /// 更新绘图参数（用于NTU-ε法）
    /// </summary>
    public void UpdateData(bool isCounterFlow, double thIn, double thOut, double tcIn, double tcOut, double ntu, double cr)
    {
        IsCounterFlow = isCounterFlow;
        ThIn = thIn;
        ThOut = thOut;
        TcIn = tcIn;
        TcOut = tcOut;
        NTU = ntu;
        Cr = cr;
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        // 1. 计算温度范围
        double minTemp = Math.Min(Math.Min(TcIn, TcOut), Math.Min(ThIn, ThOut)) - 5;
        double maxTemp = Math.Max(Math.Max(TcIn, TcOut), Math.Max(ThIn, ThOut)) + 5;
        double tempRange = maxTemp - minTemp;

        // 2. 绘制坐标轴和刻度
        DrawAxes(canvas, rect, minTemp, maxTemp);

        // 3. 绘制温度曲线
        DrawTemperatureCurves(canvas, rect, minTemp, maxTemp);

        // 4. 绘制流向指示箭头
        DrawFlowArrows(canvas, rect);

        // 5. 添加图例和标签
        DrawLegend(canvas, rect);

        // 6. 添加端点温度标签
        DrawTemperatureLabels(canvas, rect, minTemp, maxTemp);
    }

    private void DrawAxes(ICanvas canvas, RectF rect, double minTemp, double maxTemp)
    {
        // 设置坐标系 (10% 边距)
        float padding = 40;
        float graphWidth = rect.Width - 2 * padding;
        float graphHeight = rect.Height - 2 * padding;

        // 绘制坐标轴
        canvas.StrokeColor = Colors.Gray;
        canvas.StrokeSize = 2;
        canvas.DrawLine(padding, padding, padding, rect.Height - padding);
        canvas.DrawLine(padding, rect.Height - padding, rect.Width - padding, rect.Height - padding);

        // Y轴刻度
        canvas.FontColor = Colors.Gray;
        canvas.FontSize = 12;

        for (int i = 0; i <= 5; i++)
        {
            float y = rect.Height - padding - (i * graphHeight / 5);
            double temp = minTemp + i * (maxTemp - minTemp) / 5;

            canvas.DrawString($"{temp:F0}℃", 5, y - 10, HorizontalAlignment.Left);

            // 水平网格线
            canvas.StrokeColor = Colors.LightGray;
            canvas.StrokeSize = 0.5f;
            canvas.StrokeDashPattern = new float[] { 2, 2 };
            canvas.DrawLine(padding, y, rect.Width - padding, y);
        }

        // X轴标签
        canvas.DrawString("", padding, rect.Height - padding + 20, HorizontalAlignment.Left);
        canvas.DrawString("", rect.Width - padding - 30, rect.Height - padding + 20, HorizontalAlignment.Right);

        // 标题
        canvas.FontSize = 14;
        canvas.FontColor = Colors.Black;
        canvas.DrawString("温度分布曲线", rect.Width / 2, 10, HorizontalAlignment.Center);
    }

    private void DrawTemperatureCurves(ICanvas canvas, RectF rect, double minTemp, double maxTemp)
    {
        float padding = 40;
        float graphWidth = rect.Width - 2 * padding;
        float graphHeight = rect.Height - 2 * padding;
        double tempRange = maxTemp - minTemp;

        // 热流体曲线 (红色)
        canvas.StrokeColor = Color.FromArgb("#EF4444");
        canvas.StrokeSize = 3;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;

        PathF hotPath = new PathF();
        hotPath.MoveTo(padding, GetYPosition(ThIn, minTemp, maxTemp, rect, padding));

        // 热流体终点位置
        float hotEndX = rect.Width - padding;
        float hotEndY = GetYPosition(ThOut, minTemp, maxTemp, rect, padding);

        // 对于LMTD方法或NTU=0的情况，使用直线
        if (NTU < 0.1 || Cr < 0.01)
        {
            hotPath.LineTo(hotEndX, hotEndY);
        }
        else
        {
            // 非线性曲线
            for (int i = 1; i <= 100; i++)
            {
                double xRatio = i / 100.0;
                float x = padding + (float)(xRatio * graphWidth);
                double temp = CalculateHotFluidTemp(xRatio);
                hotPath.LineTo(x, GetYPosition(temp, minTemp, maxTemp, rect, padding));
            }
        }
        canvas.DrawPath(hotPath);

        // 冷流体曲线 (蓝色)
        canvas.StrokeColor = Color.FromArgb("#3B82F6");
        canvas.StrokeSize = 3;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;

        PathF coldPath = new PathF();

        // 冷流体起点位置
        float coldStartX = IsCounterFlow ? rect.Width - padding : padding;
        float coldStartY = GetYPosition(IsCounterFlow ? TcIn : TcIn, minTemp, maxTemp, rect, padding);
        coldPath.MoveTo(coldStartX, coldStartY);

        // 冷流体终点位置
        float coldEndX = IsCounterFlow ? padding : rect.Width - padding;
        float coldEndY = GetYPosition(IsCounterFlow ? TcOut : TcOut, minTemp, maxTemp, rect, padding);

        // 对于LMTD方法或NTU=0的情况，使用直线
        if (NTU < 0.1 || Cr < 0.01)
        {
            coldPath.LineTo(coldEndX, coldEndY);
        }
        else
        {
            // 非线性曲线
            for (int i = 1; i <= 100; i++)
            {
                double xRatio = i / 100.0;
                float x = IsCounterFlow
                    ? rect.Width - padding - (float)(xRatio * graphWidth)
                    : padding + (float)(xRatio * graphWidth);

                double temp = CalculateColdFluidTemp(xRatio);
                coldPath.LineTo(x, GetYPosition(temp, minTemp, maxTemp, rect, padding));
            }
        }
        canvas.DrawPath(coldPath);
    }

    // 计算热流体温度分布
    private double CalculateHotFluidTemp(double xRatio)
    {
        // 对于LMTD方法或NTU=0的情况，使用线性分布
        if (NTU < 0.1 || Cr < 0.01)
            return ThIn - xRatio * (ThIn - ThOut);

        double localEffectiveness = CalculateLocalEffectiveness(xRatio);
        return ThIn - localEffectiveness * (ThIn - TcIn);
    }

    // 计算冷流体温度分布
    private double CalculateColdFluidTemp(double xRatio)
    {
        // 对于LMTD方法或NTU=0的情况，使用线性分布
        if (NTU < 0.1 || Cr < 0.01)
        {
            return IsCounterFlow
                ? TcOut + xRatio * (TcIn - TcOut)
                : TcIn + xRatio * (TcOut - TcIn);
        }

        double localEffectiveness = CalculateLocalEffectiveness(xRatio);

        if (IsCounterFlow)
        {
            // 逆流：冷流体入口在出口端
            return TcIn + localEffectiveness * (ThIn - TcIn) * Cr;
        }
        else
        {
            // 顺流：冷流体入口在入口端
            return TcIn + localEffectiveness * (ThIn - TcIn) * Cr;
        }
    }

    // 计算局部热效能
    private double CalculateLocalEffectiveness(double xRatio)
    {
        double localNTU = NTU * xRatio;

        if (IsCounterFlow)
        {
            // 逆流换热器
            if (Cr < 0.01) // 相变情况
            {
                return 1 - Math.Exp(-localNTU);
            }
            else
            {
                double numerator = 1 - Math.Exp(-localNTU * (1 - Cr));
                double denominator = 1 - Cr * Math.Exp(-localNTU * (1 - Cr));
                return numerator / denominator;
            }
        }
        else
        {
            // 顺流换热器
            return (1 - Math.Exp(-localNTU * (1 + Cr))) / (1 + Cr);
        }
    }

    // 辅助方法：计算Y坐标位置
    private float GetYPosition(double temp, double minTemp, double maxTemp, RectF rect, float padding)
    {
        float graphHeight = rect.Height - 2 * padding;
        double tempRange = maxTemp - minTemp;

        if (tempRange <= 0) // 防止除零错误
            return rect.Height - padding;

        // 温度越高，Y坐标越小（在顶部）
        return (float)(rect.Height - padding - ((temp - minTemp) / tempRange * graphHeight));
    }

    private void DrawTemperatureLabels(ICanvas canvas, RectF rect, double minTemp, double maxTemp)
    {
        float padding = 40;

        //// 热流体标签
        //DrawTempLabel(canvas, rect, padding, minTemp, maxTemp, ThIn, "热入口", true);
        //DrawTempLabel(canvas, rect, rect.Width - padding, minTemp, maxTemp, ThOut, "热出口", false);

        //// 冷流体标签
        //if (IsCounterFlow)
        //{
        //    DrawTempLabel(canvas, rect, rect.Width - padding, minTemp, maxTemp, TcIn, "冷入口", false);
        //    DrawTempLabel(canvas, rect, padding, minTemp, maxTemp, TcOut, "冷出口", true);
        //}
        //else
        //{
        //    DrawTempLabel(canvas, rect, padding, minTemp, maxTemp, TcIn, "冷入口", true);
        //    DrawTempLabel(canvas, rect, rect.Width - padding, minTemp, maxTemp, TcOut, "冷出口", false);
        //}
    }

    private void DrawTempLabel(ICanvas canvas, RectF rect, float x, double minTemp, double maxTemp,
                             double temp, string label, bool leftAlign)
    {
        float padding = 40;
        float y = GetYPosition(temp, minTemp, maxTemp, rect, padding);

        canvas.FontColor = Colors.Black;
        canvas.FontSize = 12;

        // 绘制温度点
        canvas.FillColor = Color.FromArgb(label.StartsWith("热") ? "#EF4444" : "#3B82F6");
        canvas.FillCircle(x, y, 4);

        // 绘制标签
        HorizontalAlignment alignment = leftAlign ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        float offset = leftAlign ? 5 : -5;

        canvas.DrawString($"{label}: {temp:F1}℃",
                         x + offset,
                         y - 15,
                         alignment);
    }

    private void DrawLegend(ICanvas canvas, RectF rect)
    {
        canvas.FontSize = 12;

        // 热流体图例
        canvas.FillColor = Color.FromArgb("#EF4444");
        canvas.FillRectangle(rect.Width - 120, 20, 15, 15);
        canvas.DrawString("热流体", rect.Width - 100, 22, HorizontalAlignment.Left);

        // 冷流体图例
        canvas.FillColor = Color.FromArgb("#3B82F6");
        canvas.FillRectangle(rect.Width - 120, 45, 15, 15);
        canvas.DrawString("冷流体", rect.Width - 100, 47, HorizontalAlignment.Left);

        // NTU信息
        canvas.DrawString($"NTU: {NTU:F2}", rect.Width - 120, 70, HorizontalAlignment.Left);
        canvas.DrawString($"Cr: {Cr:F2}", rect.Width - 120, 92, HorizontalAlignment.Left);

        // 流动方式
        canvas.DrawString($"流动: {(IsCounterFlow ? "逆流" : "顺流")}",
                         rect.Width - 120, 114, HorizontalAlignment.Left);
    }

    private void DrawFlowArrows(ICanvas canvas, RectF rect)
    {
        float arrowSize = 12;
        float padding = 40;
        float graphWidth = rect.Width - 2 * padding;

        // 热流体流向箭头（始终从左向右）
        DrawArrow(canvas,
                 padding + _animationProgress * graphWidth,
                 rect.Height * 0.3f,
                 arrowSize,
                 0,
                 Color.FromArgb("#EF4444")
                 );

        // 冷流体流向箭头
        if (IsCounterFlow)
        {
            // 逆流：冷流体从右向左
            DrawArrow(canvas,
                     rect.Width - padding - _animationProgress * graphWidth,
                     rect.Height * 0.7f,
                     arrowSize,
                     180,
                     Color.FromArgb("#3B82F6")
                     );
        }
        else
        {
            // 顺流：冷流体从左向右
            DrawArrow(canvas,
                     padding + _animationProgress * graphWidth,
                     rect.Height * 0.7f,
                     arrowSize,
                     0,
                     Color.FromArgb("#3B82F6")
                   );
        }
    }

    private void DrawArrow(ICanvas canvas, float x, float y, float size, float angle, Color color)
    {
        canvas.SaveState();
        canvas.Translate(x, y);
        canvas.Rotate(angle);

        // 绘制箭头
        var path = new PathF();
        path.MoveTo(-size, -size / 2);
        path.LineTo(0, 0);
        path.LineTo(-size, size / 2);
        path.Close();

        string label = "";
        canvas.FillColor = color;
        canvas.FillPath(path);

        // 添加标签
        canvas.FontColor = color;
        canvas.FontSize = 10;
        canvas.DrawString(label, -size - 5, 0, HorizontalAlignment.Right);

        canvas.RestoreState();
    }

    private void UpdateAnimation()
    {
        // 每100ms更新一次动画进度
        if ((DateTime.Now - _lastUpdate).TotalMilliseconds > 100)
        {
            _animationProgress = (_animationProgress + 0.03f) % 1;
            _lastUpdate = DateTime.Now;
        }
    }
}


