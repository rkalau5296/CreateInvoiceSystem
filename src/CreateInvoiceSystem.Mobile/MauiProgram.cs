using CreateInvoiceSystem.Mobile.Services;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components;
using WebServices = CreateInvoiceSystem.Frontend.Services;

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
        builder.Services.AddSingleton<ApiEndpoint>();
        builder.Services.AddSingleton<LoginService>();

        builder.Services.AddSingleton(sp =>
        {
            var handler = new ApiEndpointHandler(sp.GetRequiredService<ApiEndpoint>()) { InnerHandler = new HttpClientHandler() };
            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(15),
                BaseAddress = new Uri("https://mobile.invalid/")
            };
            return client;
        });
        builder.Services.AddSingleton<InvoiceService>();
        builder.Services.AddSingleton(sp =>
        {
            var raw = sp.GetRequiredService<HttpClient>();
            var handler = ActivatorUtilities.CreateInstance<AuthenticatedHandler>(sp);
            handler.InnerHandler = new ApiEndpointHandler(sp.GetRequiredService<ApiEndpoint>()) { InnerHandler = new HttpClientHandler() };
            return new ProtectedClient(new HttpClient(handler) { BaseAddress = raw.BaseAddress, Timeout = raw.Timeout });
        });
        builder.Services.AddSingleton(sp => new WebServices.InvoiceService(sp.GetRequiredService<ProtectedClient>().Client, sp.GetRequiredService<IJSRuntime>()));
        builder.Services.AddSingleton(sp => new WebServices.ClientService(sp.GetRequiredService<ProtectedClient>().Client, sp.GetRequiredService<IJSRuntime>()));
        builder.Services.AddSingleton(sp => new WebServices.ProductService(sp.GetRequiredService<ProtectedClient>().Client, sp.GetRequiredService<IJSRuntime>(), sp.GetRequiredService<NavigationManager>()));
        builder.Services.AddSingleton(sp => new WebServices.KsefService(sp.GetRequiredService<ProtectedClient>().Client, sp.GetRequiredService<IJSRuntime>()));
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    public sealed record ProtectedClient(HttpClient Client);
}