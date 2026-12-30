using CreateInvoiceSystem.Mobile.Frontend.Models;
using CreateInvoiceSystem.Mobile.Frontend.Services;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CreateInvoiceSystem.Mobile.Frontend;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ClientDto))]
[JsonSerializable(typeof(ClientService.GetClientsResponse))]
[JsonSerializable(typeof(ClientService.UpdateClientPayload))]
[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(ProductService.GetProductsResponse))]
[JsonSerializable(typeof(ProductService.UpdateProductPayload))]
[JsonSerializable(typeof(InvoiceDto))]
[JsonSerializable(typeof(InvoiceService.GetInvoicesResponse))]
[JsonSerializable(typeof(InvoiceService.GetInvoiceResponse))]
[JsonSerializable(typeof(GetUserResponse))]
[JsonSerializable(typeof(GetMeResponse))]
[JsonSerializable(typeof(UpdateUserDto))]
[JsonSerializable(typeof(ChangePasswordRequest))]
[JsonSerializable(typeof(ChangePasswordResponse))]
[JsonSerializable(typeof(GetActualCurrencyRatesResponse))]
[JsonSerializable(typeof(GetSingleCurrencyRateResponse))]
[JsonSerializable(typeof(KsefService.KsefSettingsResponse))]
[JsonSerializable(typeof(KsefService.KsefTokenPayload))]
[JsonSerializable(typeof(KsefInvoicesResponse))]
[JsonSerializable(typeof(KsefInvoiceDetailsDto))]
[JsonSerializable(typeof(KsefStatusDto))]
internal partial class FrontendJsonContext : JsonSerializerContext;
