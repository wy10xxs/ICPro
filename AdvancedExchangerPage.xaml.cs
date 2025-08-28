using System;
using System.Security.Cryptography.Xml;
using System.Text.RegularExpressions;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace MauiApp2.page
{
    public partial class AdvancedExchangerPage : ContentPage
    {
        
        public AdvancedExchangerPage()
        {
            InitializeComponent();
            // 绑定事件处理程序
            CounterFlowCheckBox.CheckedChanged += OnFlowTypeChanged;
            ParallelFlowCheckBox.CheckedChanged += OnFlowTypeChanged;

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


        //private void OnCalculateClicked(object sender, EventArgs e)
        //{
        //    string resultText = "【出口温度计算结果】\n";
        //    resultText += "------------------------------------------\n";

        //    try
        //    {
        //        // === 参数读取 ===
        //        double U = ParseEntry(UEntry.Text, "总传热系数");
        //        double A = ParseEntry(AreaEntry.Text, "换热面积");
        //        double ThIn = ParseEntry(ThInEntry.Text, "热流体入口温度");
        //        double TcIn = ParseEntry(TcInEntry.Text, "冷流体入口温度");
        //        double mHot = ParseEntry(HotFlowEntry.Text, "热流体流量");
        //        double cpHot = ParseEntry(HotCpEntry.Text, "热流体比热容");
        //        double mCold = ParseEntry(ColdFlowEntry.Text, "冷流体流量");
        //        double cpCold = ParseEntry(ColdCpEntry.Text, "冷流体比热容");

        //        bool isCounterFlow = CounterFlowCheckBox.IsChecked;

        //        double Ch = mHot * cpHot;
        //        double Cc = mCold * cpCold;
        //        double Cmin = Math.Min(Ch, Cc);
        //        double Cmax = Math.Max(Ch, Cc);
        //        double Cr = Cmin / Cmax;
        //        double NTU = U * A / Cmin;

        //        // === ε计算 ===
        //        double epsilon = 0;
        //        if (isCounterFlow)
        //        {
        //            // 逆流 ε
        //            if (Math.Abs(Cr - 1.0) < 1e-6)
        //            {
        //                epsilon = NTU / (1 + NTU);
        //            }
        //            else
        //            {
        //                double expTerm = Math.Exp(-NTU * (1 - Cr));
        //                epsilon = (1 - expTerm) / (1 - Cr * expTerm);
        //            }
        //        }
        //        else
        //        {
        //            // 顺流 ε
        //            epsilon = (1 - Math.Exp(-NTU * (1 + Cr))) / (1 + Cr);
        //        }

        //        resultText += $"• 热容比 Cr: {Cr:F3}\n";
        //        resultText += $"• NTU 数值: {NTU:F3}\n";
        //        resultText += $"• 热效能 ε: {epsilon:F4}\n";

        //        // === 热负荷 Q ===
        //        double Q = epsilon * Cmin * (ThIn - TcIn);
        //        resultText += $"• 计算热负荷 Q: {Q / 1000:F2} kW\n";

        //        // === 出口温度 ===
        //        double ThOut = ThIn - Q / Ch;
        //        double TcOut = TcIn + Q / Cc;

        //        resultText += $"• 热流体出口温度 Th_out: {ThOut:F2} ℃\n";
        //        resultText += $"• 冷流体出口温度 Tc_out: {TcOut:F2} ℃\n";

        //        ResultLabel.Text = resultText;
        //    }
        //    catch (Exception ex)
        //    {
        //        ResultLabel.Text = $"❌ 错误: {ex.Message}";
        //    }
        //}

        private void OnCalculateClicked(object sender, EventArgs e)
        {
            string resultText = "【出口温度计算结果】\n";
            resultText += "------------------------------------------\n";

            try
            {
                // === 参数读取 ===
                double U = ParseEntry(UEntry.Text, "总传热系数");
                double A = ParseEntry(AreaEntry.Text, "换热面积");
                double ThIn = ParseEntry(ThInEntry.Text, "热流体入口温度");
                double TcIn = ParseEntry(TcInEntry.Text, "冷流体入口温度");
                double mHot = ParseEntry(HotFlowEntry.Text, "热流体流量");
                double cpHot = ParseEntry(HotCpEntry.Text, "热流体比热容");
                double mCold = ParseEntry(ColdFlowEntry.Text, "冷流体流量");
                double cpCold = ParseEntry(ColdCpEntry.Text, "冷流体比热容");

                bool isCounterFlow = CounterFlowCheckBox.IsChecked;

                double Ch = mHot * cpHot;
                double Cc = mCold * cpCold;
                double Cmin = Math.Min(Ch, Cc);
                double Cmax = Math.Max(Ch, Cc);
                double Cr = Cmin / Cmax;

                double NTU = U * A / Cmin;

                resultText += $"• 热容比 Cr: {Cr:F3}\n";
                resultText += $"• NTU 数值: {NTU:F3}\n";

                // === ε计算 ===
                double epsilon = CalcEpsilon(NTU, Cr, isCounterFlow);
                resultText += $"• 热效能 ε: {epsilon:F4} (范围应在 0~1 之间)\n";

                // === 热负荷 Q ===
                double deltaTmax = ThIn - TcIn;
                double Q = epsilon * Cmin * deltaTmax;
                resultText += $"• 最大温差 ΔTmax: {deltaTmax:F2} ℃\n";
                resultText += $"• 实际热负荷 Q: {Q / 1000:F2} kW\n";

                // === 出口温度 ===
                double ThOut = ThIn - Q / Ch;
                double TcOut = TcIn + Q / Cc;

                resultText += $"• 热流体出口温度 Th_out: {ThOut:F2} ℃\n";
                resultText += $"• 冷流体出口温度 Tc_out: {TcOut:F2} ℃\n";

                // === 附加提示 ===
                if (epsilon > 0.95)
                    resultText += "🔹 系统接近最大换热能力，已高度利用。\n";
                else if (epsilon < 0.2)
                    resultText += "🔹 换热效率偏低，可能面积不足或U值偏小。\n";

                ResultLabel.Text = resultText;
            }
            catch (Exception ex)
            {
                ResultLabel.Text = $"❌ 错误: {ex.Message}";
            }
        }

        // === 热效能 ε 计算函数 ===
        private double CalcEpsilon(double NTU, double Cr, bool isCounterFlow)
        {
            if (NTU < 0)
                throw new ArgumentException("NTU 不可为负");

            if (isCounterFlow)
            {
                if (Math.Abs(Cr - 1.0) < 1e-6)
                    return NTU / (1 + NTU);

                double expTerm = Math.Exp(-NTU * (1 - Cr));
                double denominator = 1 - Cr * expTerm;

                if (Math.Abs(denominator) < 1e-8)
                    throw new Exception("计算 ε 时分母趋近于零，可能数值不稳定");

                return (1 - expTerm) / denominator;
            }
            else
            {
                return (1 - Math.Exp(-NTU * (1 + Cr))) / (1 + Cr);
            }
        }


        



        private double ParseEntry(string text, string name)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new Exception($"{name} 不能为空");
            if (!double.TryParse(text, out double value))
                throw new Exception($"{name} 不是有效数字");
            return value;
        }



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