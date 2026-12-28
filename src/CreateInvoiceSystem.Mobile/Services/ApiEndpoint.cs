namespace CreateInvoiceSystem.Mobile.Services;

public sealed class ApiEndpoint
{
    private const string Key = "api_base_url";
    private const string AndroidDefault = "https://createinvoicesystem-backend-rkalau-a4d8e0e9a0hgftc6.polandcentral-01.azurewebsites.net/";
    public Uri? Address { get; private set; }

    public ApiEndpoint() : this(
#if ANDROID
        true
#else
        false
#endif
    )
    {
    }

    internal ApiEndpoint(bool isAndroid)
    {
        var saved = Preferences.Default.Get(Key, "");
        if (string.IsNullOrWhiteSpace(saved))
        {
            if (isAndroid) Address = Parse(AndroidDefault);
            return;
        }

        Address = Parse(saved);
        if (isAndroid && Address.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            Set(AndroidDefault);
    }

    public bool Set(string value)
    {
        var next = Parse(value);
        var changed = Address != next;
        Preferences.Default.Set(Key, next.AbsoluteUri);
        Address = next;
        return changed;
    }

    private static Uri Parse(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new ArgumentException("Podaj poprawny adres HTTPS API bez danych logowania, parametrów i fragmentu.");

        return new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
    }
}

public sealed class ApiEndpointHandler(ApiEndpoint endpoint) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var address = endpoint.Address ?? throw new InvalidOperationException("Adres API nie jest skonfigurowany w aplikacji.");
        var path = request.RequestUri?.PathAndQuery.TrimStart('/')
            ?? throw new InvalidOperationException("Brak adresu żądania.");
        request.RequestUri = new Uri(address, path);
        return base.SendAsync(request, cancellationToken);
    }
}
