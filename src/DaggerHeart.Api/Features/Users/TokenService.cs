using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DaggerHeart.Api.Features.Users;

public sealed class TokenService(SymmetricSecurityKey signingKey)
{
    public const string Issuer = "DaggerHeart.Api";
    public const string Audience = "DaggerHeart.Clients";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);

    public (string Token, DateTime ExpiresAt) CreateToken(Player player)
    {
        var expiresAt = DateTime.UtcNow.Add(Lifetime);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, player.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Name, player.Name)
            ]),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}
