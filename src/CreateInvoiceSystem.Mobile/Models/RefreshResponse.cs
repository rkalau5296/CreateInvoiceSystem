namespace CreateInvoiceSystem.Mobile.Models;

public sealed record RefreshResponse(string? AccessToken, Guid RefreshToken);