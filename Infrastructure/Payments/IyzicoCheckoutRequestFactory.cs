using System.Globalization;
using System.Net;
using System.Net.Mail;
using Iyzipay.Model;
using Iyzipay.Request;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public static class IyzicoCheckoutRequestFactory
{
    internal static CreateCheckoutFormInitializeRequest Create(
        PaymentOrder order,
        PaymentCheckoutSession session,
        AppUser user,
        PaymentBillingDetails billing,
        string callbackUrl,
        IPAddress buyerIp)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(buyerIp);

        PaymentBillingValidator.Validate(billing);

        var now = DateTime.UtcNow;

        if (order.Id <= 0 ||
            user.Id <= 0 ||
            session.Id <= 0 ||
            order.UserId != user.Id ||
            session.UserId != user.Id ||
            session.PaymentOrderId != order.Id)
        {
            throw new InvalidOperationException(
                "Payment ownership mismatch.");
        }

        if (order.OrderType != "Subscription" ||
            order.Status != "Pending" ||
            order.Currency != "TRY" ||
            order.Quantity != 1 ||
            order.AmountMinor <= 0 ||
            order.ExpiresAt <= now)
        {
            throw new InvalidOperationException(
                "Invalid payment order.");
        }

        if (session.Provider != "Iyzico" ||
            session.Status != PaymentCheckoutStates.Initializing ||
            session.Token != null ||
            session.ExpiresAt <= now ||
            session.ExpiresAt != order.ExpiresAt ||
            string.IsNullOrWhiteSpace(session.ConversationId) ||
            session.ConversationId.Length > 128)
        {
            throw new InvalidOperationException(
                "Invalid checkout session.");
        }

        if (string.IsNullOrWhiteSpace(order.OrderNumber) ||
            order.OrderNumber.Length > 64)
        {
            throw new InvalidOperationException(
                "Invalid order number.");
        }

        var plan = SubscriptionPlans.Find(order.PlanCode);

        if (plan is null ||
            plan.MonthlyPrice <= 0 ||
            order.AmountMinor != plan.MonthlyPrice * 100m)
        {
            throw new InvalidOperationException(
                "Invalid subscription price.");
        }

        if (!Uri.TryCreate(
                callbackUrl,
                UriKind.Absolute,
                out var callback) ||
            callback.Scheme != Uri.UriSchemeHttps ||
            callback.IsLoopback ||
            !string.IsNullOrEmpty(callback.UserInfo) ||
            !string.IsNullOrEmpty(callback.Fragment))
        {
            throw new ArgumentException(
                "Invalid payment callback URL.");
        }

        if (string.IsNullOrWhiteSpace(user.FirstName) ||
            string.IsNullOrWhiteSpace(user.LastName) ||
            string.IsNullOrWhiteSpace(user.PhoneNumber) ||
            !MailAddress.TryCreate(user.Email, out var email) ||
            email.Address != user.Email)
        {
            throw new ArgumentException(
                "Invalid buyer profile.");
        }

        var amount = (order.AmountMinor / 100m)
            .ToString("0.00", CultureInfo.InvariantCulture);

        return new CreateCheckoutFormInitializeRequest
        {
            Locale = "tr",
            ConversationId = session.ConversationId,
            Price = amount,
            PaidPrice = amount,
            Currency = "TRY",
            BasketId = order.OrderNumber,
            PaymentGroup = "SUBSCRIPTION",
            CallbackUrl = callback.AbsoluteUri,

            EnabledInstallments = new List<int> { 1 },

            Buyer = new Buyer
            {
                Id = user.Id.ToString(
                    CultureInfo.InvariantCulture),

                Name = user.FirstName.Trim(),
                Surname = user.LastName.Trim(),
                Email = user.Email,
                GsmNumber = user.PhoneNumber.Trim(),
                IdentityNumber = billing.IdentityNumber.Trim(),

                RegistrationDate = user.CreatedAt.ToString(
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture),

                RegistrationAddress =
                    billing.RegistrationAddress.Trim(),

                City = billing.City.Trim(),
                Country = billing.Country.Trim(),
                ZipCode = billing.ZipCode?.Trim(),
                Ip = buyerIp.ToString()
            },

            BillingAddress = new Address
            {
                ContactName =
                    user.FirstName.Trim() + " " +
                    user.LastName.Trim(),

                Description = billing.BillingAddress.Trim(),
                City = billing.City.Trim(),
                Country = billing.Country.Trim(),
                ZipCode = billing.ZipCode?.Trim()
            },

            BasketItems = new List<BasketItem>
            {
                new BasketItem
                {
                    Id = order.OrderNumber,
                    Name = "Estarelq " + plan.Code,
                    Category1 = "Software",
                    Category2 = "Subscription",
                    ItemType = "VIRTUAL",
                    Price = amount
                }
            }
        };
    }
}
