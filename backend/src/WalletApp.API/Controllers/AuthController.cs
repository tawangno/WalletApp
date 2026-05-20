using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WalletApp.API.Common;
using WalletApp.API.Models.DTOs.Auth;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Controllers;

/// <summary>Authentication — register, login, token refresh, and logout.</summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting("fixed")]
public class AuthController(IAuthService authService, ITokenCacheService tokenCache, IConfiguration config) : ControllerBase
{
    /// <summary>Register a new user account.</summary>
    /// <remarks>
    /// Creates a new user and a wallet with zero balance. Returns JWT access token and refresh token.
    ///
    ///     POST /api/auth/register
    ///     {
    ///         "email": "alice@example.com",
    ///         "password": "Secret123!",
    ///         "firstName": "Alice",
    ///         "lastName": "Smith"
    ///     }
    ///
    /// Password must be at least 8 characters.
    /// </remarks>
    /// <response code="200">User created — returns AuthResponse with tokens.</response>
    /// <response code="400">Validation error (e.g., email already in use, weak password).</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register([FromBody] RegisterRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString();
        var result = await authService.RegisterAsync(request);
        return Ok(ApiResponse<AuthResponse>.Ok(result, correlationId));
    }

    /// <summary>Login with email and password.</summary>
    /// <remarks>
    /// Returns a short-lived JWT access token (15 min) and a long-lived refresh token (7 days).
    ///
    ///     POST /api/auth/login
    ///     {
    ///         "email": "alice@example.com",
    ///         "password": "Secret123!"
    ///     }
    ///
    /// Use the **access token** as `Bearer {token}` in the Authorization header for protected endpoints.
    /// </remarks>
    /// <response code="200">Login successful — returns AuthResponse with tokens.</response>
    /// <response code="401">Invalid email or password.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login([FromBody] LoginRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString();
        var result = await authService.LoginAsync(request);
        return Ok(ApiResponse<AuthResponse>.Ok(result, correlationId));
    }

    /// <summary>Refresh an expired access token.</summary>
    /// <remarks>
    /// Exchange a valid refresh token for a new access token + refresh token pair.
    /// The old refresh token is revoked immediately (rotation strategy).
    ///
    ///     POST /api/auth/refresh
    ///     {
    ///         "refreshToken": "base64-encoded-token"
    ///     }
    ///
    /// </remarks>
    /// <response code="200">New token pair issued.</response>
    /// <response code="401">Refresh token is invalid, expired, or already revoked.</response>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh([FromBody] RefreshTokenRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString();
        var result = await authService.RefreshTokenAsync(request.RefreshToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result, correlationId));
    }

    /// <summary>Logout — revoke tokens.</summary>
    /// <remarks>
    /// Blacklists the current access token (via Redis) and revokes the refresh token (via DB).
    /// Subsequent requests with the same access token will return 401 even before it expires.
    ///
    ///     POST /api/auth/logout
    ///     Authorization: Bearer {access_token}
    ///     {
    ///         "refreshToken": "base64-encoded-token"
    ///     }
    ///
    /// </remarks>
    /// <response code="200">Logout successful.</response>
    /// <response code="401">Access token missing or invalid.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<ActionResult<ApiResponse<object>>> Logout([FromBody] RefreshTokenRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString();

        var jti = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        if (jti is not null)
        {
            var expiryMinutes = config.GetValue<int>("Jwt:AccessTokenExpiryMinutes", 15);
            await tokenCache.BlacklistTokenAsync(jti, TimeSpan.FromMinutes(expiryMinutes));
        }

        await authService.LogoutAsync(request.RefreshToken);
        return Ok(ApiResponse<object>.Ok(new { }, correlationId));
    }
}
