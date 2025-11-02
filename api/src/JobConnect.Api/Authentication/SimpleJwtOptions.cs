using Microsoft.AspNetCore.Authentication;

namespace JobConnect.Api.Authentication;

public class SimpleJwtOptions : AuthenticationSchemeOptions
{
    public string Issuer { get; set; } = "jobconnect";
    public string Audience { get; set; } = "jobconnect-clients";
    public string Key { get; set; } = "supersecret_dev_key_change_me";
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(2);
}
