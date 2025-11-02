using System.Text.Json;
using System.Text;
using JobConnect.Api.Authentication;
using JobConnect.Api.Models;
using Microsoft.Extensions.Options;

namespace JobConnect.Api.Services;

public class JwtService
{
    private readonly JwtOptions _options;
    private readonly byte[] _signingKey;

    public JwtService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        _signingKey = Encoding.UTF8.GetBytes(_options.Key ?? string.Empty);
    }

    public string GenerateToken(User user)
    {
        var issuedAt = DateTimeOffset.UtcNow;
        var header = new Dictionary<string, object>
        {
            ["alg"] = "HS256",
            ["typ"] = "JWT"
        };

        var payload = new Dictionary<string, object>
        {
            ["sub"] = user.Username,
            ["jti"] = Guid.NewGuid().ToString(),
            ["uid"] = user.Id,
            ["iss"] = _options.Issuer,
            ["aud"] = _options.Audience,
            ["iat"] = issuedAt.ToUnixTimeSeconds(),
            ["exp"] = issuedAt.AddMinutes(_options.ExpiryMinutes).ToUnixTimeSeconds()
        };

        var headerSegment = SimpleJwtUtilities.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(header));
        var payloadSegment = SimpleJwtUtilities.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(payload));
        var signatureBytes = SimpleJwtUtilities.ComputeSignature(headerSegment, payloadSegment, _signingKey);
        var signatureSegment = SimpleJwtUtilities.Base64UrlEncode(signatureBytes);

        return $"{headerSegment}.{payloadSegment}.{signatureSegment}";
    }
}
