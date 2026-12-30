namespace CreateInvoiceSystem.Frontend.Services;

public interface IUserAccountDeletion
{
    Task DeleteUserAccountAsync(int userId);
}
