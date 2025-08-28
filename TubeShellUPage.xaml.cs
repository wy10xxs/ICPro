using Microsoft.Maui;

namespace MauiApp2.page;

public partial class TubeShellUPage : ContentPage
{
    private const string FormulaText = "总传热系数计算公式（基于管外表面积）：\n\n" +
                                      "1/Uₒ = 1/(hᵢ · Aᵢ/Aₒ) + Rf,ᵢ · Aᵢ/Aₒ + δ/(k · Aₘ/Aₒ) + Rf,ₒ + 1/hₒ\n\n" +
                                      "其中：\n" +
                                      "• Aᵢ/Aₒ = dᵢ/dₒ\n" +
                                      "• Aₘ/Aₒ = (dₒ - dᵢ)/(ln(dₒ/dᵢ) · dₒ)";

    public TubeShellUPage()
    {
        InitializeComponent();
        DisplayFormula();
    }

    private void DisplayFormula()
    {
        ResultLabel.Text = FormulaText;
    }

    private void OnCalculateUClicked(object sender, EventArgs e)
    {
        try
        {
            double hi = ParseEntry(HiEntry.Text, "管内侧换热系数");
            double rfi = ParseEntry(RfiEntry.Text, "内污垢热阻");
            double di = ParseEntry(DiEntry.Text, "管内径");
            double d_o = ParseEntry(DoEntry.Text, "管外径");
            double k = ParseEntry(KEntry.Text, "导热系数");
            double rfo = ParseEntry(RfoEntry.Text, "外污垢热阻");
            double ho = ParseEntry(HoEntry.Text, "管外侧换热系数");

            // 计算面积比
            double areaRatio_i_o = di / d_o; // Aᵢ/Aₒ = dᵢ/dₒ
            double logMeanAreaRatio = CalculateLogMeanAreaRatio(di, d_o); // Aₘ/Aₒ

            // 计算壁厚
            double delta = (d_o - di) / 2.0;

            // 计算总热阻（基于管外表面积）
            double R_total = 1.0 / (hi * areaRatio_i_o)   // 管内对流热阻
                            + rfi * areaRatio_i_o          // 内污垢热阻
                            + delta / (k * logMeanAreaRatio) // 管壁导热热阻
                            + rfo                         // 外污垢热阻
                            + 1.0 / ho;                   // 管外对流热阻

            double Uo = 1.0 / R_total;

            ResultLabel.Text = $"✅ 计算结果：\n\n" +
                              $"• 总热阻 R_total: {R_total:F6} m²·K/W\n" +
                              $"• 总传热系数 Uₒ: {Uo:F2} W/m²·K\n\n" +
                              $"详细计算：\n" +
                              $"1. Aᵢ/Aₒ = {di:F4}/{d_o:F4} = {areaRatio_i_o:F4}\n" +
                              $"2. Aₘ/Aₒ = {logMeanAreaRatio:F4}\n" +
                              $"3. 管壁厚度 δ = {delta:F4} m";
        }
        catch (Exception ex)
        {
            ResultLabel.Text = $"❌ 错误：{ex.Message}\n\n{FormulaText}";
        }
    }

    private double CalculateLogMeanAreaRatio(double di, double d_o)
    {
        if (Math.Abs(d_o - di) < 1e-10)
            throw new Exception("管内径和管外径不能相等");

        if (di <= 0 || d_o <= 0)
            throw new Exception("管径必须大于0");

        double ratio = d_o / di;
        double logMeanDiameter = (d_o - di) / Math.Log(ratio);
        return logMeanDiameter / d_o;
    }

    private double ParseEntry(string text, string name)
    {
        if (!double.TryParse(text, out double value) || value <= 0)
            throw new Exception($"{name} 输入无效（必须是正数）");
        return value;
    }
}