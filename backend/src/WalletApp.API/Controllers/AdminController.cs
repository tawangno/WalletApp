using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WalletApp.API.Common;
using WalletApp.API.Models.DTOs.Admin;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Controllers;

/// <summary>Admin panel — user management and system-wide transaction monitoring. Requires Admin role.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
[EnableRateLimiting("per-user")]
public class AdminController(IAdminService adminService) : ControllerBase
{
    /// <summary>List all users with wallet balances.</summary>
    /// <remarks>
    /// Returns paginated list of all users. Supports search by name or email.
    ///
    ///     GET /api/admin/users?page=1&amp;pageSize=20&amp;search=alice
    ///
    /// </remarks>
    /// <response code="200">Paginated user list.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Authenticated but not an Admin.</response>
    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResult<AdminUserResponse>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    public async Task<ActionResult<ApiResponse<PaginatedResult<AdminUserResponse>>>> GetUsers([FromQuery] AdminUserListQuery query)
    {
        var result = await adminService.GetUsersAsync(query);
        return Ok(ApiResponse<PaginatedResult<AdminUserResponse>>.Ok(result, CorrelationId));
    }

    /// <summary>Enable or disable a user account.</summary>
    /// <remarks>
    /// Toggles the `isActive` flag on a user. Disabled users cannot log in.
    ///
    ///     PATCH /api/admin/users/{id}/toggle-status
    ///
    /// </remarks>
    /// <response code="200">Updated user record.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Authenticated but not an Admin.</response>
    /// <response code="404">User not found.</response>
    [HttpPatch("users/{id:guid}/toggle-status")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<ActionResult<ApiResponse<AdminUserResponse>>> ToggleUserStatus(Guid id)
    {
        var user = await adminService.ToggleUserStatusAsync(id, GetUserId());
        return Ok(ApiResponse<AdminUserResponse>.Ok(user, CorrelationId));
    }

    /// <summary>List all transactions across the system.</summary>
    /// <remarks>
    /// Returns all transactions in the system with optional filters.
    ///
    ///     GET /api/admin/transactions?page=1&amp;pageSize=20&amp;type=Transfer&amp;status=Completed
    ///
    /// </remarks>
    /// <response code="200">Paginated transaction list with source user email.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Authenticated but not an Admin.</response>
    [HttpGet("transactions")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResult<AdminTransactionResponse>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    public async Task<ActionResult<ApiResponse<PaginatedResult<AdminTransactionResponse>>>> GetAllTransactions([FromQuery] AdminTransactionQuery query)
    {
        var result = await adminService.GetAllTransactionsAsync(query);
        return Ok(ApiResponse<PaginatedResult<AdminTransactionResponse>>.Ok(result, CorrelationId));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new UnauthorizedAccessException("User ID not found in token."));

    private string? CorrelationId => HttpContext.Items["CorrelationId"]?.ToString();
}
