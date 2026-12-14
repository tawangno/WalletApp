using FluentValidation.TestHelper;
using WalletApp.API.Models.DTOs.Wallet;
using WalletApp.API.Validators;

namespace WalletApp.Tests.Unit;

[Trait("Category", "Unit")]
public class ValidatorTests
{
    private readonly DepositRequestValidator _deposit = new();
    private readonly WithdrawRequestValidator _withdraw = new();
    private readonly TransferRequestValidator _transfer = new();

    // ── Deposit ──────────────────────────────────────────────────────────────

    [Fact]
    public void Deposit_ValidRequest_NoErrors()
    {
        _deposit.TestValidate(new DepositRequest(100m, null)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Deposit_NonPositiveAmount_ErrorOnAmount(decimal amount)
    {
        _deposit.TestValidate(new DepositRequest(amount, null))
            .ShouldHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void Deposit_ExceedsLimit_ErrorOnAmount()
    {
        _deposit.TestValidate(new DepositRequest(1_000_001m, null))
            .ShouldHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void Deposit_MaxAllowed_NoErrors()
    {
        _deposit.TestValidate(new DepositRequest(1_000_000m, null)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Deposit_TooManyDecimalPlaces_ErrorOnAmount()
    {
        _deposit.TestValidate(new DepositRequest(100.12345m, null))
            .ShouldHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void Deposit_FourDecimalPlaces_NoErrors()
    {
        _deposit.TestValidate(new DepositRequest(100.1234m, null)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Deposit_DescriptionOver500Chars_ErrorOnDescription()
    {
        var longDesc = new string('x', 501);
        _deposit.TestValidate(new DepositRequest(100m, longDesc))
            .ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Deposit_Exactly500CharDescription_NoErrors()
    {
        var desc = new string('x', 500);
        _deposit.TestValidate(new DepositRequest(100m, desc)).ShouldNotHaveAnyValidationErrors();
    }

    // ── Withdraw ─────────────────────────────────────────────────────────────

    [Fact]
    public void Withdraw_ValidRequest_NoErrors()
    {
        _withdraw.TestValidate(new WithdrawRequest(50m, null)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Withdraw_NonPositiveAmount_ErrorOnAmount(decimal amount)
    {
        _withdraw.TestValidate(new WithdrawRequest(amount, null))
            .ShouldHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void Withdraw_ExceedsLimit_ErrorOnAmount()
    {
        _withdraw.TestValidate(new WithdrawRequest(1_000_001m, null))
            .ShouldHaveValidationErrorFor(x => x.Amount);
    }

    // ── Transfer ─────────────────────────────────────────────────────────────

    [Fact]
    public void Transfer_ValidRequest_NoErrors()
    {
        _transfer.TestValidate(new TransferRequest(Guid.NewGuid(), 100m, null))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Transfer_EmptyDestinationWalletId_ErrorOnDestination()
    {
        _transfer.TestValidate(new TransferRequest(Guid.Empty, 100m, null))
            .ShouldHaveValidationErrorFor(x => x.DestinationWalletId);
    }

    [Fact]
    public void Transfer_ZeroAmount_ErrorOnAmount()
    {
        _transfer.TestValidate(new TransferRequest(Guid.NewGuid(), 0m, null))
            .ShouldHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void Transfer_ExceedsLimit_ErrorOnAmount()
    {
        _transfer.TestValidate(new TransferRequest(Guid.NewGuid(), 1_000_001m, null))
            .ShouldHaveValidationErrorFor(x => x.Amount);
    }
}
