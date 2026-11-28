using Library_mobile;
using Library_mobile.Services;
using Library_mobile.ViewModels;
using Library_mobile.Views;

namespace Library_Mobile;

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
            });

        builder.Services.AddSingleton<HttpClient>();
        builder.Services.AddSingleton<ApiService>();

        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<Library_mobile.Views.LoginPage>();

        builder.Services.AddTransient<HistoryViewModel>();
        builder.Services.AddTransient<HistoryPage>();

        return builder.Build();
    }
}