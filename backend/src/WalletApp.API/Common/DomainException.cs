namespace WalletApp.API.Common;

/// <summary>Base class for business-rule violations. Maps to HTTP 400 in ExceptionHandlingMiddleware.</summary>
public class DomainException(string message) : InvalidOperationException(message);

public class InsufficientBalanceException(decimal available, string currency)
    : DomainException($"Insufficient balance. Available: {available} {currency}");

public class SameWalletTransferException()
    : DomainException("Cannot transfer to the same wallet.");

public class CrossCurrencyTransferException(string source, string destination)
    : DomainException($"Cross-currency transfers are not supported ({source} → {destination}).");

public class WalletInactiveException(string message = "Wallet is inactive.")
    : DomainException(message);
