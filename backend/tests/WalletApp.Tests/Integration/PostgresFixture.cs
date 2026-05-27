using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.PostgreSql;
using WalletApp.API.Data;
using WalletApp.API.Models.Entities;
using WalletApp.API.Services;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.Tests.Integration;

[CollectionDefinition("Integration")]
public class IntegrationCollection : ICollectionFixture<PostgresFixture> { }

public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithDatabase("walletapp_test")
        .WithUsername("testuser")
        .WithPassword("testpass")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();

    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        return new AppDbContext(options);
    }

    public WalletService CreateWalletService(AppDbContext db) =>
        new(db, NullLogger<WalletService>.Instance, new NullAuditService());

    public TransactionService CreateTransactionService(AppDbContext db) => new(db);

    public async Task<(Guid userId, Guid walletId)> SeedUserWithWalletAsync(decimal initialBalance = 0m)
    {
        await using var db = CreateDbContext();

        var user = new User
        {
            Email = $"test-{Guid.NewGuid()}@example.com",
            PasswordHash = "hash",
            FirstName = "Test",
            LastName = "User"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var wallet = new Wallet { UserId = user.Id, Balance = initialBalance };
        db.Wallets.Add(wallet);
        await db.SaveChangesAsync();

        return (user.Id, wallet.Id);
    }

    public async Task<decimal> GetBalanceAsync(Guid userId)
    {
        await using var db = CreateDbContext();
        var wallet = await db.Wallets.FirstAsync(w => w.UserId == userId);
        return wallet.Balance;
    }

    private sealed class NullAuditService : IAuditService
    {
        public void Enqueue(Guid? userId, string action, string entityType, string entityId, string? correlationId = null) { }
    }
}
