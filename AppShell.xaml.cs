using MauiApp2.page;

namespace MauiApp2
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(nameof(QueryPage), typeof(QueryPage));
            Routing.RegisterRoute(nameof(Page2), typeof(Page2));
            Routing.RegisterRoute(nameof(Page3), typeof(Page3));
            Routing.RegisterRoute(nameof(Page4), typeof(Page4));
            Routing.RegisterRoute(nameof(SteamPage), typeof(SteamPage));
            Routing.RegisterRoute(nameof(Page1), typeof(Page1));
            Routing.RegisterRoute(nameof(CvPage), typeof(CvPage));
            Routing.RegisterRoute(nameof(ValveOpeningPage), typeof(ValveOpeningPage));
            Routing.RegisterRoute(nameof(NoisePage), typeof(NoisePage));
            Routing.RegisterRoute(nameof(QPage), typeof(QPage));
            Routing.RegisterRoute(nameof(RTDPage), typeof(RTDPage));//
            Routing.RegisterRoute(nameof(TwoFlangePage), typeof(TwoFlangePage));//
            Routing.RegisterRoute(nameof(OneFlangePage), typeof(OneFlangePage));//
            Routing.RegisterRoute(nameof(TcSimulationPage), typeof(TcSimulationPage));//
            Routing.RegisterRoute(nameof(TCProtecterPage), typeof(TCProtecterPage));
            Routing.RegisterRoute(nameof(PumpPage1), typeof(PumpPage1));
            Routing.RegisterRoute(nameof(SignalPage), typeof(SignalPage));
            Routing.RegisterRoute(nameof(SO2SimPage), typeof(SO2SimPage));//
            Routing.RegisterRoute(nameof(AdvancedExchangerPage), typeof(AdvancedExchangerPage));//AdvancedExchangerPage//
            Routing.RegisterRoute(nameof(TubeShellUPage), typeof(TubeShellUPage));
            Routing.RegisterRoute(nameof(TempPressurePage), typeof(TempPressurePage));//
            Routing.RegisterRoute(nameof(ResistorPage), typeof(ResistorPage));
            Routing.RegisterRoute(nameof(PidPage1), typeof(PidPage1));
            Routing.RegisterRoute(nameof(PidPage2), typeof(PidPage2));
            Routing.RegisterRoute(nameof(PidPage3), typeof(PidPage3));
            Routing.RegisterRoute(nameof(HartToolPage), typeof(HartToolPage));
            Routing.RegisterRoute(nameof(TempTestPage), typeof(TempTestPage));
        }

    }
}
