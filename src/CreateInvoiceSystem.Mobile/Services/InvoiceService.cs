using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CreateInvoiceSystem.Mobile.Models;

namespace CreateInvoiceSystem.Mobile.Services;

public sealed class InvoiceService(HttpClient httpClient, TokenStore tokenStore, LoginService loginService)
{
    public async Task<InvoiceListResponse> GetFirstPageAsync(
        CancellationToken cancellationToken = default)
        => await GetPageAsync(1, null, cancellationToken);

    public async Task<InvoiceListResponse> GetPageAsync(
        int page, string? search, CancellationToken cancellationToken = default)
    {
        if (httpClient.BaseAddress is null)
        {
            throw new InvalidOperationException(
                "Adres API nie jest skonfigurowany dla tej platformy.");
        }

        var session = await tokenStore.GetAsync();

        if (session is null)
        {
            throw new InvalidOperationException("Brak aktywnej sesji.");
        }

        var url = $"api/Invoice?pageNumber={page}&pageSize=10&searchTerm={Uri.EscapeDataString(search ?? "")}";
        using var firstResponse = await SendAsync(url, session.AccessToken, cancellationToken);
        if (firstResponse.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            var refresh = await loginService.RefreshAsync(session, cancellationToken);
            if (refresh == SessionRestoreResult.SessionChanged)
                throw new OperationCanceledException("Sesja została zmieniona.");
            if (refresh != SessionRestoreResult.Restored)
                throw new HttpRequestException("Sesja wygasła.", null, System.Net.HttpStatusCode.Unauthorized);

            session = await tokenStore.GetAsync()
                ?? throw new InvalidOperationException("Brak aktywnej sesji.");
            using var retry = await SendAsync(url, session.AccessToken, cancellationToken);
            return await ReadResponseAsync(retry, cancellationToken);
        }

        return await ReadResponseAsync(firstResponse, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(string url, string accessToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await httpClient.SendAsync(request, cancellationToken);
    }

    private static async Task<InvoiceListResponse> ReadResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync(
            InvoiceJsonContext.Default.InvoiceListResponse,
            cancellationToken);

        if (result is null || result.Data is null || result.TotalCount < 0)
        {
            throw new InvalidDataException("API zwróciło nieprawidłową listę faktur.");
        }

        return result;
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(InvoiceListResponse))]
internal partial class InvoiceJsonContext : JsonSerializerContext;