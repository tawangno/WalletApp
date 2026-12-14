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

/// <summary>The idempotency key was already used with a different request body. Maps to HTTP 422.</summary>
public class IdempotencyKeyMismatchException()
    : DomainException("This idempotency key was already used with a different request.");

/// <summary>An optimistic-concurrency conflict. Maps to HTTP 409; the client retries with the same idempotency key.</summary>
public class ConcurrencyConflictException()
    : InvalidOperationException("Concurrent modification detected. Retry with the same idempotency key.");
