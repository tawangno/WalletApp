using WalletApp.API.Common;
using WalletApp.API.Models.DTOs.Wallet;

namespace WalletApp.Tests.Concurrency;

[Collection("Integration")]
[Trait("Category", "Concurrency")]
public class ConcurrencyTests(WalletApp.Tests.Integration.PostgresFixture fixture)
{
    // Fire N deposit operations concurrently — no money should be lost or duplicated
    [Fact]
    public async Task ConcurrentDeposits_FinalBalanceEqualsSuccessfulDepositsSum()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);
        const int concurrency = 10;
        const decimal amount = 100m;

        var tasks = Enumerable.Range(0, concurrency).Select(async _ =>
        {
            try
            {
                await using var db = fixture.CreateDbContext();
                await fixture.CreateWalletService(db).DepositAsync(
                    userId, new DepositRequest(amount, null), null);
                return true;
            }
            catch (InvalidOperationException)
            {
                // Optimistic concurrency conflict — expected under high contention
                return false;
            }
        });

        var results = await Task.WhenAll(tasks);
        var successCount = results.Count(r => r);

        var finalBalance = await fixture.GetBalanceAsync(userId);
        Assert.Equal(successCount * amount, finalBalance);
        // At least some should succeed
        Assert.True(successCount > 0, "Expected at least one deposit to succeed.");
    }

    // Under sufficient balance, concurrent withdrawals must not allow overdraft
    [Fact]
    public async Task ConcurrentWithdrawals_BalanceNeverGoesNegative()
    {
        const decimal startBalance = 500m;
        var (userId, _) = await fixture.SeedUserWithWalletAsync(startBalance);
        const int concurrency = 10;
        const decimal amount = 100m;  // 10 x 100 = 1000, but only 500 available → at most 5 succeed

        var tasks = Enumerable.Range(0, concurrency).Select(async _ =>
        {
            try
            {
                await using var db = fixture.CreateDbContext();
                await fixture.CreateWalletService(db).WithdrawAsync(
                    userId, new WithdrawRequest(amount, null), null);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        });

        await Task.WhenAll(tasks);

        var finalBalance = await fixture.GetBalanceAsync(userId);
        Assert.True(finalBalance >= 0m, $"Balance went negative: {finalBalance}");
    }

    // Sequential correctness: balance after sequential deposits must be exact
    [Fact]
    public async Task SequentialDeposits_BalanceIsExact()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);

        for (var i = 0; i < 5; i++)
        {
            await using var db = fixture.CreateDbContext();
            await fixture.CreateWalletService(db).DepositAsync(
                userId, new DepositRequest(100m, null), null);
        }

        var balance = await fixture.GetBalanceAsync(userId);
        Assert.Equal(500m, balance);
    }

    // Idempotency key prevents double-charge even when called concurrently
    [Fact]
    public async Task ConcurrentCallsWithSameIdempotencyKey_OnlyChargesOnce()
    {
        var (userId, _) = await fixture.SeedUserWithWalletAsync(0m);
        var key = Guid.NewGuid().ToString();
        const int concurrency = 5;

        var tasks = Enumerable.Range(0, concurrency).Select(async _ =>
        {
            try
            {
                await using var db = fixture.CreateDbContext();
                await fixture.CreateWalletService(db).DepositAsync(
                    userId, new DepositRequest(100m, null), key);
            }
            catch (InvalidOperationException) { }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException) { }
        });

        await Task.WhenAll(tasks);

        var finalBalance = await fixture.GetBalanceAsync(userId);
        Assert.Equal(100m, finalBalance);
    }
}
