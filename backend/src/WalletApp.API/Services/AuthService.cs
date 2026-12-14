using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WalletApp.API.Data;
using WalletApp.API.Models.DTOs.Auth;
using WalletApp.API.Models.Entities;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Services;

public class AuthService(AppDbContext db, IConfiguration config) : IAuthService
{
    private readonly int _accessTokenExpiryMinutes = config.GetValue<int>("Jwt:AccessTokenExpiryMinutes", 15);
    private readonly int _refreshTokenExpiryDays = config.GetValue<int>("Jwt:RefreshTokenExpiryDays", 7);

    // Verified when the email is unknown, so both paths cost one BCrypt check and timing reveals nothing
    private static readonly string DummyPasswordHash = BCrypt.Net.BCrypt.HashPassword("timing-equalizer");

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (await db.Users.AnyAsync(u => u.Email == request.Email.ToLower()))
            throw new InvalidOperationException("Email is already registered");

        var user = new User
        {
            Email = request.Email.ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Role = "User"
        };

        var wallet = new Wallet
        {
            UserId = user.Id,
            Currency = "THB"
        };

        db.Users.Add(user);
        db.Wallets.Add(wallet);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            // Unique constraint on Email — two concurrent registrations with the same address
            throw new InvalidOperationException("Email is already registered");
        }

        return await IssueTokensAsync(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email.ToLower());
        var passwordOk = BCrypt.Net.BCrypt.Verify(request.Password, user?.PasswordHash ?? DummyPasswordHash);

        if (user is null || !passwordOk)
            throw new UnauthorizedAccessException("Invalid email or password");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Account is disabled");

        return await IssueTokensAsync(user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        var hash = HashToken(refreshToken);
        var now = DateTime.UtcNow;

        // Atomic claim: of two concurrent refreshes with the same token, only one flips IsRevoked
        var claimed = await db.RefreshTokens
            .Where(t => t.Token == hash && !t.IsRevoked && t.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true));

        var token = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == hash);

        if (claimed == 0)
        {
            if (token is not null && token.IsRevoked && token.ExpiresAt > now)
            {
                // A rotated token came back: treat it as stolen and end every session of this user
                await db.RefreshTokens
                    .Where(t => t.UserId == token.UserId && !t.IsRevoked)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true));
            }

            throw new UnauthorizedAccessException("Invalid or expired refresh token");
        }

        // token cannot be null here (we just claimed it); the check keeps nullable analysis honest
        if (token is null || !token.User.IsActive)
            throw new UnauthorizedAccessException("Account is disabled");

        return await IssueTokensAsync(token.User);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = HashToken(refreshToken);
        await db.RefreshTokens
            .Where(t => t.Token == hash && !t.IsRevoked)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true));
    }

    private async Task<AuthResponse> IssueTokensAsync(User user)
    {
        var accessTokenExpiry = DateTime.UtcNow.AddMinutes(_accessTokenExpiryMinutes);
        var accessToken = GenerateJwt(user, accessTokenExpiry);
        var refreshToken = GenerateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = HashToken(refreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_refreshTokenExpiryDays)
        });
        await db.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiry = accessTokenExpiry,
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = user.Role
            }
        };
    }

    private string GenerateJwt(User user, DateTime expiry)
    {
        var secret = config["Jwt:Secret"];
        if (string.IsNullOrEmpty(secret))
            throw new InvalidOperationException("JWT secret not configured. Set Jwt:Secret in appsettings or via the Jwt__Secret environment variable.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: expiry,
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>Only the SHA-256 of a refresh token is stored, so a database leak does not hand out sessions.</summary>
    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }
}
