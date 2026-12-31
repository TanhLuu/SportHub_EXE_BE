using System.Security.Cryptography;

namespace BidaPlatform.Application.Common.Security;

public static class PasswordGenerator
{
    // Without characters that look alike in an email (0/O, 1/l/I).
    private const string Chars =
        "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$";

    public static string Generate(int length = 12)
        => RandomNumberGenerator.GetString(Chars, length);
}
