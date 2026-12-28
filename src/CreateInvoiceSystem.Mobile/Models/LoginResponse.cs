namespace CreateInvoiceSystem.Mobile.Models;

public sealed record LoginResponse(
    string? Token,
    bool IsSuccess,
    Guid RefreshToken,
    string? Message);