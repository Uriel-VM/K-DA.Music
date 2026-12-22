using CommunityToolkit.Maui;
using KÆDA.Music.Services;
using KÆDA.Music.View;
using KÆDA.Music.ViewModels;
using Microsoft.Extensions.Logging;

namespace KÆDA.Music
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif
            builder.Services.AddSingleton<BibliotecaService>();
            builder.Services.AddSingleton<SelectorCarpetaService>();
            builder.Services.AddSingleton<MainViewModel>();

            builder.Services.AddSingleton<ViewPrincipal>();

            return builder.Build();
        }
    }
}
