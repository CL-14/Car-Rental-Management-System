using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DriveNow.Api.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DriveNow.Api.Auth;

// Issues the signed tokens that identify a user on every request after sign-in.
public class TokenService
{
    public const string Issuer = "DriveNow.Api";
    public const string NameClaim = "name";
    public const string RoleClaim = "role";

    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    public SymmetricSecurityKey SigningKey { get; }

    // With no Jwt:Key configured, a random key is created at startup: there is no
    // secret to leak, and restarting the API simply signs everyone out.
    public TokenService(IConfiguration configuration)
    {
        var configured = configuration["Jwt:Key"];
        var key = string.IsNullOrWhiteSpace(configured)
            ? RandomNumberGenerator.GetBytes(32)
            : Encoding.UTF8.GetBytes(configured);

        if (key.Length < 32)
            throw new InvalidOperationException("Jwt:Key must be at least 32 bytes long.");

        SigningKey = new SymmetricSecurityKey(key);
    }

    public string CreateToken(User user) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Issuer,
        Audience = Issuer,
        Expires = DateTime.UtcNow.Add(Lifetime),
        Subject = new ClaimsIdentity([new Claim(NameClaim, user.Username), new Claim(RoleClaim, user.Role)]),
        SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256)
    });
}
