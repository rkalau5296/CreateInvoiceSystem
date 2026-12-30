using CreateInvoiceSystem.Mobile.Frontend.Models;
using Microsoft.AspNetCore.WebUtilities;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CreateInvoiceSystem.Mobile.Frontend.Services
{
    public class InvoiceService
    {
        private readonly HttpClient _http;
        private readonly IFileDownloadService _downloads;

        public InvoiceService(HttpClient http, IFileDownloadService downloads)
        {
            _http = http;
            _downloads = downloads;
        }

        public async Task<GetInvoicesResponse> GetInvoicesAsync(int pageNumber, int pageSize, string? searchTerm = null)
        {
            var query = new Dictionary<string, string?>
            {
                ["pageNumber"] = pageNumber.ToString(),
                ["pageSize"] = pageSize.ToString(),
                ["searchTerm"] = searchTerm
            };

            var url = QueryHelpers.AddQueryString("api/Invoice", query);
            var response = await _http.GetFromJsonAsync(url, FrontendJsonContext.Default.GetInvoicesResponse);

            return response ?? new GetInvoicesResponse();
        }

        public async Task<InvoiceDto?> SaveInvoiceAsync(InvoiceDto invoice)
        {
            var response = await _http.PostAsJsonAsync("api/Invoice/create", invoice, FrontendJsonContext.Default.InvoiceDto);
            await response.EnsureSuccessOrThrowApiExceptionAsync();

            var result = await response.Content.ReadFromJsonAsync(FrontendJsonContext.Default.GetInvoiceResponse);
            return result?.Data;
        }

        public async Task UpdateInvoiceAsync(InvoiceDto invoice)
        {
            var response = await _http.PutAsJsonAsync($"api/Invoice/update/{invoice.InvoiceId}", invoice, FrontendJsonContext.Default.InvoiceDto);
            await response.EnsureSuccessOrThrowApiExceptionAsync();
        }

        public async Task<InvoiceDto?> CloneInvoiceAsync(int invoiceId)
        {
            var response = await _http.PostAsync($"api/Invoice/{invoiceId}/clone", content: null);
            await response.EnsureSuccessOrThrowApiExceptionAsync();

            var result = await response.Content.ReadFromJsonAsync(FrontendJsonContext.Default.GetInvoiceResponse);
            return result?.Data;
        }

        public async Task DeleteInvoiceAsync(int invoiceId)
        {
            var response = await _http.DeleteAsync($"api/Invoice/{invoiceId}");
            await response.EnsureSuccessOrThrowApiExceptionAsync();
        }

        public async Task<InvoiceDto?> GetInvoiceByIdAsync(int id)
        {
            var response = await _http.GetAsync($"api/Invoice/{id}");
            await response.EnsureSuccessOrThrowApiExceptionAsync();

            var result = await response.Content.ReadFromJsonAsync(FrontendJsonContext.Default.GetInvoiceResponse);
            return result?.Data;
        }

        public async Task<byte[]> DownloadInvoicePdfAsync(int id)
        {
            var response = await _http.GetAsync($"api/Invoice/{id}/pdf");
            await response.EnsureSuccessOrThrowApiExceptionAsync();

            return await response.Content.ReadAsByteArrayAsync();
        }

        public async Task DownloadInvoicesCsvAsync()
        {
            var response = await _http.GetAsync("api/export/invoices");
            await response.EnsureSuccessOrThrowApiExceptionAsync();

            var fileBytes = await response.Content.ReadAsByteArrayAsync();
            await _downloads.DownloadAsync("faktury.csv", "text/csv", fileBytes);
        }

        public class GetInvoicesResponse
        {
            [JsonPropertyName("data")]
            public List<InvoiceDto> Data { get; set; } = new();

            [JsonPropertyName("totalCount")]
            public int TotalCount { get; set; }

            public bool Success { get; set; }
        }

        public class GetInvoiceResponse : ResponseBase<InvoiceDto> { }
    }
}