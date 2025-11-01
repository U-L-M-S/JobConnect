using System.Text;
using JobConnect.Api.Persistence;
using JobConnect.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;
var services = builder.Services;

services.AddControllers();
services.AddCors(options =>
{
    options.AddPolicy("default", policy =>
    {
        policy.WithOrigins(
            configuration["FRONTEND_ORIGIN"] ?? "http://localhost:8080",
            "http://localhost:8080")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

services.AddHttpClient();
services.AddSingleton<DataRepository>();
services.AddSingleton<PasswordHasher>();
services.AddSingleton<JwtService>();
services.AddSingleton<JobMockClient>();
services.AddSingleton<SyncCoordinator>();
services.AddHostedService<SyncService>();
services.Configure<JwtOptions>(options =>
{
    options.Issuer = configuration["JWT_ISSUER"] ?? "jobconnect";
    options.Audience = configuration["JWT_AUDIENCE"] ?? "jobconnect-clients";
    options.Key = configuration["JWT_KEY"] ?? "supersecret_dev_key_change_me";
    options.ExpiryMinutes = int.TryParse(configuration["JWT_EXPIRY_MINUTES"], out var minutes) ? minutes : 120;
});

var jwtKey = configuration["JWT_KEY"] ?? "supersecret_dev_key_change_me";
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = configuration["JWT_ISSUER"] ?? "jobconnect",
            ValidAudience = configuration["JWT_AUDIENCE"] ?? "jobconnect-clients",
            IssuerSigningKey = signingKey,
        };
    });

services.AddAuthorization();

var app = builder.Build();

app.UseRouting();
app.UseCors("default");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/healthz", () => Results.Json(new { status = "ok" }));
app.MapControllers();

app.Run();
