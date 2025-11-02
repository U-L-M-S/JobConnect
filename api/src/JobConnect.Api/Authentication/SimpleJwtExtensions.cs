using Microsoft.AspNetCore.Authentication;

namespace JobConnect.Api.Authentication;

public static class SimpleJwtExtensions
{
    public static AuthenticationBuilder AddSimpleJwt(
        this AuthenticationBuilder builder,
        Action<SimpleJwtOptions> configureOptions)
    {
        return builder.AddScheme<SimpleJwtOptions, SimpleJwtAuthenticationHandler>(
            SimpleJwtDefaults.AuthenticationScheme,
            configureOptions);
    }
}
