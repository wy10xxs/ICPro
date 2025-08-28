using Microsoft.Maui.Controls;
using System.Reflection;
using System.Text;


namespace MauiApp2.page;

public partial class HelpDocumentPage : ContentPage
{
	public HelpDocumentPage(string htmlResourceName)
	{
		InitializeComponent();
        LoadHtmlResource(htmlResourceName);
    }

    private async void LoadHtmlResource(string resourceName)
    {
        try
        {
            // 从嵌入式资源加载HTML
            using var stream = await FileSystem.OpenAppPackageFileAsync(resourceName);
            using var reader = new StreamReader(stream);
            string htmlContent = await reader.ReadToEndAsync();

            var htmlSource = new HtmlWebViewSource
            {
                Html = htmlContent
            };

            HelpWebView.Source = htmlSource;
        }
        catch (Exception ex)
        {
            // 处理加载错误
            HelpWebView.Source = new HtmlWebViewSource
            {
                Html = $"<html><body><h1>错误加载帮助文档</h1><p>{ex.Message}</p></body></html>"
            };
        }
    }
}
