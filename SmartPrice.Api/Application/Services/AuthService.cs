using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartPrice.Api.Domain.Entities;
using SmartPrice.Api.Infrastructure.Persistence;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SmartPrice.Api.Application.Services;

public sealed class AuthService(AppDbContext db, IConfiguration cfg)
{
    public async Task<(string? token, string? email)> RegisterAsync(string email, string password)
    {
        if (await db.Users.AnyAsync(u => u.Email == email.ToLowerInvariant()))
            return (null, null);

        var user = new User
        {
            Email = email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password)
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return (IssueToken(user), user.Email);
    }

    public async Task<(string? token, string? email)> LoginAsync(string email, string password)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant());
        if (user is null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return (null, null);

        return (IssueToken(user), user.Email);
    }

    private string IssueToken(User user)
    {
        var secret = cfg["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret is not configured");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: cfg["Jwt:Issuer"],
            audience: cfg["Jwt:Audience"],
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
