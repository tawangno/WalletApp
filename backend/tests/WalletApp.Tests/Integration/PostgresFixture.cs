using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using System.Data.Common;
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
    private PostgreSqlContainer? _pgContainer;
    private string? _pgConnectionString;
    private bool _usingSqlite;
    private string? _sqlitePath;

    public async Task InitializeAsync()
    {
        try
        {
            _pgContainer = new PostgreSqlBuilder()
                .WithDatabase("walletapp_test")
                .WithUsername("testuser")
                .WithPassword("testpass")
                .Build();
            await _pgContainer.StartAsync();
            _pgConnectionString = _pgContainer.GetConnectionString();
            await using var db = CreateDbContext();
            await db.Database.MigrateAsync();
        }
        catch (ArgumentException)
        {
            // Docker not running — fall back to SQLite for local dev
            _usingSqlite = true;
            _sqlitePath = Path.Combine(Path.GetTempPath(), $"wallettest_{Guid.NewGuid():N}.db");
            await using var db = CreateDbContext();
            await db.Database.EnsureCreatedAsync();
            // WAL mode persists for the file; enables concurrent readers alongside the single writer
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
        }
    }

    public async Task DisposeAsync()
    {
        if (_pgContainer is not null)
            await _pgContainer.DisposeAsync();

        if (_sqlitePath is not null)
        {
            SqliteConnection.ClearAllPools();
            try { File.Delete(_sqlitePath); } catch (IOException) { }
            try { File.Delete(_sqlitePath + "-wal"); } catch (IOException) { }
            try { File.Delete(_sqlitePath + "-shm"); } catch (IOException) { }
        }
    }

    public AppDbContext CreateDbContext()
    {
        DbContextOptionsBuilder<AppDbContext> builder = new();
        if (_usingSqlite)
            builder.UseSqlite($"Data Source={_sqlitePath}")
                   .AddInterceptors(new SqliteBusyTimeoutInterceptor());
        else
            builder.UseNpgsql(_pgConnectionString!);
        return new AppDbContext(builder.Options);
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

    // Sets busy_timeout on every SQLite connection so concurrent writers wait instead of failing immediately
    private sealed class SqliteBusyTimeoutInterceptor : DbConnectionInterceptor
    {
        public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
        {
            if (connection is SqliteConnection)
                SetBusyTimeout(connection);
        }

        public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            if (connection is SqliteConnection)
            {
                await using var cmd = connection.CreateCommand();
                cmd.CommandText = "PRAGMA busy_timeout=5000;";
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        private static void SetBusyTimeout(DbConnection connection)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "PRAGMA busy_timeout=5000;";
            cmd.ExecuteNonQuery();
        }
    }
}
