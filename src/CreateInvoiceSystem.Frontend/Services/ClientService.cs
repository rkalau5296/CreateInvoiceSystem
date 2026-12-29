using CreateInvoiceSystem.Frontend.Models;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CreateInvoiceSystem.Frontend.Services
{
    public class ClientService
    {
        private readonly HttpClient _http;
        private readonly IFileDownloadService _downloads;

        public ClientService(HttpClient http, IFileDownloadService downloads)
        {
            _http = http;
            _downloads = downloads;
        }

        public async Task<GetClientsResponse> GetClientsAsync(int pageNumber, int pageSize, string? searchTerm = null)
        {
            var url = $"api/Client?PageNumber={pageNumber}&PageSize={pageSize}";
            if (!string.IsNullOrWhiteSpace(searchTerm))
                url += $"&SearchTerm={Uri.EscapeDataString(searchTerm)}";

            using var response = await _http.GetAsync(url);
            await response.EnsureSuccessOrThrowApiExceptionAsync();

            return await response.Content.ReadFromJsonAsync(FrontendJsonContext.Default.GetClientsResponse)
                   ?? throw new InvalidDataException("API zwróciło pustą listę klientów.");
        }

        public class GetClientsResponse
        {
            [JsonPropertyName("data")]
            public List<ClientDto> Data { get; set; } = new();
            public int TotalCount { get; set; }
            public bool Success { get; set; }
        }

        public async Task<List<ClientDto>> GetAllClientsAsync()
        {
            const int pageSize = 100;
            const int maxPages = 100;

            var all = new List<ClientDto>();
            for (var page = 1; page <= maxPages; page++)
            {
                var response = await GetClientsAsync(page, pageSize);
                var items = response.Data;
                if (items.Count == 0) break;

                all.AddRange(items);
                if (all.Count >= response.TotalCount) break;
            }

            return all;
        }

        public async Task SaveClientAsync(ClientDto client)
        {            
            var response = await _http.PostAsJsonAsync("api/Client/create", client, FrontendJsonContext.Default.ClientDto);
            await response.EnsureSuccessOrThrowApiExceptionAsync();
        }

        public async Task UpdateClientAsync(ClientDto client)
        {
            var updateDto = new UpdateClientPayload(client.ClientId, client.Name, client.Nip, client.Email,
                new UpdateClientAddressPayload(client.Address.Street, client.Address.Number, client.Address.City,
                    client.Address.PostalCode, client.Address.Country));

            var response = await _http.PutAsJsonAsync($"api/Client/update/{client.ClientId}", updateDto, FrontendJsonContext.Default.UpdateClientPayload);
            await response.EnsureSuccessOrThrowApiExceptionAsync();
        }

        public sealed record UpdateClientPayload(int ClientId, string Name, string Nip, string Email, UpdateClientAddressPayload Address);
        public sealed record UpdateClientAddressPayload(string Street, string Number, string City, string PostalCode, string Country);

        public async Task DeleteClientAsync(int clientId)
        {
            var response = await _http.DeleteAsync($"api/Client/{clientId}");
            await response.EnsureSuccessOrThrowApiExceptionAsync();
        }
        
        public async Task DownloadClientsCsvAsync()
        {
            var response = await _http.GetAsync("api/export/clients");
            if (response.IsSuccessStatusCode)
            {
                var fileBytes = await response.Content.ReadAsByteArrayAsync();
                await _downloads.DownloadAsync("klienci.csv", "text/csv", fileBytes);
            }
            else
            {
                await response.EnsureSuccessOrThrowApiExceptionAsync();
            }
        }
    }
}