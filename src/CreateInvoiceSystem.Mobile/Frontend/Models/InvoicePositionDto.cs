namespace CreateInvoiceSystem.Mobile.Frontend.Models;

public class InvoicePositionDto
{
    public int InvoicePositionId { get; set; }
    public int InvoiceId { get; set; }
    public int? ProductId { get; set; }
    public int Quantity { get; set; } = 1;
    public string? ProductName { get; set; }
    public decimal? ProductValue { get; set; }
    public ProductDto Product { get; set; } = new();
    public string ProductDescription { get; set; } = string.Empty;
    public string VatRate { get; set; } = "23%";
    public string UnitOfMeasure { get; set; } = "szt.";
}