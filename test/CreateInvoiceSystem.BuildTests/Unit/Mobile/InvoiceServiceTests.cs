using System.Net;
using System.Text;
using CreateInvoiceSystem.Mobile.Services;

namespace CreateInvoiceSystem.BuildTests.Unit.Mobile;

[Collection("Mobile session")]
public class InvoiceServiceTests
{
    [Fact]
    public async Task Unauthorized_invoice_request_refreshes_and_retries_with_new_token()
    {
        var refreshToken = Guid.NewGuid();
        var newRefreshToken = Guid.NewGuid();
        var store = new TokenStore();
        await store.SaveAsync("old", refreshToken, false);
        var calls = new List<(string Path, string? Token)>();
        var handler = new StubHandler(request =>
        {
            calls.Add((request.RequestUri!.PathAndQuery, request.Headers.Authorization?.Parameter));
            if (request.RequestUri.AbsolutePath == "/api/User/refresh")
                return Json(HttpStatusCode.OK, $$"""{"accessToken":"new","refreshToken":"{{newRefreshToken}}"}""");
            return request.Headers.Authorization?.Parameter == "old"
                ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
                : Json(HttpStatusCode.OK, """{"data":[],"totalCount":0}""");
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        var service = new InvoiceService(http, store, new LoginService(http, store));

        var result = await service.GetPageAsync(2, "A&B", TestContext.Current.CancellationToken);

        Assert.Empty(result.Data);
        Assert.Equal(3, calls.Count);
        Assert.Equal("/api/Invoice?pageNumber=2&pageSize=10&searchTerm=A%26B", calls[0].Path);
        Assert.Equal("old", calls[0].Token);
        Assert.Equal("/api/User/refresh", calls[1].Path);
        Assert.Null(calls[1].Token);
        Assert.Equal("new", calls[2].Token);
        Assert.Equal(newRefreshToken, (await store.GetAsync())!.RefreshToken);
        Assert.False(store.IsPersistent);
    }

    [Fact]
    public async Task Expired_refresh_clears_session_and_does_not_retry_invoice_request()
    {
        var store = new TokenStore();
        await store.SaveAsync("old", Guid.NewGuid(), true);
        var count = 0;
        using var http = new HttpClient(new StubHandler(_ =>
        {
            count++;
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        })) { BaseAddress = new Uri("https://example.test/") };
        var service = new InvoiceService(http, store, new LoginService(http, store));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => service.GetPageAsync(1, null, TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
        Assert.Null(await store.GetAsync());
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task Concurrent_refreshes_use_rotated_refresh_token_even_when_access_token_is_unchanged()
    {
        var store = new TokenStore();
        await store.SaveAsync("same", Guid.NewGuid(), true);
        var previous = (await store.GetAsync())!;
        var count = 0;
        using var http = new HttpClient(new StubHandler(_ =>
        {
            Interlocked.Increment(ref count);
            return Json(HttpStatusCode.OK, $$"""{"accessToken":"same","refreshToken":"{{Guid.NewGuid()}}"}""");
        })) { BaseAddress = new Uri("https://example.test/") };
        var login = new LoginService(http, store);

        var results = await Task.WhenAll(
            login.RefreshAsync(previous, TestContext.Current.CancellationToken),
            login.RefreshAsync(previous, TestContext.Current.CancellationToken));

        Assert.All(results, result => Assert.Equal(SessionRestoreResult.Restored, result));
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Old_request_cannot_refresh_or_clear_a_new_login()
    {
        var store = new TokenStore();
        await store.SaveAsync("first", Guid.NewGuid(), true);
        var oldSession = (await store.GetAsync())!;
        await store.SaveAsync("second", Guid.NewGuid(), true);
        using var http = new HttpClient(new StubHandler(_ => throw new InvalidOperationException("Unexpected request")))
        { BaseAddress = new Uri("https://example.test/") };
        var login = new LoginService(http, store);

        Assert.Equal(SessionRestoreResult.SessionChanged, await login.RefreshAsync(oldSession, TestContext.Current.CancellationToken));
        Assert.False(await login.ClearSessionAsync(oldSession));
        Assert.Equal("second", (await store.GetAsync())!.AccessToken);
    }

    [Fact]
    public async Task Existing_saved_sessions_acquire_a_stable_local_identity()
    {
        var refresh = Guid.NewGuid();
        await Microsoft.Maui.Storage.SecureStorage.Default.SetAsync("auth_session",
            $$"""{"AccessToken":"old","RefreshToken":"{{refresh}}"}""");
        var store = new TokenStore();
        var session = (await store.GetAsync())!;
        Assert.NotEqual(Guid.Empty, session.ClientSessionId);
        var next = Guid.NewGuid();
        await store.SaveAsync("new", next, true, session.ClientSessionId);
        var restored = (await new TokenStore().GetAsync())!;
        Assert.Equal(session.ClientSessionId, restored.ClientSessionId);
        Assert.Equal(next, restored.RefreshToken);
        store.Clear();
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
