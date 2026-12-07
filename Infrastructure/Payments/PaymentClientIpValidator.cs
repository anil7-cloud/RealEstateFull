using System.Net;
using System.Net.Sockets;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class PaymentClientIpValidator
{
    internal static bool IsPublicAddress(IPAddress? address)
    {
        if (address is null)
            return false;

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (IPAddress.IsLoopback(address))
            return false;

        var b = address.GetAddressBytes();

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return !(
                b[0] == 0 ||
                b[0] == 10 ||
                b[0] == 127 ||
                b[0] >= 224 ||
                (b[0] == 100 && b[1] >= 64 && b[1] <= 127) ||
                (b[0] == 169 && b[1] == 254) ||
                (b[0] == 172 && b[1] >= 16 && b[1] <= 31) ||
                (b[0] == 192 && b[1] == 168) ||
                (b[0] == 192 && b[1] == 0) ||
                (b[0] == 192 && b[1] == 88 && b[2] == 99) ||
                (b[0] == 198 && (b[1] == 18 || b[1] == 19)) ||
                (b[0] == 198 && b[1] == 51 && b[2] == 100) ||
                (b[0] == 203 && b[1] == 0 && b[2] == 113)
            );
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.ScopeId != 0)
                return false;

            if ((b[0] & 0xE0) != 0x20)
                return false;

            if (b[0] == 0x20 && b[1] == 0x01 &&
                b[2] == 0x0D && b[3] == 0xB8)
                return false;

            if (b[0] == 0x20 && b[1] == 0x02)
                return false;

            return true;
        }

        return false;
    }
}
