namespace WalletApp.API.Services.Interfaces;

public interface ITokenCacheService
{
    Task BlacklistTokenAsync(string jti, TimeSpan ttl);
    Task<bool> IsBlacklistedAsync(string jti);
}
