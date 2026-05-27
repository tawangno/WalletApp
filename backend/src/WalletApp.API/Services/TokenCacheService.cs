using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using WalletApp.API.Data;
using WalletApp.API.Models.Entities;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Services;

public class TokenCacheService(
    IConnectionMultiplexer redis,
    IServiceScopeFactory scopeFactory,
    ILogger<TokenCacheService> logger) : ITokenCacheService
{
    private readonly IDatabase _redis = redis.GetDatabase();
    private const string Prefix = "blacklist:";

    public async Task BlacklistTokenAsync(string jti, TimeSpan ttl)
    {
        try
        {
            await PersistToDbAsync(jti, ttl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "DB unavailable during BlacklistToken for jti={Jti}. Falling back to Redis-only revocation.", jti);
        }

        try
        {
            await _redis.StringSetAsync($"{Prefix}{jti}", "1", ttl);
        }
        catch (RedisException ex)
        {
            logger.LogError(ex, "Redis unavailable during BlacklistToken for jti={Jti}. Token blacklisted in DB only.", jti);
        }
    }

    public async Task<bool> IsBlacklistedAsync(string jti)
    {
        try
        {
            return await _redis.KeyExistsAsync($"{Prefix}{jti}");
        }
        catch (RedisException ex)
        {
            logger.LogError(ex, "Redis unavailable during IsBlacklisted check for jti={Jti}. Falling back to DB.", jti);
        }

        try
        {
            return await CheckDbAsync(jti);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "DB unavailable during IsBlacklisted fallback for jti={Jti}. Failing open — token assumed valid.", jti);
            return false;
        }
    }

    private async Task PersistToDbAsync(string jti, TimeSpan ttl)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!await db.BlacklistedTokens.AnyAsync(t => t.Jti == jti))
        {
            db.BlacklistedTokens.Add(new BlacklistedToken { Jti = jti, ExpiresAt = DateTime.UtcNow.Add(ttl) });
            await db.SaveChangesAsync();
        }
    }

    private async Task<bool> CheckDbAsync(string jti)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.BlacklistedTokens.AnyAsync(t => t.Jti == jti && t.ExpiresAt > DateTime.UtcNow);
    }
}
