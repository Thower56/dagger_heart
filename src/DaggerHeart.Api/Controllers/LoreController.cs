using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Campaigns;
using DaggerHeart.Api.Features.Story;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Controllers;

/// <summary>
/// The GM writes lore and unlocks it for the whole party or selected players. Players only ever
/// receive entries unlocked for them, and never learn who else can read an entry.
/// </summary>
[Route("api/campaigns/{campaignId:guid}/lore")]
public sealed class LoreController(CampaignDbContext database) : CampaignControllerBase(database)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LoreResponse>>> List(Guid campaignId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var entries = await Readable(campaignId).AsNoTracking().ToListAsync(cancellationToken);
        var unlocks = await UnlocksAsync(entries.Select(e => e.Id).ToList(), cancellationToken);
        return Ok(entries.OrderBy(e => e.Title).ThenBy(e => e.Id).Select(e => ToResponse(e, unlocks)).ToList());
    }

    [HttpGet("{loreId:guid}")]
    public async Task<ActionResult<LoreResponse>> Get(Guid campaignId, Guid loreId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var entry = await Readable(campaignId).AsNoTracking().SingleOrDefaultAsync(e => e.Id == loreId, cancellationToken);
        return entry is null ? NotFound() : Ok(ToResponse(entry, await UnlocksAsync([entry.Id], cancellationToken)));
    }

    [HttpPost]
    public async Task<ActionResult<LoreResponse>> Create(Guid campaignId, SaveLoreRequest request, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        var entry = new LoreEntry { Id = Guid.NewGuid(), CampaignId = campaignId, Title = "" };
        entry.CreatedAt = DateTime.UtcNow;
        var playerIds = await ApplyAsync(entry, request, campaignId, cancellationToken);
        if (playerIds is null)
        {
            return ValidationProblem(ModelState);
        }

        Database.LoreEntries.Add(entry);
        Database.LoreUnlocks.AddRange(playerIds.Select(id => new LoreUnlock { LoreEntryId = entry.Id, PlayerId = id }));
        await Database.SaveChangesAsync(cancellationToken);
        return Created($"/api/campaigns/{campaignId}/lore/{entry.Id}", ToResponse(entry, playerIds.Select(id => (entry.Id, id)).ToList()));
    }

    [HttpPut("{loreId:guid}")]
    public async Task<ActionResult<LoreResponse>> Update(Guid campaignId, Guid loreId, SaveLoreRequest request, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        var entry = await Database.LoreEntries.SingleOrDefaultAsync(e => e.Id == loreId && e.CampaignId == campaignId, cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }

        var playerIds = await ApplyAsync(entry, request, campaignId, cancellationToken);
        if (playerIds is null)
        {
            return ValidationProblem(ModelState);
        }

        Database.LoreUnlocks.RemoveRange(await Database.LoreUnlocks.Where(u => u.LoreEntryId == loreId).ToListAsync(cancellationToken));
        Database.LoreUnlocks.AddRange(playerIds.Select(id => new LoreUnlock { LoreEntryId = loreId, PlayerId = id }));
        await Database.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(entry, playerIds.Select(id => (loreId, id)).ToList()));
    }

    [HttpDelete("{loreId:guid}")]
    public async Task<IActionResult> Delete(Guid campaignId, Guid loreId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        var entry = await Database.LoreEntries.SingleOrDefaultAsync(e => e.Id == loreId && e.CampaignId == campaignId, cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }

        Database.LoreEntries.Remove(entry);
        await Database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<LoreEntry> Readable(Guid campaignId)
    {
        var entries = Database.LoreEntries.Where(e => e.CampaignId == campaignId);
        if (IsGm)
        {
            return entries;
        }

        var playerId = PlayerId;
        return entries.Where(e => e.Visibility == LoreVisibility.All
            || (e.Visibility == LoreVisibility.Selected
                && Database.LoreUnlocks.Any(u => u.LoreEntryId == e.Id && u.PlayerId == playerId)));
    }

    /// <summary>Unlock rows for the given entries; only loaded for the GM, who is the only one shown them.</summary>
    private async Task<List<(Guid LoreId, Guid PlayerId)>> UnlocksAsync(List<Guid> loreIds, CancellationToken cancellationToken)
    {
        if (!IsGm || loreIds.Count == 0)
        {
            return [];
        }

        var rows = await Database.LoreUnlocks.AsNoTracking()
            .Where(u => loreIds.Contains(u.LoreEntryId))
            .Select(u => new { u.LoreEntryId, u.PlayerId })
            .ToListAsync(cancellationToken);
        return rows.Select(r => (r.LoreEntryId, r.PlayerId)).ToList();
    }

    private LoreResponse ToResponse(LoreEntry e, List<(Guid LoreId, Guid PlayerId)> unlocks) =>
        IsGm
            ? new(e.Id, e.Title, e.Body, e.UnlockedAt, e.UpdatedAt, e.Visibility,
                unlocks.Where(u => u.LoreId == e.Id).Select(u => u.PlayerId).Order().ToList())
            : new(e.Id, e.Title, e.Body, e.UnlockedAt, e.UpdatedAt, null, null);

    /// <summary>Validates and applies a request; returns the players to unlock for, or null when invalid.</summary>
    private async Task<List<Guid>?> ApplyAsync(LoreEntry entry, SaveLoreRequest r, Guid campaignId, CancellationToken cancellationToken)
    {
        var title = ValidText(r.Title, "Title", StoryRules.TitleMaxLength, required: true);
        var body = ValidText(r.Body, "Body", StoryRules.LoreBodyMaxLength);
        var visibility = r.Visibility ?? LoreVisibility.Gm;
        var playerIds = visibility == LoreVisibility.Selected ? (r.PlayerIds ?? []).Distinct().ToList() : [];

        if (visibility == LoreVisibility.Selected)
        {
            var players = await Database.CampaignMembers
                .Where(m => m.CampaignId == campaignId && m.Role == CampaignRole.Player && playerIds.Contains(m.PlayerId))
                .CountAsync(cancellationToken);
            if (playerIds.Count == 0 || players != playerIds.Count)
            {
                ModelState.AddModelError("PlayerIds", "Choose one or more players from this campaign.");
            }
        }

        if (!ModelState.IsValid)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        (entry.Title, entry.Body, entry.UpdatedAt) = (title, body, now);
        // Record when players could first read it; re-hiding and re-sharing keeps the first time.
        if (visibility != LoreVisibility.Gm)
        {
            entry.UnlockedAt ??= now;
        }

        entry.Visibility = visibility;
        return playerIds;
    }
}
