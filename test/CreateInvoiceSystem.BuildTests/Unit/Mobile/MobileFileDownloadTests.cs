extern alias MobileShared;

using System.Net;
using Microsoft.AspNetCore.Components;
using Moq;
using MobileDownloads = MobileShared::CreateInvoiceSystem.Mobile.Services.MobileFileDownloadService;
using WebServices = MobileShared::CreateInvoiceSystem.Frontend.Services;

namespace CreateInvoiceSystem.BuildTests.Unit.Mobile;

public class MobileFileDownloadTests
{
    [Theory]
    [InlineData("invoices", "api/export/invoices", "faktury.csv", "text/csv")]
    [InlineData("clients", "api/export/clients", "klienci.csv", "text/csv")]
    [InlineData("products", "api/export/products", "produkty.csv", "text/csv")]
    [InlineData("pdf", "api/Ksef/invoices/123%2FABC/pdf", "KSeF_123/ABC.pdf", "application/pdf")]
    [InlineData("xml", "api/Ksef/invoices/123%2FABC/xml", "KSeF_123/ABC.xml", "application/xml")]
    public async Task Downloads_forward_response_bytes_and_metadata_to_native_service(
        string kind, string endpoint, string name, string contentType)
    {
        var bytes = new byte[] { 0, 1, 128, 255 };
        var handler = new StubHandler(HttpStatusCode.OK, bytes);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        var downloads = new Mock<WebServices.IFileDownloadService>();

        await Download(kind, http, downloads.Object);

        Assert.Equal("https://example.test/" + endpoint, handler.RequestUri);
        downloads.Verify(d => d.DownloadAsync(name, contentType, It.Is<byte[]>(b => b.SequenceEqual(bytes))), Times.Once);
    }

    [Theory]
    [InlineData("invoices")]
    [InlineData("clients")]
    [InlineData("products")]
    [InlineData("pdf")]
    [InlineData("xml")]
    public async Task Api_errors_are_not_shared(string kind)
    {
        using var http = new HttpClient(new StubHandler(HttpStatusCode.BadRequest, []))
            { BaseAddress = new Uri("https://example.test/") };
        var downloads = new Mock<WebServices.IFileDownloadService>();

        await Assert.ThrowsAsync<WebServices.ApiException>(() => Download(kind, http, downloads.Object));
        downloads.Verify(d => d.DownloadAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
    }

    [Fact]
    public async Task Native_download_writes_exact_bytes_with_type_and_unique_safe_path()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var files = new List<(string Path, string Type, byte[] Content)>();
        var service = new MobileDownloads(root, async (path, type) =>
            files.Add((path, type, await File.ReadAllBytesAsync(path))));
        var bytes = new byte[] { 0, 1, 128, 255 };
        try
        {
            await service.DownloadAsync("../faktura.pdf", "application/pdf", bytes);
            await service.DownloadAsync(@"..\faktura.pdf", "application/pdf", bytes);

            Assert.Equal(2, files.Count);
            Assert.NotEqual(files[0].Path, files[1].Path);
            Assert.All(files, file =>
            {
                Assert.Equal("faktura.pdf", Path.GetFileName(file.Path));
                Assert.Equal("application/pdf", file.Type);
                Assert.Equal(bytes, file.Content);
                Assert.True(File.Exists(file.Path));
            });
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Native_share_failure_is_propagated()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var service = new MobileDownloads(root, (_, _) => throw new InvalidOperationException("share failed"));
        try
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.DownloadAsync("faktury.csv", "text/csv", [1]));
            Assert.Equal("share failed", error.Message);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData("invoices", "faktury.csv", "text/csv")]
    [InlineData("pdf", "KSeF_123-ABC.pdf", "application/pdf")]
    public async Task Api_download_reaches_native_share_with_original_bytes(string kind, string fileName, string contentType)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var bytes = new byte[] { 37, 80, 68, 70, 0, 255 };
        using var http = new HttpClient(new StubHandler(HttpStatusCode.OK, bytes))
            { BaseAddress = new Uri("https://example.test/") };
        var called = false;
        var downloads = new MobileDownloads(root, async (path, type) =>
        {
            called = true;
            Assert.Equal(fileName, Path.GetFileName(path));
            Assert.Equal(contentType, type);
            Assert.Equal(bytes, await File.ReadAllBytesAsync(path));
        });
        try
        {
            if (kind == "pdf")
                await new WebServices.KsefService(http, downloads).DownloadInvoicePdfAsync("123-ABC");
            else
                await new WebServices.InvoiceService(http, downloads).DownloadInvoicesCsvAsync();
            Assert.True(called);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static Task Download(string kind, HttpClient http, WebServices.IFileDownloadService downloads) => kind switch
    {
        "invoices" => new WebServices.InvoiceService(http, downloads).DownloadInvoicesCsvAsync(),
        "clients" => new WebServices.ClientService(http, downloads).DownloadClientsCsvAsync(),
        "products" => new WebServices.ProductService(http, downloads, Mock.Of<NavigationManager>()).DownloadProductsCsvAsync(),
        "pdf" => new WebServices.KsefService(http, downloads).DownloadInvoicePdfAsync("123/ABC"),
        "xml" => new WebServices.KsefService(http, downloads).DownloadInvoiceXmlAsync("123/ABC"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private sealed class StubHandler(HttpStatusCode status, byte[] content) : HttpMessageHandler
    {
        public string? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri!.AbsoluteUri;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent(content) });
        }
    }
}
