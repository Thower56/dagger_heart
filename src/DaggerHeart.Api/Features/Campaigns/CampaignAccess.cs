using DaggerHeart.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Features.Campaigns;

public static class CampaignAccess
{
    /// <summary>
    /// Returns the caller's role in a campaign, or null when the campaign does not exist or the caller
    /// is not a member. Callers should answer 404 for null so non-members cannot probe campaign ids.
    /// </summary>
    public static async Task<CampaignRole?> GetRoleAsync(
        this CampaignDbContext database, Guid campaignId, Guid playerId, CancellationToken cancellationToken) =>
        await database.CampaignMembers.AsNoTracking()
            .Where(x => x.CampaignId == campaignId && x.PlayerId == playerId)
            // Campaigns has a soft-delete query filter, so this also hides deleted campaigns' memberships.
            .Where(x => database.Campaigns.Any(c => c.Id == x.CampaignId))
            .Select(x => (CampaignRole?)x.Role)
            .SingleOrDefaultAsync(cancellationToken);
}
