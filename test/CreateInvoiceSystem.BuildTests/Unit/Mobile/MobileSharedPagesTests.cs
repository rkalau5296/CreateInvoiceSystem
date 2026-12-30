extern alias MobileShared;

using System.Net;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Moq;
using WebPages = MobileShared::CreateInvoiceSystem.Frontend.Pages;
using WebServices = MobileShared::CreateInvoiceSystem.Frontend.Services;

namespace CreateInvoiceSystem.BuildTests.Unit.Mobile;

public class MobileSharedPagesTests
{
    [Fact]
    public async Task Invoice_list_retains_mobile_scroll_container()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<NavigationManager, TestNavigation>();
        services.AddSingleton(Mock.Of<IJSRuntime>());
        services.AddSingleton(Mock.Of<WebServices.IFileDownloadService>());
        services.AddSingleton(new HttpClient(new StubHandler()) { BaseAddress = new Uri("https://example.test/") });
        services.AddSingleton<WebServices.InvoiceService>();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        var markup = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<WebPages.Invoices>()).ToHtmlString());

        Assert.Contains("class=\"table-responsive mobile-table-scroll\"", markup);
        Assert.Contains("aria-label=\"Tabela danych\"", markup);
        Assert.Contains("tabindex=\"0\"", markup);
    }

    [Fact]
    public async Task Dashboard_and_settings_render_mobile_shared_data_and_sections()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<NavigationManager, TestNavigation>();
        services.AddSingleton(Mock.Of<IJSRuntime>());
        services.AddSingleton(Mock.Of<WebServices.IFileDownloadService>());
        services.AddSingleton(Mock.Of<WebServices.IUserAccountDeletion>());
        services.AddSingleton(new HttpClient(new StubHandler()) { BaseAddress = new Uri("https://example.test/") });
        services.AddSingleton<WebServices.InvoiceService>();
        services.AddSingleton<WebServices.ClientService>();
        services.AddSingleton<WebServices.ProductService>();
        services.AddSingleton<WebServices.KsefService>();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        var (dashboard, settings) = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var dashboardPage = await renderer.RenderComponentAsync<WebPages.Dashboard>();
            var settingsPage = await renderer.RenderComponentAsync<WebPages.Settings>();
            return (WebUtility.HtmlDecode(dashboardPage.ToHtmlString()), WebUtility.HtmlDecode(settingsPage.ToHtmlString()));
        });

        Assert.Contains("Witaj w systemie, Jan", dashboard);
        Assert.Contains("bg-primary", dashboard);
        Assert.Contains("bg-success", dashboard);
        Assert.Contains("bg-info", dashboard);
        Assert.Contains("bg-warning", dashboard);
        Assert.Contains("Dane profilu i firmy", settings);
        Assert.Contains("Bezpieczeństwo", settings);
        Assert.Contains("Integracja KSeF", settings);
        Assert.Contains("Strefa Niebezpieczna", settings);
        Assert.Contains("Skonfigurowano", settings);
    }

    private sealed class TestNavigation : NavigationManager
    {
        public TestNavigation() => Initialize("https://example.test/", "https://example.test/");
        protected override void NavigateToCore(string uri, bool forceLoad) => throw new NotSupportedException();
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var json = request.RequestUri!.AbsolutePath switch
            {
                "/api/User/me" => """{"data":{"userId":1,"name":"Jan","companyName":"Firma","email":"a@example.test","nip":"1234567890","bankAccountNumber":"PL12345678901234567890123456","address":{"street":"Ulica","number":"1","postalCode":"00-001","city":"Warszawa","country":"Polska"}}}""",
                "/api/Invoice" => """{"data":[],"totalCount":2}""",
                "/api/Client" => """{"data":[],"totalCount":3}""",
                "/api/Product" => """{"data":[],"totalCount":4}""",
                "/api/Ksef/settings" => """{"isConfigured":true}""",
                _ => throw new InvalidOperationException($"Unexpected request: {request.RequestUri}")
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
