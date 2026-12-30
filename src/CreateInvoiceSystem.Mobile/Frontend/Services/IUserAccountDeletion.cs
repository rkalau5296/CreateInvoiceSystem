namespace CreateInvoiceSystem.Mobile.Frontend.Services;

public interface IUserAccountDeletion
{
    Task DeleteUserAccountAsync(int userId);
}
