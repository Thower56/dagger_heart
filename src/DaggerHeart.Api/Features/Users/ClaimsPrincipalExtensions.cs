using System.Security.Claims;

namespace DaggerHeart.Api.Features.Users;

public static class ClaimsPrincipalExtensions
{
    // Tokens are validated with MapInboundClaims = false, so the id stays in the raw "sub" claim.
    public static bool TryGetPlayerId(this ClaimsPrincipal user, out Guid playerId) =>
        Guid.TryParse(user.FindFirstValue("sub"), out playerId);
}
