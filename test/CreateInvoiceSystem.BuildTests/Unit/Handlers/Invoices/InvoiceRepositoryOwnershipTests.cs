using CreateInvoiceSystem.API.Repositories.InvoiceRepository;
using CreateInvoiceSystem.Modules.Clients.Persistence.Entities;
using CreateInvoiceSystem.Modules.Products.Persistence.Entities;
using CreateInvoiceSystem.Modules.Users.Persistence.Entities;
using CreateInvoiceSystem.Persistence;
using CreateInvoiceSystem.Shared.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CreateInvoiceSystem.BuildTests.Unit.Handlers.Invoices;

public class InvoiceRepositoryOwnershipTests
{
    [Fact]
    public async Task Invoice_related_client_and_product_must_belong_to_requesting_user()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(ct);
        var options = new DbContextOptionsBuilder<CreateInvoiceSystemDbContext>().UseSqlite(connection).Options;
        await using var db = new CreateInvoiceSystemDbContext(options);
        await db.Database.EnsureCreatedAsync(ct);
        var owner = new UserEntity { UserName = "owner", Nip = "1234567890", Address = new AddressEntity() };
        var other = new UserEntity { UserName = "other", Nip = "9876543210", Address = new AddressEntity() };
        db.Users.AddRange(owner, other);
        await db.SaveChangesAsync(ct);
        var client = new ClientEntity { Name = "Client", UserId = owner.Id, Address = new AddressEntity() };
        var product = new ProductEntity { Name = "Product", UserId = owner.Id, Value = 12 };
        db.Set<ClientEntity>().Add(client);
        db.Set<ProductEntity>().Add(product);
        await db.SaveChangesAsync(ct);
        var repository = new InvoiceRepository(db);

        Assert.Equal(client.ClientId, (await repository.GetClientByIdAsync(client.ClientId, owner.Id, ct)).ClientId);
        Assert.Equal(product.ProductId, (await repository.GetProductByIdAsync(product.ProductId, owner.Id, ct)).ProductId);
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.GetClientByIdAsync(client.ClientId, other.Id, ct));
        Assert.Null(await repository.GetProductByIdAsync(product.ProductId, other.Id, ct));
    }
}
