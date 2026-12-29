namespace CreateInvoiceSystem.Frontend.Services;

public interface IFileDownloadService
{
    Task DownloadAsync(string fileName, string contentType, byte[] content);
}
