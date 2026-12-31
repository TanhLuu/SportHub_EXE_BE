using System.Net;
using System.Net.Sockets;

namespace BidaPlatform.Application.Common.Validation;

public static class LanAddress
{
    public const string ErrorMessage =
        "Địa chỉ thiết bị phải là IPv4 trong mạng nội bộ (10.x.x.x, 172.16-31.x.x hoặc 192.168.x.x)";

    /// <summary>
    /// The server sends HTTP requests to this address, so host names, loopback, and public or
    /// link-local addresses are refused. Otherwise a manager could make it call other services.
    /// </summary>
    public static bool IsValid(string? value)
    {
        if (!IPAddress.TryParse(value, out var address) ||
            address.AddressFamily != AddressFamily.InterNetwork ||
            address.ToString() != value)
            return false;

        var bytes = address.GetAddressBytes();
        return bytes[0] == 10
            || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
            || (bytes[0] == 192 && bytes[1] == 168);
    }
}
