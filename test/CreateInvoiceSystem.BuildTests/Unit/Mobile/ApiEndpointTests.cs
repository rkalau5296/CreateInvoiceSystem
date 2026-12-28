using CreateInvoiceSystem.Mobile.Services;
using Microsoft.Maui.Storage;

namespace CreateInvoiceSystem.BuildTests.Unit.Mobile;

[Collection("Mobile session")]
public class ApiEndpointTests
{
    [Fact]
    public void Previously_configured_endpoint_is_retained()
    {
        Preferences.Default.Set("api_base_url", "https://example.test/api/");
        try
        {
            Assert.Equal(new Uri("https://example.test/api/"), new ApiEndpoint().Address);
        }
        finally
        {
            Preferences.Default.Remove("api_base_url");
        }
    }

    [Fact]
    public async Task Missing_endpoint_reports_configuration_error()
    {
        Preferences.Default.Remove("api_base_url");
        var endpoint = new ApiEndpoint();
        using var handler = new ApiEndpointHandler(endpoint) { InnerHandler = new HttpClientHandler() };
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://mobile.invalid/") };

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.GetAsync("api/Invoice", TestContext.Current.CancellationToken));

        Assert.Null(endpoint.Address);
        Assert.Equal("Adres API nie jest skonfigurowany w aplikacji.", error.Message);
    }
}
