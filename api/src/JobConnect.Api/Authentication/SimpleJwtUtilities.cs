using System.Security.Cryptography;
using System.Text;

namespace JobConnect.Api.Authentication;

internal static class SimpleJwtUtilities
{
    public static string Base64UrlEncode(ReadOnlySpan<byte> data)
    {
        var buffer = Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        return buffer;
    }

    public static byte[] Base64UrlDecode(string value)
    {
        var builder = new StringBuilder(value);
        builder.Replace('-', '+').Replace('_', '/');
        var padding = 4 - (builder.Length % 4);
        if (padding is > 0 and < 4)
        {
            builder.Append('=', padding);
        }

        return Convert.FromBase64String(builder.ToString());
    }

    public static byte[] ComputeSignature(string headerSegment, string payloadSegment, byte[] key)
    {
        var input = Encoding.UTF8.GetBytes($"{headerSegment}.{payloadSegment}");
        using var hmac = new HMACSHA256(key);
        return hmac.ComputeHash(input);
    }
}
