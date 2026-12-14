using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WalletApp.API.Common;
using WalletApp.API.Models.DTOs.Transaction;
using WalletApp.API.Models.DTOs.Wallet;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Controllers;

/// <summary>Wallet operations — view balance, deposit, withdraw, and transfer.</summary>
[ApiController]
[Route("api/wallets")]
[Authorize]
[EnableRateLimiting("per-user")]
public class WalletController(IWalletService walletService) : ControllerBase
{
    /// <summary>Get the current user's wallet.</summary>
    /// <remarks>Returns balance, currency, and wallet ID.</remarks>
    /// <response code="200">Wallet details.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="404">Wallet not found for this user.</response>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<WalletResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<ActionResult<ApiResponse<WalletResponse>>> GetMyWallet()
    {
        var userId = GetUserId();
        var result = await walletService.GetWalletAsync(userId);
        return Ok(ApiResponse<WalletResponse>.Ok(result, CorrelationId));
    }

    /// <summary>Deposit funds into the wallet.</summary>
    /// <remarks>
    /// Adds funds to the authenticated user's wallet. Supports idempotency via `X-Idempotency-Key`.
    ///
    ///     POST /api/wallets/deposit
    ///     X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
    ///     {
    ///         "amount": 1000.00,
    ///         "description": "Top-up"
    ///     }
    ///
    /// **Idempotency:** If the same `X-Idempotency-Key` is sent again, the original response is returned without charging twice.
    /// Amount must be between 0.0001 and 1,000,000 with at most 4 decimal places.
    /// </remarks>
    /// <response code="200">Deposit successful — returns the created transaction.</response>
    /// <response code="400">Validation error (e.g., amount out of range).</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="409">Concurrent modification conflict — retry the request.</response>
    [HttpPost("deposit")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 409)]
    public async Task<ActionResult<ApiResponse<TransactionResponse>>> Deposit(
        [FromBody] DepositRequest request,
        [FromHeader(Name = "X-Idempotency-Key")] string? idempotencyKey)
    {
        RequireIdempotencyKey(idempotencyKey);
        var userId = GetUserId();
        var result = await walletService.DepositAsync(userId, request, idempotencyKey);
        return Ok(ApiResponse<TransactionResponse>.Ok(result, CorrelationId));
    }

    /// <summary>Withdraw funds from the wallet.</summary>
    /// <remarks>
    /// Deducts funds from the authenticated user's wallet. Fails if balance is insufficient.
    ///
    ///     POST /api/wallets/withdraw
    ///     X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440001
    ///     {
    ///         "amount": 500.00,
    ///         "description": "ATM withdrawal"
    ///     }
    ///
    /// **Concurrency:** Uses optimistic locking. If two withdrawals race for the same balance, one returns 409.
    /// </remarks>
    /// <response code="200">Withdrawal successful — returns the created transaction.</response>
    /// <response code="400">Insufficient balance or validation error.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="409">Concurrent modification conflict — retry the request.</response>
    [HttpPost("withdraw")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 409)]
    public async Task<ActionResult<ApiResponse<TransactionResponse>>> Withdraw(
        [FromBody] WithdrawRequest request,
        [FromHeader(Name = "X-Idempotency-Key")] string? idempotencyKey)
    {
        RequireIdempotencyKey(idempotencyKey);
        var userId = GetUserId();
        var result = await walletService.WithdrawAsync(userId, request, idempotencyKey);
        return Ok(ApiResponse<TransactionResponse>.Ok(result, CorrelationId));
    }

    /// <summary>Transfer funds to another wallet.</summary>
    /// <remarks>
    /// Atomically transfers funds between two wallets in a single DB transaction.
    /// Creates two ledger entries: Debit (source) and Credit (destination).
    ///
    ///     POST /api/wallets/transfer
    ///     X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440002
    ///     {
    ///         "destinationWalletId": "a3bb189e-8bf9-3888-9912-ace4e6543002",
    ///         "amount": 200.00,
    ///         "description": "Rent payment"
    ///     }
    ///
    /// </remarks>
    /// <response code="200">Transfer successful — returns the created transaction.</response>
    /// <response code="400">Insufficient balance, same-wallet transfer, or destination not found.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="409">Concurrent modification conflict — retry the request.</response>
    [HttpPost("transfer")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 409)]
    public async Task<ActionResult<ApiResponse<TransactionResponse>>> Transfer(
        [FromBody] TransferRequest request,
        [FromHeader(Name = "X-Idempotency-Key")] string? idempotencyKey)
    {
        RequireIdempotencyKey(idempotencyKey);
        var userId = GetUserId();
        var result = await walletService.TransferAsync(userId, request, idempotencyKey);
        return Ok(ApiResponse<TransactionResponse>.Ok(result, CorrelationId));
    }

    private static void RequireIdempotencyKey(string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException("X-Idempotency-Key header is required.");
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new UnauthorizedAccessException("User ID not found in token."));

    private string? CorrelationId => HttpContext.Items["CorrelationId"]?.ToString();
}
