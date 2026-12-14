using WalletApp.API.Common;
using WalletApp.API.Models.DTOs.Transaction;
using WalletApp.API.Models.DTOs.Wallet;

namespace WalletApp.Tests.Integration;

[Collection("Integration")]
[Trait("Category", "Integration")]
public class WalletServiceTests(PostgresFixture fixture)
{
    // ── GetWallet ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetWallet_ExistingUser_ReturnsWallet()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(100m);

        await using var db = fixture.CreateDbContext();
        var service = fixture.CreateWalletService(db);

        var result = await service.GetWalletAsync(userId);

        Assert.Equal(100m, result.Balance);
        Assert.Equal("THB", result.Currency);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetWallet_UnknownUser_ThrowsKeyNotFoundException()
    {
        await using var db = fixture.CreateDbContext();
        var service = fixture.CreateWalletService(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.GetWalletAsync(Guid.NewGuid()));
    }

    // ── Deposit ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Deposit_ValidAmount_IncreasesBalance()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);

        await using var db = fixture.CreateDbContext();
        var service = fixture.CreateWalletService(db);

        await service.DepositAsync(userId, new DepositRequest(500m, "Test deposit"), null);

        var balance = await fixture.GetBalanceAsync(userId);
        Assert.Equal(500m, balance);
    }

    [Fact]
    public async Task Deposit_ReturnsCompletedTransaction()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);

        await using var db = fixture.CreateDbContext();
        var service = fixture.CreateWalletService(db);

        var result = await service.DepositAsync(userId, new DepositRequest(200m, null), null);

        Assert.Equal(200m, result.Amount);
        Assert.Equal(WalletApp.API.Models.Entities.TransactionStatus.Completed, result.Status);
        Assert.Equal(WalletApp.API.Models.Entities.TransactionType.Deposit, result.Type);
    }

    [Fact]
    public async Task Deposit_MultipleDeposits_AccumulatesBalance()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);

        await using var db1 = fixture.CreateDbContext();
        await fixture.CreateWalletService(db1).DepositAsync(userId, new DepositRequest(100m, null), null);

        await using var db2 = fixture.CreateDbContext();
        await fixture.CreateWalletService(db2).DepositAsync(userId, new DepositRequest(250m, null), null);

        var balance = await fixture.GetBalanceAsync(userId);
        Assert.Equal(350m, balance);
    }

    // ── Deposit Idempotency ──────────────────────────────────────────────────

    [Fact]
    public async Task Deposit_SameIdempotencyKey_ReturnsCachedResponse()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);
        var key = Guid.NewGuid().ToString();

        await using var db1 = fixture.CreateDbContext();
        var first = await fixture.CreateWalletService(db1)
            .DepositAsync(userId, new DepositRequest(100m, null), key);

        await using var db2 = fixture.CreateDbContext();
        var second = await fixture.CreateWalletService(db2)
            .DepositAsync(userId, new DepositRequest(100m, null), key);

        Assert.Equal(first.Id, second.Id);
        var balance = await fixture.GetBalanceAsync(userId);
        Assert.Equal(100m, balance);
    }

    [Fact]
    public async Task Deposit_SameKeyDifferentUsers_EachUserIsCharged()
    {
        var (alice, _) = await fixture.SeedUserWithWalletAsync(0m);
        var (bob, _) = await fixture.SeedUserWithWalletAsync(0m);
        var key = Guid.NewGuid().ToString();

        await using var db1 = fixture.CreateDbContext();
        var aliceTx = await fixture.CreateWalletService(db1)
            .DepositAsync(alice, new DepositRequest(100m, null), key);

        await using var db2 = fixture.CreateDbContext();
        var bobTx = await fixture.CreateWalletService(db2)
            .DepositAsync(bob, new DepositRequest(40m, null), key);

        Assert.NotEqual(aliceTx.Id, bobTx.Id);
        Assert.Equal(100m, await fixture.GetBalanceAsync(alice));
        Assert.Equal(40m, await fixture.GetBalanceAsync(bob));
    }

    [Fact]
    public async Task Deposit_SameKeyDifferentBody_ThrowsMismatch()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);
        var key = Guid.NewGuid().ToString();

        await using var db1 = fixture.CreateDbContext();
        await fixture.CreateWalletService(db1).DepositAsync(userId, new DepositRequest(100m, null), key);

        await using var db2 = fixture.CreateDbContext();
        await Assert.ThrowsAsync<IdempotencyKeyMismatchException>(() =>
            fixture.CreateWalletService(db2).DepositAsync(userId, new DepositRequest(500m, null), key));

        Assert.Equal(100m, await fixture.GetBalanceAsync(userId));
    }

    [Fact]
    public async Task SameKeyOnDifferentEndpoints_BothSucceed()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);
        var key = Guid.NewGuid().ToString();

        await using var db1 = fixture.CreateDbContext();
        await fixture.CreateWalletService(db1).DepositAsync(userId, new DepositRequest(100m, null), key);

        await using var db2 = fixture.CreateDbContext();
        await fixture.CreateWalletService(db2).WithdrawAsync(userId, new WithdrawRequest(30m, null), key);

        Assert.Equal(70m, await fixture.GetBalanceAsync(userId));
    }

    // ── Withdraw ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Withdraw_SufficientBalance_DecreasesBalance()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(1000m);

        await using var db = fixture.CreateDbContext();
        await fixture.CreateWalletService(db).WithdrawAsync(userId, new WithdrawRequest(300m, null), null);

        var balance = await fixture.GetBalanceAsync(userId);
        Assert.Equal(700m, balance);
    }

    [Fact]
    public async Task Withdraw_InsufficientBalance_ThrowsInvalidOperationException()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(50m);

        await using var db = fixture.CreateDbContext();
        var service = fixture.CreateWalletService(db);

        var ex = await Assert.ThrowsAnyAsync<InvalidOperationException>(() =>
            service.WithdrawAsync(userId, new WithdrawRequest(100m, null), null));

        Assert.Contains("Insufficient balance", ex.Message);
    }

    [Fact]
    public async Task Withdraw_ExactBalance_LeavesZero()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(100m);

        await using var db = fixture.CreateDbContext();
        await fixture.CreateWalletService(db).WithdrawAsync(userId, new WithdrawRequest(100m, null), null);

        var balance = await fixture.GetBalanceAsync(userId);
        Assert.Equal(0m, balance);
    }

    // ── Transfer ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Transfer_ValidRequest_MoveFundsBetweenWallets()
    {
        var (sourceUserId, _) = await fixture.SeedUserWithWalletAsync(500m);
        var (destUserId, destWalletId) = await fixture.SeedUserWithWalletAsync(0m);

        await using var db = fixture.CreateDbContext();
        await fixture.CreateWalletService(db).TransferAsync(
            sourceUserId, new TransferRequest(destWalletId, 200m, null), null);

        var sourceBalance = await fixture.GetBalanceAsync(sourceUserId);
        var destBalance = await fixture.GetBalanceAsync(destUserId);

        Assert.Equal(300m, sourceBalance);
        Assert.Equal(200m, destBalance);
    }

    [Fact]
    public async Task Transfer_InsufficientBalance_ThrowsAndRollsBack()
    {
        var (sourceUserId, _) = await fixture.SeedUserWithWalletAsync(50m);
        var (_, destWalletId) = await fixture.SeedUserWithWalletAsync(0m);

        await using var db = fixture.CreateDbContext();

        await Assert.ThrowsAnyAsync<InvalidOperationException>(() =>
            fixture.CreateWalletService(db).TransferAsync(
                sourceUserId, new TransferRequest(destWalletId, 100m, null), null));

        Assert.Equal(50m, await fixture.GetBalanceAsync(sourceUserId));
    }

    [Fact]
    public async Task Transfer_ToSameWallet_ThrowsInvalidOperationException()
    {
        var (userId, walletId) = await fixture.SeedUserWithWalletAsync(500m);

        await using var db = fixture.CreateDbContext();

        var ex = await Assert.ThrowsAnyAsync<InvalidOperationException>(() =>
            fixture.CreateWalletService(db).TransferAsync(
                userId, new TransferRequest(walletId, 100m, null), null));

        Assert.Contains("same wallet", ex.Message);
    }

    [Fact]
    public async Task Transfer_ToNonExistentWallet_ThrowsKeyNotFoundException()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(500m);

        await using var db = fixture.CreateDbContext();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            fixture.CreateWalletService(db).TransferAsync(
                userId, new TransferRequest(Guid.NewGuid(), 100m, null), null));
    }

    // ── Transaction history ──────────────────────────────────────────────────

    [Fact]
    public async Task GetHistory_AfterDeposit_ReturnsTransaction()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);

        await using var db1 = fixture.CreateDbContext();
        await fixture.CreateWalletService(db1).DepositAsync(userId, new DepositRequest(100m, "salary"), null);

        await using var db2 = fixture.CreateDbContext();
        var txService = fixture.CreateTransactionService(db2);
        var result = await txService.GetHistoryAsync(userId, new TransactionListQuery(1, 10, null, null, null, null));

        var items = result.Items.ToList();
        Assert.Single(items);
        Assert.Equal(100m, items[0].Amount);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task GetHistory_FilterByType_ReturnsOnlyMatchingTransactions()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(1000m);

        await using var db1 = fixture.CreateDbContext();
        await fixture.CreateWalletService(db1).DepositAsync(userId, new DepositRequest(100m, null), null);

        await using var db2 = fixture.CreateDbContext();
        await fixture.CreateWalletService(db2).WithdrawAsync(userId, new WithdrawRequest(50m, null), null);

        await using var db3 = fixture.CreateDbContext();
        var txService = fixture.CreateTransactionService(db3);
        var deposits = await txService.GetHistoryAsync(userId, new TransactionListQuery(1, 10, "Deposit", null, null, null));

        Assert.All(deposits.Items, t =>
            Assert.Equal(WalletApp.API.Models.Entities.TransactionType.Deposit, t.Type));
    }
}
