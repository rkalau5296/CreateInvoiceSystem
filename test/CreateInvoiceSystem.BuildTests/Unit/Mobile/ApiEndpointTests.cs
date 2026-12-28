using CreateInvoiceSystem.Mobile.Services;
using Microsoft.Maui.Storage;

namespace CreateInvoiceSystem.BuildTests.Unit.Mobile;

[Collection("Mobile session")]
public class ApiEndpointTests
{
    private const string Key = "api_base_url";
    private const string AzureAddress = "https://createinvoicesystem-backend-rkalau-a4d8e0e9a0hgftc6.polandcentral-01.azurewebsites.net/";

    [Fact]
    public void Android_without_saved_endpoint_uses_azure()
    {
        Preferences.Default.Remove(Key);

        Assert.Equal(new Uri(AzureAddress), new ApiEndpoint(isAndroid: true).Address);
    }

    [Theory]
    [InlineData("https://localhost:7168/")]
    [InlineData("https://LOCALHOST:443/api")]
    public void Android_migrates_saved_localhost_endpoint(string saved)
    {
        Preferences.Default.Set(Key, saved);
        try
        {
            Assert.Equal(new Uri(AzureAddress), new ApiEndpoint(isAndroid: true).Address);
            Assert.Equal(AzureAddress, Preferences.Default.Get(Key, ""));
            Assert.Equal(new Uri(AzureAddress), new ApiEndpoint(isAndroid: true).Address);
        }
        finally
        {
            Preferences.Default.Remove(Key);
        }
    }

    [Fact]
    public void Android_retains_other_saved_endpoints()
    {
        Preferences.Default.Set(Key, "https://example.test/api/");
        try
        {
            Assert.Equal(new Uri("https://example.test/api/"), new ApiEndpoint(isAndroid: true).Address);
            Assert.Equal("https://example.test/api/", Preferences.Default.Get(Key, ""));
        }
        finally
        {
            Preferences.Default.Remove(Key);
        }
    }

    [Fact]
    public void Non_android_retains_saved_localhost_endpoint()
    {
        Preferences.Default.Set(Key, "https://localhost:7168/");
        try
        {
            Assert.Equal(new Uri("https://localhost:7168/"), new ApiEndpoint(isAndroid: false).Address);
            Assert.Equal("https://localhost:7168/", Preferences.Default.Get(Key, ""));
        }
        finally
        {
            Preferences.Default.Remove(Key);
        }
    }

    [Fact]
    public void Android_does_not_hide_invalid_saved_endpoint()
    {
        Preferences.Default.Set(Key, "http://localhost:7168/");
        try
        {
            Assert.Throws<ArgumentException>(() => new ApiEndpoint(isAndroid: true));
        }
        finally
        {
            Preferences.Default.Remove(Key);
        }
    }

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
