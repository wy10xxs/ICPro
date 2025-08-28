using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using System.Text.Json;
using System.Text;
using MauiApp2.Services;


namespace MauiApp2.page;

public partial class DaohangPage : ContentPage
{
    private readonly Dictionary<string, List<string>> menuData = new()
    {
        { "流体物性", new List<string> { "单一物性", "混合气体", "两相流" } },
        { "法兰查询", new List<string> { "法兰参数" } },
        { "管道计算", new List<string> { "管径计算", "压降计算" } },
        { "控制阀", new List<string> { "CV计算", "选型指导" } },
        { "节流装置", new List<string> { "孔板计算", "文丘里管" } },
        { "P/T仪表", new List<string> { "压力校验", "温度补偿" } },
        { "PID", new List<string> { "Pid参数整定", "Pid模拟器" } },
         { "泵类计算", new List<string> { "水泵扬程", "泵功率计算" } },
         { "换热器", new List<string> { "管壳式换热器总传热系数", "换热面积", "出口温度" } },
         { "CMES气体", new List<string> { "CMES气体浓度互算", "泵功率计算" } },
         { "关于", new List<string> { "关于应用" } }
    };

    public DaohangPage()
    {
        InitializeComponent();
    }
    string infor = "";
    private  async void OnPrimaryMenuClicked(object sender, EventArgs e)
    {
        if (sender is Button button)
        {
            string selectedMenu = button.CommandParameter.ToString();
            ModuleTitle.Text = selectedMenu;
            ModuleTitle.IsVisible = true;
            DefaultPrompt.IsVisible = false;
            SecondaryMenuContainer.Children.Clear();

            infor = "Cv、流量计算(IEC60534-8-2)";
            switch (selectedMenu)
            {
                case "流体物性":
                    AddSubMenu(new string[] { "单一物性", "混合气体", "水蒸气物性" });
                    break;
                case "法兰查询":
                    AddSubMenu(new string[] {  "法兰参数", "压力容器壁厚计算", "SIS SIL等级计算" });
                    break;
                case "管道计算":
                    AddSubMenu(new string[] { "管道尺寸参数", "流量计算", "管道流体状态模拟", "压力损失", "管道壁厚" });
                    break;
                case "控制阀":
                    AddSubMenu(new string[] { "Cv 计算","开度计算", infor, "噪音预估", });
                    break;
                case "节流装置":
                    AddSubMenu(new string[] { "孔板流量", "喷嘴计算" });
                    break;
                case "P/T仪表":
                    AddSubMenu(new string[] { "温度传感器", "热电偶模拟器", "热电偶色标", "套管材料推荐", "双法兰液位计", "单法兰液位计", "压力表校验一", "压力表校验二" });
                    break;
                case "泵类计算":
                    AddSubMenu(new string[] { "水泵扬程" ,"泵功率计算" });
                    break;
                case "换热器":
                    AddSubMenu(new string[] { "管壳式换热器总传热系数", "换热面积", "出口温度" });
                    break;
                case "信号与比例":
                     AddSubMenu(new string[] 
                     { "信号与比例" ,"信号To量程" ,"温压补偿", "色环电阻", "电涡流传感器" });
                    //NavigateToPage("信号与比例");
                    break;
                case "PID":
                    AddSubMenu(new string[]
                    { "Pid参数整定", "Pid模拟器"});
                    //NavigateToPage("信号与比例");
                    break;
                case "CMES气体":
                    AddSubMenu(new string[]
                    { "CMES浓度互算", "CMES气体折算", "CMES核算"});
                    break;

                case "关于":
                    AddSubMenu(new string[] { "关于应用" });
                    break;
                default:
                    await DisplayAlert("提示", $"功能 正在开发中", "确定");
                    break;
            }
        }
    }

    private void AddSubMenu(string[] subMenus)
    {
        foreach (var menu in subMenus)
        {
            var btn = new Button
            {
                Text = menu,
                Style = (Style)Application.Current.Resources["MenuButton"]
            };
            btn.Clicked += (s, e) => OnSubMenuClicked(s, e);
            btn.CommandParameter = menu; // 传递菜单名称
            SecondaryMenuContainer.Children.Add(btn);
        }
    }

    private async void OnSubMenuClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button == null || !button.IsEnabled) return; // 防止重复点击

        button.IsEnabled = false; // 禁用按钮，防止多次点击

        string pageName = button.CommandParameter?.ToString(); // 获取菜单名称

        await NavigateToPage(pageName);

        button.IsEnabled = true; // 任务完成后重新启用按钮
    }

    private async Task NavigateToPage(string pageName)
    {
        if (pageName == "单一物性")
            await Navigation.PushAsync(new QueryPage());
        else if (pageName == "混合气体")
            await Navigation.PushAsync(new Page2());
        else if (pageName == "水蒸气物性")
            await Navigation.PushAsync(new SteamPage());
        else if (pageName == "管道尺寸参数")
            await Navigation.PushAsync(new Page3());
        else if (pageName == "法兰参数")
        {
            var page4 = App.ServiceProvider.GetService<Page4>();
            await Navigation.PushAsync(page4);
        }
        else if (pageName == "Cv 计算")
            await Navigation.PushAsync(new CvPage());
        else if (pageName == "开度计算")
            await Navigation.PushAsync(new ValveOpeningPage());
        else if (pageName == "噪音预估")
            await Navigation.PushAsync(new NoisePage());
        else if (pageName == infor)
            await Navigation.PushAsync(new QPage());
        else if (pageName == "温度传感器")
            await Navigation.PushAsync(new RTDPage());
        else if (pageName == "双法兰液位计")
            await Navigation.PushAsync(new TwoFlangePage());
        else if (pageName == "单法兰液位计")
            await Navigation.PushAsync(new OneFlangePage());
        else if (pageName == "热电偶色标")
            await Navigation.PushAsync(new TcSimulationPage());
        else if (pageName == "套管材料推荐")
            await Navigation.PushAsync(new TCProtecterPage());
        else if (pageName == "关于应用")
            await Navigation.PushAsync(new AboutPage());
        else if (pageName == "泵功率计算")
            await Navigation.PushAsync(new PumpPage1());
        else if (pageName == "信号与比例")
            await Navigation.PushAsync(new SignalPage());
        else if (pageName == "换热面积")
            await Navigation.PushAsync(new SO2SimPage());
        else if (pageName == "出口温度")
            await Navigation.PushAsync(new AdvancedExchangerPage());
        else if (pageName == "管壳式换热器总传热系数")
            await Navigation.PushAsync(new TubeShellUPage());
        else if (pageName == "温压补偿")
            await Navigation.PushAsync(new TempPressurePage());//
        else if (pageName == "色环电阻")
            await Navigation.PushAsync(new ResistorPage());//
        else if (pageName == "Pid参数整定")
            await Navigation.PushAsync(new PidPage1());//
        else if (pageName == "Pid模拟器")
            await Navigation.PushAsync(new PidPage2());//
        else if (pageName == "汽包三冲量控制")
            await Navigation.PushAsync(new PidPage3());//
        else if (pageName == "HartTool")
            await Navigation.PushAsync(new HartToolPage());//
        else if (pageName == "电涡流传感器")
            await Navigation.PushAsync(new HelpDocumentPage("dianwoliu.html"));
        else if (pageName == "热电偶模拟器")
            await Navigation.PushAsync(new TempTestPage());
        else if (pageName == "孔板流量")
            await Navigation.PushAsync(new HelpDocumentPage("kongban1.html"));
        else if (pageName == "信号To量程")
            await Navigation.PushAsync(new HelpDocumentPage("xinhao1.html"));
        else if (pageName == "流量计算")
            await Navigation.PushAsync(new HelpDocumentPage("pipeflow.html"));
        else if (pageName == "压力容器壁厚计算")
            await Navigation.PushAsync(new HelpDocumentPage("yalibihou.html"));
        else if (pageName == "管道流体状态模拟")
            await Navigation.PushAsync(new HelpDocumentPage("pipeflowmoni.html"));
        else if (pageName == "SIS SIL等级计算")
            await Navigation.PushAsync(new HelpDocumentPage("sil.html"));
        else if (pageName == "压力表校验一")
            await Navigation.PushAsync(new HelpDocumentPage("pg.html"));
        else if (pageName == "压力表校验二")
            await Navigation.PushAsync(new HelpDocumentPage("pg2.html"));
        else if (pageName == "CMES浓度互算")
            await Navigation.PushAsync(new HelpDocumentPage("cmesgas.html"));
        else if (pageName == "CMES气体折算")
            await Navigation.PushAsync(new HelpDocumentPage("cmesgas2.html"));
        else if (pageName == "CMES核算")
            await Navigation.PushAsync(new HelpDocumentPage("cmesgas3.html"));
        else if (pageName == "管道壁厚")
            await Navigation.PushAsync(new HelpDocumentPage("pipedo.html"));
        else
            await DisplayAlert("提示", $"功能 [{pageName}] 正在开发中", "确定");

    }


}
