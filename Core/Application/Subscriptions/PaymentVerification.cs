namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed record PaymentVerificationResult(
    bool IsVerified,
    string Provider,
    string OrderNumber,
    string ProviderTransactionId,
    long AmountMinor,
    string Currency,
    DateTime? PaidAtUtc,
    DateTime? VerifiedAtUtc = null
);

public interface IPaymentVerifier
{
    Task<PaymentVerificationResult?> VerifyAsync(
        string orderNumber,
        CancellationToken cancellationToken = default);
}

public sealed class DisabledPaymentVerifier : IPaymentVerifier
{
    public Task<PaymentVerificationResult?> VerifyAsync(
        string orderNumber,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<PaymentVerificationResult?>(
            null);
    }
}
