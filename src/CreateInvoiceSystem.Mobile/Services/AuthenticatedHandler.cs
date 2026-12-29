using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components;

namespace CreateInvoiceSystem.Mobile.Services;

public sealed class AuthenticatedHandler(TokenStore store, LoginService login, NavigationManager navigation) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var session = await store.GetAsync();
        if (session is null)
            throw new HttpRequestException("Brak aktywnej sesji.", null, HttpStatusCode.Unauthorized);

        using var retry = await CopyAsync(request, cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return response;

        response.Dispose();
        var refresh = await login.RefreshAsync(session, cancellationToken);
        if (refresh != SessionRestoreResult.Restored)
        {
            if (refresh == SessionRestoreResult.Expired)
                MainThread.BeginInvokeOnMainThread(() => navigation.NavigateTo("/", forceLoad: true));
            throw new HttpRequestException("Sesja wygasła. Zaloguj się ponownie.", null, HttpStatusCode.Unauthorized);
        }

        var updated = await store.GetAsync()
            ?? throw new HttpRequestException("Brak aktywnej sesji.", null, HttpStatusCode.Unauthorized);
        if (updated.ClientSessionId != session.ClientSessionId)
            throw new HttpRequestException("Sesja została zmieniona.", null, HttpStatusCode.Unauthorized);
        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", updated.AccessToken);
        var retriedResponse = await base.SendAsync(retry, cancellationToken);
        if (retriedResponse.StatusCode == HttpStatusCode.Unauthorized)
        {
            if (await login.ClearSessionAsync(updated))
                MainThread.BeginInvokeOnMainThread(() => navigation.NavigateTo("/", forceLoad: true));
        }
        return retriedResponse;
    }

    private static async Task<HttpRequestMessage> CopyAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var copy = new HttpRequestMessage(request.Method, request.RequestUri) { Version = request.Version, VersionPolicy = request.VersionPolicy };
        foreach (var header in request.Headers)
            copy.Headers.TryAddWithoutValidation(header.Key, header.Value);
        if (request.Content is not null)
        {
            copy.Content = new ByteArrayContent(await request.Content.ReadAsByteArrayAsync(cancellationToken));
            foreach (var header in request.Content.Headers)
                copy.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        return copy;
    }
}
