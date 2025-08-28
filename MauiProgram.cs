using MauiApp2.page;
using MauiApp2.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using Microsoft.Maui.Controls.Hosting;
using Microcharts.Maui;
using SkiaSharp.Views.Maui.Controls.Hosting;
using LiveChartsCore.SkiaSharpView.Maui;



namespace MauiApp2
{
    public static class MauiProgram
    {


        public static MauiApp CreateMauiApp()
        {

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                })
                .UseSkiaSharp() // 注册 SkiaSharp 控件，包括 SKCanvasView
                 .UseLiveCharts(); // LiveCharts 初始化
            // .UseMauiMaterial();
            builder.Services.AddSingleton<FlangeRepository>();
            builder.Services.AddSingleton<IFlangeRepository, FlangeRepository>();
            builder.Services.AddTransient<Page4>(); 
             




#if DEBUG
            builder.Logging.AddDebug();
#endif
            return builder.Build();

          
        }

    }
}
