using Microsoft.JSInterop;

namespace CreateInvoiceSystem.Mobile.Services;

public sealed class MobileBridge
{
    [JSInvokable]
    public Task<bool> ConfirmAsync(string message) =>
        MainThread.InvokeOnMainThreadAsync(() =>
            Application.Current!.Windows[0].Page!.DisplayAlertAsync("Potwierdzenie", message, "Tak", "Nie"));

    [JSInvokable]
    public async Task ShareFileAsync(string name, string base64)
    {
        var safeName = Path.GetFileName(name);
        foreach (var character in Path.GetInvalidFileNameChars()) safeName = safeName.Replace(character, '_');
        if (string.IsNullOrWhiteSpace(safeName)) throw new ArgumentException("Nieprawidłowa nazwa pliku.");
        var folder = Path.Combine(FileSystem.CacheDirectory, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, safeName);
        await File.WriteAllBytesAsync(path, Convert.FromBase64String(base64));
        await MainThread.InvokeOnMainThreadAsync(() => Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = safeName,
            File = new ShareFile(path)
        }));
    }
}
