using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPrice.Api.Application.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SmartPrice.Api.Controllers;

public sealed class AuthController(AuthService auth) : ApiControllerBase
{
    private const string CookieName = "sp_jwt";

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] AuthRequest req)
    {
        var (token, email) = await auth.RegisterAsync(req.Email, req.Password);
        if (token is null) return Conflict("Email already registered");
        SetCookie(token);
        return Ok(new { email });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] AuthRequest req)
    {
        var (token, email) = await auth.LoginAsync(req.Email, req.Password);
        if (token is null) return Unauthorized();
        SetCookie(token);
        return Ok(new { email });
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        var email = User.FindFirstValue(JwtRegisteredClaimNames.Email)
                 ?? User.FindFirstValue(ClaimTypes.Email);
        return Ok(new { email });
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(CookieName);
        return NoContent();
    }

    private void SetCookie(string token) =>
        Response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure   = false,          // true in production behind HTTPS
            SameSite = SameSiteMode.Lax,
            MaxAge   = TimeSpan.FromMinutes(30),
            Path     = "/"
        });
}

public record AuthRequest(string Email, string Password);
