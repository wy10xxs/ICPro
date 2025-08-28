

namespace MauiApp2.page;

public partial class ConditionPage : ContentPage
{
    private readonly Action<double, double, double?, double, string> _onSelected;
    private readonly List<SteamOrGasCondition> _options;

    public ConditionPage(List<SteamOrGasCondition> options, Action<double, double, double?, double, string> onSelected)
    {
        InitializeComponent();
        _options = options;
        _onSelected = onSelected;
        CanshuListView.ItemsSource = _options;
    }

    private void OnValveSelected(object sender, SelectionChangedEventArgs e)
    {
        // 确保有选中项且不是取消选择
        if (e.CurrentSelection.Count > 0 && e.CurrentSelection[0] is SteamOrGasCondition selected)
        {
            // 立即执行回调
            _onSelected?.Invoke(selected.Gamma, selected.Fγ, selected.Note, selected.Pc, selected.Display);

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
}