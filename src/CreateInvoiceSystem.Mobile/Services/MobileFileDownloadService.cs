using CreateInvoiceSystem.Mobile.Frontend.Services;

namespace CreateInvoiceSystem.Mobile.Services;

public sealed class MobileFileDownloadService(string cacheDirectory, Func<string, string, Task> shareFile) : IFileDownloadService
{
    public async Task DownloadAsync(string fileName, string contentType, byte[] content)
    {
        var safeName = Path.GetFileName(fileName.Replace('\\', '/'));
        foreach (var character in Path.GetInvalidFileNameChars())
            safeName = safeName.Replace(character, '_');
        if (string.IsNullOrWhiteSpace(safeName) || safeName is "." or "..")
            throw new ArgumentException("Nieprawidłowa nazwa pliku.", nameof(fileName));

        var folder = Path.Combine(cacheDirectory, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, safeName);
        await File.WriteAllBytesAsync(path, content);
        await shareFile(path, contentType);
    }
}
