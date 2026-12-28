using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CreateInvoiceSystem.Mobile.Models;

namespace CreateInvoiceSystem.Mobile.Services;

public sealed class LoginService(HttpClient httpClient, TokenStore tokenStore)
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public async Task LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureApiConfigured();

        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/login",
            request,
            LoginJsonContext.Default.LoginRequest,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync(
            LoginJsonContext.Default.LoginResponse,
            cancellationToken);

        if (result is null ||
            !result.IsSuccess ||
            string.IsNullOrWhiteSpace(result.Token) ||
            result.RefreshToken == Guid.Empty)
        {
            throw new InvalidDataException("API zwróciło nieprawidłową odpowiedź logowania.");
        }

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            await tokenStore.SaveAsync(result.Token, result.RefreshToken, request.Dto.RememberMe);
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async Task<SessionRestoreResult> RestoreSavedSessionAsync(
        CancellationToken cancellationToken = default)
    {
        EnsureApiConfigured();

        var session = await tokenStore.GetAsync();

        if (session is null || !tokenStore.IsPersistent)
        {
            return SessionRestoreResult.NoSavedSession;
        }

        return await RefreshAsync(session, cancellationToken);
    }

    public async Task<SessionRestoreResult> RefreshAsync(
        SessionTokens previousSession,
        CancellationToken cancellationToken = default)
    {
        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            var session = await tokenStore.GetAsync();
            if (session is null)
                return SessionRestoreResult.Expired;

            if (session.ClientSessionId != previousSession.ClientSessionId)
                return SessionRestoreResult.SessionChanged;

            if (session.RefreshToken != previousSession.RefreshToken)
                return SessionRestoreResult.Restored;

            using var response = await httpClient.PostAsJsonAsync(
                "api/User/refresh",
                session.RefreshToken,
                LoginJsonContext.Default.Guid,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                tokenStore.Clear();
                return SessionRestoreResult.Expired;
            }

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync(
                LoginJsonContext.Default.RefreshResponse,
                cancellationToken);

            if (result is null ||
                string.IsNullOrWhiteSpace(result.AccessToken) ||
                result.RefreshToken == Guid.Empty)
            {
                throw new InvalidDataException("API zwróciło nieprawidłową odpowiedź odświeżenia sesji.");
            }

            await tokenStore.SaveAsync(
                result.AccessToken,
                result.RefreshToken,
                tokenStore.IsPersistent,
                session.ClientSessionId);

            return SessionRestoreResult.Restored;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async Task<bool> ClearSessionAsync(SessionTokens? expectedSession = null)
    {
        await _refreshLock.WaitAsync();
        try
        {
            var current = await tokenStore.GetAsync();
            if (expectedSession is not null &&
                (current?.ClientSessionId != expectedSession.ClientSessionId ||
                 current.RefreshToken != expectedSession.RefreshToken))
                return false;
            tokenStore.Clear();
            return true;
        }
        finally { _refreshLock.Release(); }
    }

    public async Task ClearDeletedAccountSessionAsync(Guid clientSessionId)
    {
        await _refreshLock.WaitAsync();
        try
        {
            var current = await tokenStore.GetAsync();
            if (current?.ClientSessionId == clientSessionId)
                tokenStore.Clear();
        }
        finally { _refreshLock.Release(); }
    }

    private void EnsureApiConfigured()
    {
        if (httpClient.BaseAddress is null)
        {
            throw new InvalidOperationException(
                "Adres API nie jest skonfigurowany dla tej platformy.");
        }
    }
}

public enum SessionRestoreResult
{
    NoSavedSession,
    Restored,
    Expired,
    SessionChanged
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(LoginResponse))]
[JsonSerializable(typeof(RefreshResponse))]
[JsonSerializable(typeof(Guid))]
internal partial class LoginJsonContext : JsonSerializerContext;