#if MOBILE_TESTS
extern alias MobileShared;
using MobileShared::CreateInvoiceSystem.Frontend.Services;
#else
using CreateInvoiceSystem.Frontend.Services;
#endif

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
