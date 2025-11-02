using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Linq;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobConnect.Api.Authentication;

public class SimpleJwtAuthenticationHandler : AuthenticationHandler<SimpleJwtOptions>
{
    public SimpleJwtAuthenticationHandler(
        IOptionsMonitor<SimpleJwtOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var header = headerValues.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var token = header.Substring("Bearer ".Length).Trim();
        if (string.IsNullOrEmpty(token))
        {
            return Task.FromResult(AuthenticateResult.Fail("Missing token"));
        }

        try
        {
            var principal = ValidateToken(token);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Failed to validate JWT");
            return Task.FromResult(AuthenticateResult.Fail("Invalid token"));
        }
    }

    private ClaimsPrincipal ValidateToken(string token)
    {
        var segments = token.Split('.');
        if (segments.Length != 3)
        {
            throw new InvalidOperationException("Token must have three segments");
        }

        var headerBytes = SimpleJwtUtilities.Base64UrlDecode(segments[0]);
        var payloadBytes = SimpleJwtUtilities.Base64UrlDecode(segments[1]);
        var signatureBytes = SimpleJwtUtilities.Base64UrlDecode(segments[2]);

        using var headerJson = JsonDocument.Parse(headerBytes);
        if (!headerJson.RootElement.TryGetProperty("alg", out var algProperty) ||
            !string.Equals(algProperty.GetString(), "HS256", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Unsupported signing algorithm");
        }

        var keyBytes = Encoding.UTF8.GetBytes(Options.Key);
        var expectedSignature = SimpleJwtUtilities.ComputeSignature(segments[0], segments[1], keyBytes);

        if (signatureBytes.Length != expectedSignature.Length ||
            !CryptographicOperations.FixedTimeEquals(signatureBytes, expectedSignature))
        {
            throw new InvalidOperationException("Invalid signature");
        }

        using var payloadJson = JsonDocument.Parse(payloadBytes);
        var payload = payloadJson.RootElement;

        ValidateIssuer(payload);
        ValidateAudience(payload);
        ValidateExpiry(payload);

        var claims = ExtractClaims(payload);
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        return new ClaimsPrincipal(identity);
    }

    private void ValidateIssuer(JsonElement payload)
    {
        if (!payload.TryGetProperty("iss", out var issuerElement))
        {
            throw new InvalidOperationException("Issuer missing");
        }

        var issuer = issuerElement.GetString();
        if (!string.Equals(issuer, Options.Issuer, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Issuer mismatch");
        }
    }

    private void ValidateAudience(JsonElement payload)
    {
        if (!payload.TryGetProperty("aud", out var audienceElement))
        {
            throw new InvalidOperationException("Audience missing");
        }

        var audiences = ReadAudiences(audienceElement);
        if (!audiences.Contains(Options.Audience, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Audience mismatch");
        }
    }

    private void ValidateExpiry(JsonElement payload)
    {
        if (!payload.TryGetProperty("exp", out var expiryElement))
        {
            throw new InvalidOperationException("Expiry missing");
        }

        if (!expiryElement.TryGetInt64(out var expSeconds))
        {
            throw new InvalidOperationException("Invalid expiry");
        }

        var exp = DateTimeOffset.FromUnixTimeSeconds(expSeconds);
        var now = DateTimeOffset.UtcNow - Options.ClockSkew;
        if (exp < now)
        {
            throw new InvalidOperationException("Token expired");
        }
    }

    private static IEnumerable<string> ReadAudiences(JsonElement audienceElement)
    {
        if (audienceElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in audienceElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { } value)
                {
                    yield return value;
                }
            }
        }
        else if (audienceElement.ValueKind == JsonValueKind.String && audienceElement.GetString() is { } value)
        {
            yield return value;
        }
    }

    private static IEnumerable<Claim> ExtractClaims(JsonElement payload)
    {
        foreach (var property in payload.EnumerateObject())
        {
            var value = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                JsonValueKind.Number => property.Value.TryGetInt64(out var longValue)
                    ? longValue.ToString()
                    : property.Value.GetDouble().ToString(CultureInfo.InvariantCulture),
                JsonValueKind.True => bool.TrueString,
                JsonValueKind.False => bool.FalseString,
                _ => property.Value.GetRawText()
            };

            yield return new Claim(property.Name, value);
        }
    }
}
