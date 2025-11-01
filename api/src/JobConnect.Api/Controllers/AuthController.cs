using JobConnect.Api.Dto;
using JobConnect.Api.Persistence;
using JobConnect.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace JobConnect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly DataRepository _repository;
    private readonly PasswordHasher _passwordHasher;
    private readonly JwtService _jwtService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(DataRepository repository, PasswordHasher passwordHasher, JwtService jwtService, ILogger<AuthController> logger)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
        _logger = logger;
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        var user = _repository.FindUser(request.Username);
        if (user is null)
        {
            _logger.LogWarning("Failed login for user {Username}", request.Username);
            return Unauthorized();
        }

        var valid = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash, user.PasswordSalt);
        if (!valid)
        {
            _logger.LogWarning("Invalid password for user {Username}", request.Username);
            return Unauthorized();
        }

        var token = _jwtService.GenerateToken(user);
        return Ok(new LoginResponse(token, user.Username));
    }
}
