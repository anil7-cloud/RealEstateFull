using Iyzipay.Request;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoRetrieveRequestFactory
{
    internal static RetrieveCheckoutFormRequest Create(
        PaymentOrder? order,
        PaymentCheckoutSession? session,
        DateTime nowUtc)
    {
        if (!IyzicoVerificationContextValidator.Verify(
                order, session, nowUtc))
        {
            throw new InvalidOperationException(
                "Invalid payment verification context.");
        }

        var token = session!.Token!;
        var conversationId = session.ConversationId;

        if (token.Any(c =>
                char.IsControl(c) ||
                char.IsWhiteSpace(c) ||
                c == ':') ||
            conversationId.Any(c =>
                char.IsControl(c) ||
                char.IsWhiteSpace(c) ||
                c == ':'))
        {
            throw new InvalidOperationException(
                "Invalid payment verification identifiers.");
        }

        return new RetrieveCheckoutFormRequest
        {
            Locale = "tr",
            ConversationId = conversationId,
            Token = token
        };
    }
}
