using CreateInvoiceSystem.Mobile.Services;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components;
using WebServices = CreateInvoiceSystem.Mobile.Frontend.Services;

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
        builder.Services.AddSingleton(sp => new LoginService(sp.GetRequiredService<RawClient>().Client, sp.GetRequiredService<TokenStore>()));

        builder.Services.AddSingleton(sp =>
        {
            var handler = new ApiEndpointHandler(sp.GetRequiredService<ApiEndpoint>()) { InnerHandler = new HttpClientHandler() };
            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(15),
                BaseAddress = new Uri("https://mobile.invalid/")
            };
            return new RawClient(client);
        });
        builder.Services.AddSingleton(sp => new InvoiceService(sp.GetRequiredService<RawClient>().Client, sp.GetRequiredService<TokenStore>(), sp.GetRequiredService<LoginService>()));
        builder.Services.AddSingleton(sp =>
        {
            var raw = sp.GetRequiredService<RawClient>().Client;
            var handler = ActivatorUtilities.CreateInstance<AuthenticatedHandler>(sp);
            handler.InnerHandler = new ApiEndpointHandler(sp.GetRequiredService<ApiEndpoint>()) { InnerHandler = new HttpClientHandler() };
            return new ProtectedClient(new HttpClient(handler) { BaseAddress = raw.BaseAddress, Timeout = raw.Timeout });
        });
        builder.Services.AddSingleton(sp => sp.GetRequiredService<ProtectedClient>().Client);
        builder.Services.AddSingleton<WebServices.IFileDownloadService>(_ =>
            new MobileFileDownloadService(FileSystem.CacheDirectory, (path, contentType) =>
                MainThread.InvokeOnMainThreadAsync(() => Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = Path.GetFileName(path),
                    File = new ShareFile(path, contentType)
                }))));
        builder.Services.AddSingleton(sp => new WebServices.InvoiceService(sp.GetRequiredService<ProtectedClient>().Client, sp.GetRequiredService<WebServices.IFileDownloadService>()));
        builder.Services.AddSingleton(sp => new WebServices.ClientService(sp.GetRequiredService<ProtectedClient>().Client, sp.GetRequiredService<WebServices.IFileDownloadService>()));
        builder.Services.AddSingleton(sp => new WebServices.ProductService(sp.GetRequiredService<ProtectedClient>().Client, sp.GetRequiredService<WebServices.IFileDownloadService>(), sp.GetRequiredService<NavigationManager>()));
        builder.Services.AddSingleton(sp => new WebServices.NbpService(sp.GetRequiredService<RawClient>().Client));
        builder.Services.AddSingleton(sp => new WebServices.KsefService(sp.GetRequiredService<ProtectedClient>().Client, sp.GetRequiredService<WebServices.IFileDownloadService>()));
        builder.Services.AddSingleton<WebServices.IUserAccountDeletion, MobileAccountDeletionService>();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    public sealed record ProtectedClient(HttpClient Client);
    public sealed record RawClient(HttpClient Client);
}