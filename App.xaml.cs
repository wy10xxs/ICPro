using MauiApp2.page;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace MauiApp2
{
    public partial class App : Application
    {
        /// <summary>
     /// 全局 ServiceProvider，页面里可通过 App.ServiceProvider 获取服务,这样页面4才能获取查询到的数据
     /// </summary>
        public static IServiceProvider ServiceProvider { get; private set; }

        

        public App(IServiceProvider services)
        {
            InitializeComponent();
          
            Routing.RegisterRoute(nameof(DaohangPage), typeof(DaohangPage));
            Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
            Routing.RegisterRoute(nameof(AboutPage), typeof(AboutPage));
            ServiceProvider = services;
           

        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
        


     }
}