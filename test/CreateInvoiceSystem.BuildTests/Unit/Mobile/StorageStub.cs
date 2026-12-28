namespace Microsoft.Maui.Storage
{
    public static class SecureStorage
    {
        public static StorageStub Default { get; } = new();
    }

    public sealed class StorageStub
    {
        private readonly Dictionary<string, string> _values = new();
        public Task SetAsync(string key, string value) { _values[key] = value; return Task.CompletedTask; }
        public Task<string?> GetAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));
        public bool Remove(string key) => _values.Remove(key);
    }
}

namespace CreateInvoiceSystem.Mobile.Services
{
    internal static class MainThread
    {
        public static void BeginInvokeOnMainThread(Action action) => action();
    }
}
