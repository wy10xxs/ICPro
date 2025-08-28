namespace MauiApp2.page;

public partial class AboutPage : ContentPage
{


    public AboutPage()
    {
        InitializeComponent();
       // CheckImageSource();
    }

    private void CheckImageSource()
    {
        try
        {
            // 方法1：检查资源是否存在
            var resource = ImageSource.FromResource("author_photo.png");
            Console.WriteLine($"资源加载状态: {resource != null}");

            // 方法2：使用内置资源测试
           

            // 如果内置图片能显示，说明是图片路径问题
        }
        catch (Exception ex)
        {
            Console.WriteLine($"图片加载错误: {ex.Message}");
        }
    }
}