namespace CreateInvoiceSystem.Mobile.Models;

public sealed record InvoiceListResponse(
    List<InvoiceSummary> Data,
    int TotalCount);

public sealed record InvoiceSummary(
    int InvoiceId,
    string? Title,
    string? ClientName,
    DateTime CreatedDate,
    decimal TotalNet,
    decimal TotalVat,
    decimal TotalGross,
    string? Currency);