using CreateInvoiceSystem.Mobile.Frontend.Services;

namespace CreateInvoiceSystem.Mobile.Services;

public sealed class MobileAccountDeletionService(HttpClient httpClient, TokenStore tokenStore, LoginService loginService)
    : IUserAccountDeletion
{
    public async Task DeleteUserAccountAsync(int userId)
    {
        var session = await tokenStore.GetAsync()
            ?? throw new InvalidOperationException("Brak aktywnej sesji.");

        using var response = await httpClient.DeleteAsync($"api/User/{userId}");
        await response.EnsureSuccessOrThrowApiExceptionAsync();
        await loginService.ClearDeletedAccountSessionAsync(session.ClientSessionId);
    }
}
