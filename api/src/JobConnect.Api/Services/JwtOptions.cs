namespace JobConnect.Api.Services;

public class JwtOptions
{
    public string Issuer { get; set; } = "jobconnect";
    public string Audience { get; set; } = "jobconnect-clients";
    public string Key { get; set; } = "supersecret_dev_key_change_me";
    public int ExpiryMinutes { get; set; } = 120;
}
