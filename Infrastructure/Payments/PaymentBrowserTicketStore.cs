using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal sealed class PaymentBrowserTicketStore
{
    private sealed record Ticket(
        int UserId,
        string OrderNumber,
        DateTime ExpiresAtUtc);

    private readonly ConcurrentDictionary<string, Ticket> _tickets = new();
    private readonly object _gate = new();

    internal string Issue(int userId, string orderNumber)
    {
        if (userId <= 0 ||
            string.IsNullOrWhiteSpace(orderNumber) ||
            orderNumber.Length > 64)
        {
            throw new ArgumentException("Invalid payment ticket.");
        }

        lock (_gate)
        {
            var now = DateTime.UtcNow;

            foreach (var entry in _tickets)
            {
                if (entry.Value.ExpiresAtUtc <= now)
                    _tickets.TryRemove(entry.Key, out _);
            }

            if (_tickets.Count >= 10000)
                throw new InvalidOperationException(
                    "Payment ticket capacity reached.");

            var token = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32));

            var ticket = new Ticket(
                userId,
                orderNumber,
                now.AddMinutes(2));

            if (!_tickets.TryAdd(token, ticket))
                throw new InvalidOperationException(
                    "Payment ticket creation failed.");

            return token;
        }
    }

    internal bool TryConsume(
        string? token,
        out int userId,
        out string orderNumber)
    {
        userId = 0;
        orderNumber = string.Empty;

        if (string.IsNullOrWhiteSpace(token) ||
            token.Length != 64)
            return false;

        if (!_tickets.TryRemove(token, out var ticket))
            return false;

        if (ticket.ExpiresAtUtc <= DateTime.UtcNow)
            return false;

        userId = ticket.UserId;
        orderNumber = ticket.OrderNumber;

        return true;
    }
}
