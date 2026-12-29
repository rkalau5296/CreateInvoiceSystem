using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Maui.Storage;

namespace CreateInvoiceSystem.Mobile.Services;

public sealed class TokenStore
{
    private const string StorageKey = "auth_session";

    private SessionTokens? _session;
    private bool _loaded;

    public bool IsPersistent { get; private set; }

    public async Task SaveAsync(string accessToken, Guid refreshToken, bool rememberMe, Guid? clientSessionId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        if (refreshToken == Guid.Empty)
        {
            throw new ArgumentException("Refresh token jest pusty.", nameof(refreshToken));
        }

        var session = new SessionTokens(accessToken, refreshToken,
            clientSessionId is null || clientSessionId == Guid.Empty ? Guid.NewGuid() : clientSessionId.Value);

        if (rememberMe)
        {
            var json = JsonSerializer.Serialize(session, SessionJsonContext.Default.SessionTokens);
            await SecureStorage.Default.SetAsync(StorageKey, json);
        }
        else
        {
            SecureStorage.Default.Remove(StorageKey);
        }

        _session = session;
        _loaded = true;
        IsPersistent = rememberMe;
    }

    public async Task<SessionTokens?> GetAsync()
    {
        if (_loaded)
        {
            return _session;
        }

        var json = await SecureStorage.Default.GetAsync(StorageKey);

        if (!string.IsNullOrEmpty(json))
        {
            var session = JsonSerializer.Deserialize(json, SessionJsonContext.Default.SessionTokens);

            if (session is null ||
                string.IsNullOrWhiteSpace(session.AccessToken) ||
                session.RefreshToken == Guid.Empty)
            {
                throw new JsonException("Zapisana sesja jest nieprawidłowa.");
            }

            _session = session.ClientSessionId == Guid.Empty
                ? session with { ClientSessionId = Guid.NewGuid() }
                : session;
            IsPersistent = true;
        }

        _loaded = true;
        return _session;
    }

    public void Clear()
    {
        SecureStorage.Default.Remove(StorageKey);
        _session = null;
        _loaded = true;
        IsPersistent = false;
    }
}

public sealed record SessionTokens(string AccessToken, Guid RefreshToken, Guid ClientSessionId);

[JsonSerializable(typeof(SessionTokens))]
internal partial class SessionJsonContext : JsonSerializerContext;