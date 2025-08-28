namespace MauiApp2.page;

public partial class ValveSelectorPage : ContentPage
{
    private readonly Action<double, double, string> _onSelected;
    private readonly List<ValveOption> _options;

    public ValveSelectorPage(List<ValveOption> options, Action<double, double, string> onSelected)
    {
        InitializeComponent();
        _options = options;
        _onSelected = onSelected;
        ValveListView.ItemsSource = _options;
    }

    private void OnValveSelected(object sender, SelectionChangedEventArgs e)
    {
        // 确保有选中项且不是取消选择
        if (e.CurrentSelection.Count > 0 && e.CurrentSelection[0] is ValveOption selected)
        {
            // 立即执行回调
            _onSelected?.Invoke(selected.FL, selected.xT, selected.Display);

            // 关闭模态页面
            Navigation.PopModalAsync();

            // 清除选择以便下次能再次选择同一项
            ((CollectionView)sender).SelectedItem = null;
        }
    }

    private void OnCancelClicked(object sender, EventArgs e)
    {
        Navigation.PopModalAsync();
    }

    private void OnMoreClicked(object sender, EventArgs e)
    {
        MainContent.IsVisible = false;
        HtmlPanel.IsVisible = true;
    
            var filePath = "ValveTable.html";  // 仅文件名即可
            HtmlViewer.Source = new UrlWebViewSource
            {
                Url = $"file:///android_asset/{filePath}" // Android
            };
      

       // HtmlViewer.IsVisible = !HtmlViewer.IsVisible;
       // MoreButton.Text = HtmlViewer.IsVisible ? "收起详细内容" : "更多详细内容";
    }

    private void OnHideClicked(object sender, EventArgs e)
    {
        HtmlPanel.IsVisible = false;
        MainContent.IsVisible = true;
    }

}