using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Campaigns;
using DaggerHeart.Api.Features.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DaggerHeart.Api.Controllers;

/// <summary>
/// Shared access checks and validation for routes under /api/campaigns/{campaignId}/...
/// Non-members always get 404 so campaign ids cannot be probed; members without the needed role get 403.
/// </summary>
[Authorize]
[ApiController]
public abstract class CampaignControllerBase(CampaignDbContext database) : ControllerBase
{
    protected CampaignDbContext Database { get; } = database;
    protected Guid PlayerId { get; private set; }
    protected CampaignRole Role { get; private set; }
    protected bool IsGm => Role == CampaignRole.Gm;

    /// <summary>Returns a failure result, or null once <see cref="PlayerId"/> and <see cref="Role"/> are set.</summary>
    protected async Task<ActionResult?> AuthorizeAsync(Guid campaignId, CancellationToken cancellationToken, bool gmOnly = false)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var role = await Database.GetRoleAsync(campaignId, playerId, cancellationToken);
        if (role is null)
        {
            return NotFound();
        }

        if (gmOnly && role != CampaignRole.Gm)
        {
            return Forbid();
        }

        PlayerId = playerId;
        Role = role.Value;
        return null;
    }

    /// <summary>Trims text and records a validation error when it is missing or too long.</summary>
    protected string ValidText(string? value, string field, int maxLength, bool required = false)
    {
        var text = value?.Trim() ?? "";
        if (required && text.Length == 0)
        {
            ModelState.AddModelError(field, $"{field} is required.");
        }
        else if (text.Length > maxLength)
        {
            ModelState.AddModelError(field, $"{field} must not exceed {maxLength} characters.");
        }

        return text;
    }

    /// <summary>Records a validation error when a number is outside its allowed range.</summary>
    protected int ValidRange(int? value, string field, int min, int max, int fallback)
    {
        var number = value ?? fallback;
        if (number < min || number > max)
        {
            ModelState.AddModelError(field, $"{field} must be between {min} and {max}.");
        }

        return number;
    }
}
