extern alias MobileShared;

using System.Net;
using CreateInvoiceSystem.Mobile.Services;
using ApiException = MobileShared::CreateInvoiceSystem.Frontend.Services.ApiException;

namespace CreateInvoiceSystem.BuildTests.Unit.Mobile;

[Collection("Mobile session")]
public class MobileAccountDeletionServiceTests
{
    [Fact]
    public async Task Successful_deletion_clears_the_account_session_even_after_token_rotation()
    {
        var store = new TokenStore();
        await store.SaveAsync("old", Guid.NewGuid(), true);
        var session = (await store.GetAsync())!;
        using var client = CreateClient(async request =>
        {
            Assert.Equal(HttpMethod.Delete, request.Method);
            Assert.Equal("/api/User/42", request.RequestUri!.AbsolutePath);
            await store.SaveAsync("rotated", Guid.NewGuid(), true, session.ClientSessionId);
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        });
        var service = new MobileAccountDeletionService(client, store, new LoginService(client, store));

        await service.DeleteUserAccountAsync(42);

        Assert.Null(await store.GetAsync());
        Assert.Null(await new TokenStore().GetAsync());
    }

    [Fact]
    public async Task Failed_deletion_keeps_the_session()
    {
        var store = new TokenStore();
        await store.SaveAsync("old", Guid.NewGuid(), true);
        using var client = CreateClient(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));
        var service = new MobileAccountDeletionService(client, store, new LoginService(client, store));

        await Assert.ThrowsAsync<ApiException>(() => service.DeleteUserAccountAsync(42));

        Assert.Equal("old", (await store.GetAsync())!.AccessToken);
        store.Clear();
    }

    [Fact]
    public async Task Deletion_does_not_clear_a_new_login_started_during_the_request()
    {
        var store = new TokenStore();
        await store.SaveAsync("old", Guid.NewGuid(), true);
        using var client = CreateClient(async _ =>
        {
            await store.SaveAsync("new", Guid.NewGuid(), true);
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        });
        var service = new MobileAccountDeletionService(client, store, new LoginService(client, store));

        await service.DeleteUserAccountAsync(42);

        Assert.Equal("new", (await store.GetAsync())!.AccessToken);
        store.Clear();
    }

    private static HttpClient CreateClient(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) =>
        new(new StubHandler(send)) { BaseAddress = new Uri("https://example.test/") };

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
