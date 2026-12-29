using Microsoft.JSInterop;

namespace CreateInvoiceSystem.Frontend.Services;

public sealed class BrowserFileDownloadService(IJSRuntime js) : IFileDownloadService
{
    public async Task DownloadAsync(string fileName, string contentType, byte[] content) =>
        await js.InvokeVoidAsync("downloadFile", fileName, contentType, content);
}
