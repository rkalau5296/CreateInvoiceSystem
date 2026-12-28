using CreateInvoiceSystem.Mobile.Services;
using Microsoft.Extensions.Logging;

namespace CreateInvoiceSystem.Mobile;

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
            });

        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddSingleton<TokenStore>();
        builder.Services.AddSingleton<LoginService>();

        builder.Services.AddSingleton(_ =>
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };

#if DEBUG && ANDROID
            client.BaseAddress = new Uri("https://localhost:7168/");
#endif

            return client;
        });
        builder.Services.AddSingleton<InvoiceService>();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}