using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace MauiApp2.page;

public partial class TCProtecterPage : ContentPage
{
    private ObservableCollection<MaterialRecommendation> _recommendations;

    public TCProtecterPage()
    {
        InitializeComponent();

        // 开始加载数据
        LoadData();
    }

    private async void LoadData()
    {
        try
        {
            // 创建数据列表
            var data = new List<MaterialRecommendation>
{
    new("醋酸溶剂", "粗制或提纯", "Monel或镍"),
    new("醋酸", "10% - 21˚C (70˚F)", "304不锈钢"),
    new("醋酸", "50% - 21˚C (70˚F)", "304不锈钢"),
    new("醋酸", "50% - 100˚C (212˚F)", "316不锈钢"),
    new("醋酸", "99% - 21˚C (70˚F)", "430不锈钢"),
    new("醋酸", "99% - 100˚C (212˚F)", "430不锈钢"),
    new("无水醋酸", "", "Monel"),
    new("丙酮", "100˚C (212˚F)", "304不锈钢"),
    new("乙炔", "", "304、 Monel、镍"),
    new("乙醇", "21˚C (70˚F)", "304不锈钢"),
    new("乙醇", "100˚C (212˚F)", "304不锈钢"),
    new("甲醇", "21˚C (70˚F)", "304不锈钢"),
    new("甲醇", "100˚C (212˚F)", "304不锈钢"),
    new("铝", "熔化", "铸铁"),
    new("醋酸铝", "饱和", "304不锈钢"),
    new("硫酸铝", "10% - 21˚C (70˚F)", "304不锈钢"),
    new("硫酸铝", "饱和21˚C (70˚F)", "304不锈钢"),
    new("硫酸铝", "10% - 100˚C (212˚F)", "316不锈钢"),
    new("硫酸铝", "饱和100˚C (212˚F)", "316不锈钢"),
    new("氨", "各种浓度21˚C (70˚F)", "304不锈钢"),
    new("氯化铵", "各种浓度100˚C (212˚F)", "316不锈钢"),
    new("硝酸铵", "各种浓度21˚C (70˚F)", "304不锈钢"),
    new("硝酸铵", "各种浓度100˚C (212˚F)", "304不锈钢"),
    new("硫酸铵", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("硫酸铵", "10% - 100˚C (212˚F)", "316不锈钢"),
    new("硫酸铵", "饱和100˚C (212˚F)", "316不锈钢"),
    new("苯胺", "各种浓度21˚C (70˚F)", "304不锈钢"),
    new("醋酸戊酯", "", "Monel"),
    new("沥青", "", "钢(C1018)、磷青铜、Monel 、镍"),
    new("碳酸钡", "21˚C (70˚F)", "304不锈钢"),
    new("氯化钡", "5% - 21˚C (70˚F)", "Monel"),
    new("氯化钡", "饱和21˚C (70˚F)", "Monel"),
    new("氯化钡", "含水-热态", "316不锈钢"),
    new("氢氧化钡", "", "钢(C1018)"),
    new("硫酸钡", "", "镍铬合金"),
    new("苯", "21˚C (70˚F)", "304不锈钢"),
    new("轻质汽油", "", "钢(C1018)、Monel、 Inconel"),
    new("粗苯", "热态", "304不锈钢"),
    new("硼酸", "5%热态或冷态", "304不锈钢"),
    new("溴", "21˚C (70˚F)", "钽"),
    new("丁二烯", "", "铜、304不锈钢"),
    new("丁烷", "21˚C (70˚F)", "304不锈钢"),
    new("醋酸异丁脂", "", "Monel"),
    new("丁醇", "", "铜"),
    new("丁烯", "", "钢(C1018)、磷青铜"),
    new("丁酸", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("丁酸", "5% - 66˚C (150˚F)", "304不锈钢"),
    new("亚硫酸氢钙", "21˚C (70˚F)", "316不锈钢"),
    new("氯酸钙", "稀释21˚C (70˚F)", "304不锈钢"),
    new("氯酸钙", "稀释66˚C (150˚F)", "304不锈钢"),
    new("氢氧化钙", "10% - 100˚C (212˚F)", "304不锈钢"),
    new("氢氧化钙", "20% - 100˚C (212˚F)", "304不锈钢"),
    new("氢氧化钙", "50% - 100˚C (212˚F)", "317不锈钢"),
    new("石碳酸", "全部100˚C (21˚F)", "316不锈钢"),
    new("二氧化碳", "干", "钢(C1018)、 Monel"),
    new("二氧化碳", "湿", "铝、Monel、镍"),
    new("四氯化碳", "10% - 70˚F", "Monel"),
    new("苛性二氯乙醚", "", "316不锈钢、317不锈钢"),
    new("氯气", "干21˚C (70˚F)", "317不锈钢"),
    new("氯气", "潮湿21˚C (70˚F)", "Hastelloy C"),
    new("氯气", "潮湿100˚C (212˚F)", "Hastelloy C"),
    new("铬酸", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("铬酸", "10% - 100˚C (212˚F)", "316不锈钢"),
    new("铬酸", "50% - 100˚C (212˚F)", "316不锈钢"),
    new("柠檬酸", "15% - 21˚C (70˚F)", "304不锈钢"),
    new("柠檬酸", "15% - 100˚C (212˚F)", "316不锈钢"),
    new("柠檬酸", "浓缩100˚C (212˚F)", "317不锈钢"),
    new("煤焦油", "热态", "304不锈钢"),
    new("焦炉煤气", "", "铝"),
    new("硝酸铜", "", "304, 316"),
    new("硫酸铜", "", "304, 316"),
    new("制芯油", "", "316不锈钢"),
    new("棉籽油", "", "钢(C1018)、Monel、镍"),
    new("甲氧甲酚", "", "304不锈钢"),
    new("原木焦油", "", "钢(C 1018)、Monel 、镍"),
    new("氰气", "", "304不锈钢"),
    new("道氏热载体", "", "钢(C1018)"),
    new("泻盐", "热态和冷态", "304不锈钢"),
    new("醋酸乙酯", "", "Monel"),
    new("氯乙烷", "21˚C (70˚F)", "304不锈钢"),
    new("乙二醇", "", "钢(C1018)"),
    new("硫酸乙酯", "21˚C (70˚F)", "Monel"),
    new("氯化铁", "1% - 21˚C (70˚F)", "316不锈钢"),
    new("氯化铁", "5% - 21˚C (70˚F)", "钽"),
    new("氯化铁", "5% -沸腾", "钽"),
    new("硫酸铁", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("硫酸亚铁", "稀释21˚C (70˚F)", "304不锈钢"),
    new("甲醛", "", "304不锈钢"),
    new("氟利昂", "", "钢(C1018)"),
    new("甲酸", "5% - 21˚C (70˚F)", "316不锈钢"),
    new("甲酸", "5% - 66˚C (150˚F)", "316不锈钢"),
    new("鞣酸", "5% - 21˚C (70˚F)", "Monel"),
    new("鞣酸", "5% - 66˚C (150˚F)", "Monel"),
    new("汽油", "21˚C (70˚F)", "304不锈钢"),
    new("葡萄糖", "21˚C (70˚F)", "304不锈钢"),
    new("甘油", "21˚C (70˚F)", "304不锈钢"),
    new("Glycerol", "", "304不锈钢"),
    new("热处理", "", "446不锈钢"),
    new("氢溴酸", "48% - 100˚C (212˚F)", "Hastelloy B"),
    new("盐酸", "1% - 21˚C (70˚F)", "Hastelloy C"),
    new("盐酸", "1% - 100˚C (212˚F)", "Hastelloy B"),
    new("盐酸", "5% - 21˚C (70˚F)", "Hastelloy C"),
    new("盐酸", "5% - 100˚C (212˚F)", "Hastelloy B"),
    new("盐酸", "25% - 21˚C (70˚F)", "Hastelloy B"),
    new("盐酸", "25% - 100˚C (212˚F)", "Hastelloy B"),
    new("氢氰酸", "", "316不锈钢"),
    new("氢氟酸", "", "Hastelloy C"),
    new("过氧化氢", "21˚C (70˚F)", "316不锈钢"),
    new("过氧化氢", "100˚C (212˚F)", "316不锈钢"),
    new("硫化氢", "干和湿", "316不锈钢"),
    new("碘", "21˚C (70˚F)", "钽"),
    new("煤油", "21˚C (70˚F)", "304不锈钢"),
    new("乳酸", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("乳酸", "5% - 66˚C (150˚F)", "316不锈钢"),
    new("乳酸", "10% - 100˚C (212˚F)", "钽"),
    new("漆", "21˚C (70˚F)", "316不锈钢"),
    new("胶乳", "", "钢(C1018)"),
    new("石硫合剂", "", "钢(C1018)、304不锈钢、Monel"),
    new("亚麻籽油", "21˚C (70˚F)", "304不锈钢"),
    new("氯化镁", "5% - 21˚C (70˚F)", "Monel"),
    new("氯化镁", "5% - 100˚C (212˚F)", "镍"),
    new("硫酸镁", "冷态和热态", "Monel"),
    new("苹果酸", "冷态和热态", "316不锈钢"),
    new("汞", "", "钢(C1018)、 304"),
    new("甲烷", "21˚C (70˚F)", "钢(1020)"),
    new("牛奶", "", "304、镍"),
    new("混合酸", "", "20号Carpenter"),
    new("糖蜜", "", "钢(C1018)、304不锈钢、Monel、镍"),
    new("氢氯酸", "21˚C (70˚F)", "钽"),
    new("Nap试剂", "21˚C (70˚F)", "304不锈钢"),
    new("天然气", "21˚C (70˚F)", "304不锈钢"),
    new("氖", "21˚C (70˚F)", "304不锈钢"),
    new("氯化镍", "21˚C (70˚F)", "304不锈钢"),
    new("硫酸镍", "冷态和热态", "304不锈钢"),
    new("硝酸", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("硝酸", "20% - 21˚C (70˚F)", "304不锈钢"),
    new("硝酸", "50% - 21˚C (70˚F)", "304不锈钢"),
    new("硝酸", "50% - 100˚C (212˚F)", "304不锈钢"),
    new("硝酸", "65% - 100˚C (212˚F)", "316不锈钢"),
    new("硝酸", "浓缩- 21˚C (70˚F)", "304不锈钢"),
    new("硝酸", "浓缩- 100˚C (212˚F)", "钽"),
    new("硝基苯", "21˚C (70˚F)", "304不锈钢"),
    new("亚硝酸", "", "304不锈钢"),
    new("油酸", "21˚C (70˚F)", "316不锈钢"),
    new("发烟硫酸", "21˚C (70˚F)", "316不锈钢"),
    new("草酸", "5% -冷态和热态", "304不锈钢"),
    new("草酸", "10% - 100˚C (212˚F)", "Monel"),
    new("氧", "21˚C (70˚F)", "钢(C1018)"),
    new("氧", "液体", "304不锈钢"),
    new("棕榈酸", "", "316不锈钢"),
    new("石油醚", "", ""),
    new("苯酚", "", "304不锈钢"),
    new("戊烷", "", "304不锈钢"),
    new("磷酸", "1% - 21˚C (70˚F)", "304不锈钢"),
    new("磷酸", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("磷酸", "10% - 21˚C (70˚F)", "316不锈钢"),
    new("磷酸", "10% - 100˚C (212˚F)", "Hastelloy C"),
    new("磷酸", "30% - 21˚C (70˚F)", "Hastelloy B"),
    new("苦味酸", "21˚C (70˚F)", "304不锈钢"),
    new("溴化钾", "21˚C (70˚F)", "316不锈钢"),
    new("碳酸钾", "1% - 21˚C (70˚F)", "304不锈钢"),
    new("氯酸钾", "21˚C (70˚F)", "304不锈钢"),
    new("氯化钾", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("氯化钾", "5% - 100˚C (212˚F)", "304不锈钢"),
    new("氢氧化钾", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("氢氧化钾", "25% - 100˚C (212˚F)", "304不锈钢"),
    new("氢氧化钾", "50% - 100˚C (212˚F)", "316不锈钢"),
    new("硝酸钾", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("硝酸钾", "5% - 100˚C (212˚F)", "304不锈钢"),
    new("高锰酸钾", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("硫酸钾", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("硫酸钾", "5% - 100˚C (212˚F)", "304不锈钢"),
    new("硫化钾", "21˚C (70˚F)", "304不锈钢"),
    new("丙烷", "", "304不锈钢"),
    new("连苯三酚", "", "304不锈钢"),
    new("重硫酸奎宁", "干", "316不锈钢"),
    new("硫酸奎宁", "干", "304不锈钢"),
    new("树脂", "", "304不锈钢"),
    new("松香", "熔化", "304不锈钢"),
    new("海水", "", "Monel"),
    new("Salommoniac", "", "Monel"),
    new("水杨酸", "", "镍"),
    new("虫胶", "", "304不锈钢"),
    new("皂", "21˚C (70˚F)", "304不锈钢"),
    new("碳酸氢钠", "各种浓度21˚C (70˚F)", "304不锈钢"),
    new("碳酸氢钠", "5% - 66˚C (150˚F)", "304不锈钢"),
    new("硫酸氢钠", "", "Monel"),
    new("碳酸钠", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("碳酸钠", "5% - 66˚C (150˚F)", "304不锈钢"),
    new("氯化钠", "5% - 21˚C (70˚F)", "316不锈钢"),
    new("氯化钠", "5% - 66˚C (150˚F)", "316不锈钢"),
    new("氯化钠", "饱和- 21˚C (70˚F)", "316不锈钢"),
    new("氯化钠", "饱和- 100˚C (212˚F)", "316不锈钢"),
    new("氟化钠", "5% - 21˚C (70˚F)", "Monel"),
    new("氢氧化钠", "", "304不锈钢"),
    new("次氯化钠", "5%蒸馏", "316不锈钢"),
    new("硝酸钠", "熔融", "317不锈钢"),
    new("过氧化钠", "", "304不锈钢"),
    new("磷酸钠", "", "钢(C1018)"),
    new("硅酸钠", "", "钢(C1018)"),
    new("硫酸钠", "21˚C (70˚F)", "304不锈钢"),
    new("硫化钠", "21˚C (70˚F)", "316不锈钢"),
    new("亚硫酸钠", "66˚C (150˚F)", "304不锈钢"),
    new("蒸汽", "", "304不锈钢"),
    new("硬脂酸", "", "304不锈钢"),
    new("二氧化硫", "潮湿气体- 21˚C (70˚F)", "316不锈钢"),
    new("二氧化硫", "气体- 300˚C (575˚F)", "304不锈钢"),
    new("硫", "干-熔化", "304不锈钢"),
    new("硫", "湿", "316不锈钢"),
    new("硫酸", "5% - 21˚C (70˚F)", "20号Carp 、 Hastelloy B"),
    new("硫酸", "5% - 100˚C (212˚F)", "20号Carp 、 Hastelloy B"),
    new("硫酸", "10% - 21˚C (70˚F)", "20号Carp 、 Hastelloy B"),
    new("硫酸", "10% - 100˚C (212˚F)", "20号Carp 、 Hastelloy B"),
    new("硫酸", "50% - 21˚C (70˚F)", "20号Carp 、 Hastelloy B"),
    new("硫酸", "50% - 100˚C (212˚F)", "20号Carp 、 Hastelloy B"),
    new("硫酸", "90% - 21˚C (70˚F)", "20号Carp 、 Hastelloy B"),
    new("硫酸", "90% - 100˚C (212˚F)", "Hastelloy D"),
    new("丹宁酸", "70˚F", "304不锈钢"),
    new("焦油", "", "钢(C1018) 、 304 、Monel、镍"),
    new("酒石酸", "21˚C (70˚F)", "304不锈钢"),
    new("酒石酸", "66˚C (150˚F)", "316不锈钢"),
    new("锡", "熔化", "铸铁"),
    new("Tolvene", "", "铝、磷光体、铜、 Monel"),
    new("三氯乙烯", "", "钢(C1018)"),
    new("松脂", "", "304不锈钢"),
    new("清漆", "", "304不锈钢"),
    new("植物油", "", "钢(C1018) 、 304 、Monel"),
    new("醋", "", "304不锈钢"),
    new("水", "淡水", "铜、钢(C1018) 、Monel"),
    new("水", "盐水", "铝"),
    new("威士忌、酒", "", "304不锈钢、镍"),
    new("二甲苯", "", "铜"),
    new("锌", "熔化", "铸铁"),
    new("氯化锌", "", "Monel"),
    new("硫酸锌", "5% - 21˚C (70˚F)", "304不锈钢"),
    new("硫酸锌", "饱和- 21˚C (70˚F)", "304不锈钢"),
    new("硫酸锌", "25% - 100˚C (212˚F)", "304不锈钢")
};

            // 生成 HTML 表格
            string html = GenerateHtmlTable(data);

            // 创建 HTML 源
            var htmlSource = new HtmlWebViewSource { Html = html };

            // 在主线程更新 UI
            Device.BeginInvokeOnMainThread(() =>
            {
                webView.Source = htmlSource;
                loadingIndicator.IsVisible = false;
                webView.IsVisible = true;
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("错误", $"加载数据时出错: {ex.Message}", "确定");
        }
    }

    private string GenerateHtmlTable(List<MaterialRecommendation> data)
    {
        var html = new StringBuilder();

        // HTML 头部和内联样式
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html>");
        html.AppendLine("<head>");
        html.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0, user-scalable=yes'>");
        html.AppendLine("<style>");
        html.AppendLine("body, html { height: 100%; margin: 0; padding: 0; background-color: #ffffff; }");
        html.AppendLine(".container { height: 100%; display: flex; flex-direction: column; }");
        html.AppendLine(".scroll-container { flex: 1; overflow-y: auto; background-color: #ffffff; }");
        html.AppendLine("table { width: 100%; border-collapse: collapse; }");
        html.AppendLine("td { padding: 12px 15px; font-size: 14px; color: #333333; border-bottom: 1px solid #eaeaea; }");

        // 交替行背景色 - 使用更可靠的选择器
        html.AppendLine("tr.row-odd { background-color: #ffffff; }");
        html.AppendLine("tr.row-even { background-color: #f8fafd; }");

        // 悬停效果 - 使用 !important 确保覆盖
        html.AppendLine("tr:hover { background-color: #e6f0ff !important; }");
        html.AppendLine("tr:hover td { color: #1a56db !important; font-weight: 500 !important; }");

        // 单元格细节优化
        html.AppendLine("td:first-child { font-weight: 500; color: #1e293b; }");
        html.AppendLine("</style>");
        html.AppendLine("</head>");

        // 表格内容 (只包含数据行)
        html.AppendLine("<body>");
        html.AppendLine("<div class='container'>");
        html.AppendLine("<div class='scroll-container'>");
        html.AppendLine("<table>");
        html.AppendLine("<tbody>");

        // 添加数据行 (不包含表头)
        for (int i = 0; i < data.Count; i++)
        {
            var item = data[i];
            var bgColor = (i % 2 == 0) ? "#ffffff" : "#f8fafd"; // ✅ 明确写进 style

            html.AppendLine($"<tr style='background-color:{bgColor};'>");
            html.AppendLine($"<td>{EscapeHtml(item.Substance)}</td>");
            html.AppendLine($"<td>{EscapeHtml(item.Condition)}</td>");
            html.AppendLine($"<td>{EscapeHtml(item.RecommendedMetal)}</td>");
            html.AppendLine("</tr>");
        }

        html.AppendLine("</tbody>");
        html.AppendLine("</table>");
        html.AppendLine("</div>");
        html.AppendLine("</div>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");

        return html.ToString();
    }

    private string EscapeHtml(string input)
    {
        return input?
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;") ?? string.Empty;
    }

    // 简化的数据模型
    public class MaterialRecommendation
    {
        public string Substance { get; set; }
        public string Condition { get; set; }
        public string RecommendedMetal { get; set; }

        public MaterialRecommendation(string s, string c, string m)
        {
            Substance = s;
            Condition = c;
            RecommendedMetal = m;
        }
    }
}