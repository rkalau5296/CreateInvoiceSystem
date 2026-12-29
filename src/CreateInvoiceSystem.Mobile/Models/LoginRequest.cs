namespace CreateInvoiceSystem.Mobile.Models;

public sealed record LoginRequest(LoginUserDto Dto);

public sealed record LoginUserDto(
    string Email,
    string Password,
    bool RememberMe);
