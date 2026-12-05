using System.Globalization;
using Iyzipay.Model;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public static class IyzicoPaymentMatchValidator
{
    internal static bool MatchesAmount(
        string? value,
        long expectedMinor)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Length > 32 ||
            expectedMinor <= 0)
        {
            return false;
        }

        var parts = value.Split('.');

        if (parts.Length > 2 ||
            parts[0].Length == 0 ||
            parts[0].Any(c => c < '0' || c > '9'))
        {
            return false;
        }

        if (parts.Length == 2)
        {
            var fraction = parts[1];

            if (fraction.Length == 0 ||
                fraction.Any(c => c < '0' || c > '9'))
            {
                return false;
            }

            if (fraction.Length > 2 &&
                fraction.Skip(2).Any(c => c != '0'))
            {
                return false;
            }
        }

        if (!decimal.TryParse(
                value,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var amount))
        {
            return false;
        }

        return amount == expectedMinor / 100m;
    }

    internal static bool Verify(
        CheckoutForm? response,
        PaymentOrder? order,
        PaymentCheckoutSession? session,
        string? secretKey)
    {
        if (response is null ||
            order is null ||
            session is null)
        {
            return false;
        }

        if (!IyzicoRetrieveSignatureValidator.Verify(
                response, secretKey))
        {
            return false;
        }

        if (!IyzicoPaymentIdValidator.IsValid(
                response.PaymentId))
        {
            return false;
        }

        if (order.Id <= 0 ||
            order.UserId <= 0 ||
            session.Id <= 0 ||
            session.PaymentOrderId != order.Id ||
            session.UserId != order.UserId ||
            session.Provider != "Iyzico" ||
            order.OrderType != "Subscription" ||
            order.Status != "Pending" ||
            order.Currency != "TRY" ||
            order.Quantity != 1 ||
            order.AmountMinor <= 0)
        {
            return false;
        }

        if (session.Status != PaymentCheckoutStates.Ready &&
            session.Status != PaymentCheckoutStates.ReviewRequired)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(session.Token) ||
            string.IsNullOrWhiteSpace(session.ConversationId) ||
            string.IsNullOrWhiteSpace(order.OrderNumber))
        {
            return false;
        }

        if (!string.Equals(
                response.Token,
                session.Token,
                StringComparison.Ordinal) ||
            !string.Equals(
                response.ConversationId,
                session.ConversationId,
                StringComparison.Ordinal) ||
            !string.Equals(
                response.BasketId,
                order.OrderNumber,
                StringComparison.Ordinal) ||
            response.Currency != order.Currency)
        {
            return false;
        }

        if (!MatchesAmount(
                response.Price,
                order.AmountMinor) ||
            !MatchesAmount(
                response.PaidPrice,
                order.AmountMinor))
        {
            return false;
        }

        return true;
    }
}
