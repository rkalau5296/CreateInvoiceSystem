extern alias MobileShared;

using System.Net;
using System.Text;
using CreateInvoiceSystem.Mobile.Services;
using Microsoft.Maui.Storage;
using NbpService = MobileShared::CreateInvoiceSystem.Frontend.Services.NbpService;

namespace CreateInvoiceSystem.BuildTests.Unit.Mobile;

[Collection("Mobile session")]
public class NbpServiceTests
{
    [Theory]
    [InlineData(false, "/CurrencyRates/A")]
    [InlineData(true, "/CurrencyRates/A/USD")]
    public async Task Mobile_nbp_service_uses_configured_api_and_deserializes_rates(bool singleCurrency, string expectedPath)
    {
        Preferences.Default.Set("api_base_url", "https://example.test/");
        try
        {
            Uri? requested = null;
            var json = singleCurrency
                ? """{"data":{"table":"A","code":"USD","rates":[{"mid":4.25}]}}"""
                : """{"data":[{"table":"A","rates":[{"code":"USD","mid":4.25}]}]}""";
            using var client = new HttpClient(new ApiEndpointHandler(new ApiEndpoint(isAndroid: true))
            {
                InnerHandler = new StubHandler(request =>
                {
                    requested = request.RequestUri;
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(json, Encoding.UTF8, "application/json")
                    };
                })
            }) { BaseAddress = new Uri("https://mobile.invalid/") };
            var service = new NbpService(client);

            var table = singleCurrency
                ? await service.GetSpecificCurrencyRateAsync("A", "usd")
                : await service.GetCurrentTableAsync("A");

            Assert.Equal(new Uri("https://example.test" + expectedPath), requested);
            Assert.NotNull(table);
            Assert.Equal("A", table.Table);
            Assert.Equal(4.25, Assert.Single(table.Rates!).Mid);
        }
        finally
        {
            Preferences.Default.Remove("api_base_url");
        }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
