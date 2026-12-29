using System.Net;
using System.Text;
using CreateInvoiceSystem.Mobile.Services;
using Microsoft.AspNetCore.Components;

namespace CreateInvoiceSystem.BuildTests.Unit.Mobile;

[Collection("Mobile session")]
public class AuthenticatedHandlerTests
{
    [Fact]
    public async Task Expired_session_forces_reload_of_dashboard_to_show_login()
    {
        var store = new TokenStore();
        await store.SaveAsync("old", Guid.NewGuid(), true);
        using var auth = new HttpClient(new CallbackHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized))))
        { BaseAddress = new Uri("https://example.test/") };
        var navigation = new TestNavigation();
        using var client = new HttpClient(new AuthenticatedHandler(store, new LoginService(auth, store), navigation)
        {
            InnerHandler = new CallbackHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)))
        }) { BaseAddress = new Uri("https://example.test/") };

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("api/User/me", TestContext.Current.CancellationToken));

        Assert.Null(await store.GetAsync());
        Assert.Equal("/", navigation.Target);
        Assert.True(navigation.ForceLoad);
    }

    [Fact]
    public async Task Retried_post_preserves_body_and_uses_refreshed_bearer_token()
    {
        var ct = TestContext.Current.CancellationToken;
        var store = new TokenStore();
        await store.SaveAsync("old", Guid.NewGuid(), true);
        using var auth = new HttpClient(new CallbackHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent($$"""{"accessToken":"new","refreshToken":"{{Guid.NewGuid()}}"}""", Encoding.UTF8, "application/json")
        }))) { BaseAddress = new Uri("https://example.test/") };
        var calls = new List<(string? Token, string Body)>();
        var handler = new AuthenticatedHandler(store, new LoginService(auth, store), new TestNavigation())
        {
            InnerHandler = new CallbackHandler(async request =>
            {
                calls.Add((request.Headers.Authorization?.Parameter, await request.Content!.ReadAsStringAsync(ct)));
                return new HttpResponseMessage(calls.Count == 1 ? HttpStatusCode.Unauthorized : HttpStatusCode.NoContent);
            })
        };
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        using var response = await client.PostAsync("api/Invoice/create", new StringContent("{\"title\":\"test\"}", Encoding.UTF8, "application/json"), ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(2, calls.Count);
        Assert.Equal("old", calls[0].Token);
        Assert.Equal("new", calls[1].Token);
        Assert.All(calls, call => Assert.Equal("{\"title\":\"test\"}", call.Body));
    }

    private sealed class CallbackHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }

    private sealed class TestNavigation : NavigationManager
    {
        public TestNavigation() => Initialize("https://example.test/", "https://example.test/");
        public string? Target { get; private set; }
        public bool ForceLoad { get; private set; }
        protected override void NavigateToCore(string uri, bool forceLoad) { Target = uri; ForceLoad = forceLoad; }
    }
}
