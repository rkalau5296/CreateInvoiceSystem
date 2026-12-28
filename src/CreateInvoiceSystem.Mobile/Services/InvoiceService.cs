using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CreateInvoiceSystem.Mobile.Models;

namespace CreateInvoiceSystem.Mobile.Services;

public sealed class InvoiceService(HttpClient httpClient, TokenStore tokenStore)
{
    public async Task<InvoiceListResponse> GetFirstPageAsync(
        CancellationToken cancellationToken = default)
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

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/Invoice?pageNumber=1&pageSize=10");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", session.AccessToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);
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