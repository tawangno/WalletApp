using StackExchange.Redis;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Services;

public class TokenCacheService(IConnectionMultiplexer redis, ILogger<TokenCacheService> logger) : ITokenCacheService
{
    private readonly IDatabase _db = redis.GetDatabase();
    private const string Prefix = "blacklist:";

    public async Task BlacklistTokenAsync(string jti, TimeSpan ttl)
    {
        try
        {
            await _db.StringSetAsync($"{Prefix}{jti}", "1", ttl);
        }
        catch (RedisException ex)
        {
            // Redis unavailable — revoked token will not be blacklisted and will expire naturally.
            // Log as warning so ops can detect Redis degradation.
            logger.LogError(ex, "Redis unavailable during BlacklistToken for jti={Jti}. Token will expire naturally at TTL.", jti);
        }
    }

    public async Task<bool> IsBlacklistedAsync(string jti)
    {
        try
        {
            return await _db.KeyExistsAsync($"{Prefix}{jti}");
        }
        catch (RedisException ex)
        {
            // Fail-open: allow the request to proceed rather than block all authenticated users.
            // This is a deliberate trade-off — revoked tokens may be accepted while Redis is down.
            logger.LogError(ex, "Redis unavailable during IsBlacklisted check for jti={Jti}. Allowing request (fail-open).", jti);
            return false;
        }
    }
}
