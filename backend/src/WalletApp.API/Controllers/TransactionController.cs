using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WalletApp.API.Common;
using WalletApp.API.Models.DTOs.Transaction;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Controllers;

/// <summary>Transaction history — view and filter the current user's transactions.</summary>
[ApiController]
[Route("api/transactions")]
[Authorize]
[EnableRateLimiting("per-user")]
public class TransactionController(ITransactionService transactionService) : ControllerBase
{
    /// <summary>Get paginated transaction history for the current user.</summary>
    /// <remarks>
    /// Returns transactions involving the user's wallet (as source or destination), ordered by date descending.
    ///
    ///     GET /api/transactions?page=1&amp;pageSize=15&amp;type=Deposit&amp;status=Completed&amp;from=2026-01-01&amp;to=2026-12-31
    ///
    /// All query parameters are optional. Default page size is 10, max 100.
    /// </remarks>
    /// <response code="200">Paginated list of transactions.</response>
    /// <response code="401">Not authenticated.</response>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResult<TransactionResponse>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<ActionResult<ApiResponse<PaginatedResult<TransactionResponse>>>> GetHistory(
        [FromQuery] TransactionListQuery query)
    {
        var userId = GetUserId();
        var result = await transactionService.GetHistoryAsync(userId, query);
        return Ok(ApiResponse<PaginatedResult<TransactionResponse>>.Ok(result, CorrelationId));
    }

    /// <summary>Get a single transaction by ID.</summary>
    /// <remarks>Only returns the transaction if it belongs to the current user's wallet.</remarks>
    /// <response code="200">Transaction details.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="404">Transaction not found or does not belong to this user.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<ActionResult<ApiResponse<TransactionResponse>>> GetById(Guid id)
    {
        var userId = GetUserId();
        var result = await transactionService.GetByIdAsync(userId, id);
        return Ok(ApiResponse<TransactionResponse>.Ok(result, CorrelationId));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new UnauthorizedAccessException("User ID not found in token."));

    private string? CorrelationId => HttpContext.Items["CorrelationId"]?.ToString();
}
