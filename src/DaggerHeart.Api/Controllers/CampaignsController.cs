using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Campaigns;
using DaggerHeart.Api.Features.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/campaigns")]
public sealed class CampaignsController(CampaignDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CampaignResponse>>> List(CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var memberships = await database.CampaignMembers.AsNoTracking()
            .Where(m => m.PlayerId == playerId)
            .Join(database.Campaigns, m => m.CampaignId, c => c.Id, (m, c) => new { Campaign = c, m.Role })
            .OrderBy(x => x.Campaign.Name).ThenBy(x => x.Campaign.Id)
            .ToListAsync(cancellationToken);

        return Ok(memberships.Select(x => CampaignResponse.From(x.Campaign, x.Role)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CampaignResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var role = await database.GetRoleAsync(id, playerId, cancellationToken);
        if (role is null)
        {
            return NotFound();
        }

        var campaign = await database.Campaigns.AsNoTracking().SingleAsync(x => x.Id == id, cancellationToken);
        return Ok(CampaignResponse.From(campaign, role.Value));
    }

    [HttpPost]
    public async Task<ActionResult<CampaignResponse>> Create(CreateCampaignRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var (name, description) = Validate(request.Name, request.Description);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var now = DateTime.UtcNow;
        var campaign = new Campaign
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            InviteCode = InviteCodes.Generate(),
            CreatedAt = now,
            UpdatedAt = now
        };

        database.Campaigns.Add(campaign);
        database.CampaignMembers.Add(new CampaignMember
        {
            CampaignId = campaign.Id,
            PlayerId = playerId,
            Role = CampaignRole.Gm
        });
        await database.SaveChangesAsync(cancellationToken);

        return Created($"/api/campaigns/{campaign.Id}", CampaignResponse.From(campaign, CampaignRole.Gm));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CampaignResponse>> Update(Guid id, UpdateCampaignRequest request, CancellationToken cancellationToken)
    {
        var (campaign, failure) = await LoadForGmAsync(id, cancellationToken);
        if (campaign is null)
        {
            return failure!;
        }

        if (campaign.ArchivedAt is not null)
        {
            return Problem(title: "Restore the campaign before editing it.", statusCode: StatusCodes.Status409Conflict);
        }

        var (name, description) = Validate(request.Name, request.Description);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        campaign.Name = name;
        campaign.Description = description;
        campaign.UpdatedAt = DateTime.UtcNow;
        await database.SaveChangesAsync(cancellationToken);

        return Ok(CampaignResponse.From(campaign, CampaignRole.Gm));
    }

    /// <summary>GM only: soft-deletes the campaign. It disappears for every member and its invite code stops working.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var (campaign, failure) = await LoadForGmAsync(id, cancellationToken);
        if (campaign is null)
        {
            return failure!;
        }

        var now = DateTime.UtcNow;
        campaign.DeletedAt = now;
        campaign.UpdatedAt = now;
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public Task<ActionResult<CampaignResponse>> Archive(Guid id, CancellationToken cancellationToken) =>
        SetArchivedAsync(id, archived: true, cancellationToken);

    [HttpPost("{id:guid}/restore")]
    public Task<ActionResult<CampaignResponse>> Restore(Guid id, CancellationToken cancellationToken) =>
        SetArchivedAsync(id, archived: false, cancellationToken);

    [HttpPost("{id:guid}/invite-code")]
    public async Task<ActionResult<CampaignResponse>> RegenerateInviteCode(Guid id, CancellationToken cancellationToken)
    {
        var (campaign, failure) = await LoadForGmAsync(id, cancellationToken);
        if (campaign is null)
        {
            return failure!;
        }

        campaign.InviteCode = InviteCodes.Generate();
        campaign.UpdatedAt = DateTime.UtcNow;
        await database.SaveChangesAsync(cancellationToken);

        return Ok(CampaignResponse.From(campaign, CampaignRole.Gm));
    }

    [HttpPost("join")]
    public async Task<ActionResult<CampaignResponse>> Join(JoinCampaignRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var code = InviteCodes.Normalize(request.InviteCode);
        var campaign = code.Length == CampaignRules.InviteCodeLength
            ? await database.Campaigns.SingleOrDefaultAsync(x => x.InviteCode == code && x.ArchivedAt == null, cancellationToken)
            : null;
        if (campaign is null)
        {
            return Problem(title: "Invite code not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var existingRole = await database.GetRoleAsync(campaign.Id, playerId, cancellationToken);
        if (existingRole is not null)
        {
            return Ok(CampaignResponse.From(campaign, existingRole.Value));
        }

        database.CampaignMembers.Add(new CampaignMember
        {
            CampaignId = campaign.Id,
            PlayerId = playerId,
            Role = CampaignRole.Player
        });
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent join for the same player already added the membership.
            database.ChangeTracker.Clear();
            if (await database.GetRoleAsync(campaign.Id, playerId, cancellationToken) is not { } role)
            {
                throw;
            }

            return Ok(CampaignResponse.From(campaign, role));
        }

        return Ok(CampaignResponse.From(campaign, CampaignRole.Player));
    }

    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<IReadOnlyList<CampaignMemberResponse>>> Members(Guid id, CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var role = await database.GetRoleAsync(id, playerId, cancellationToken);
        if (role is null)
        {
            return NotFound();
        }

        // Emails are only visible to the GM, who manages membership.
        var includeEmail = role == CampaignRole.Gm;
        var members = await database.CampaignMembers.AsNoTracking()
            .Where(m => m.CampaignId == id)
            .Join(database.Players.Where(p => p.DeletedAt == null), m => m.PlayerId, p => p.Id,
                (m, p) => new { m.Role, p.Id, p.Name, p.Email })
            .ToListAsync(cancellationToken);

        return Ok(members
            .OrderByDescending(x => x.Role).ThenBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new CampaignMemberResponse(x.Id, x.Name, includeEmail ? x.Email : null, x.Role))
            .ToList());
    }

    /// <summary>A GM removes a player, or a player leaves the campaign by removing themselves.</summary>
    [HttpDelete("{id:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid memberId, CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var role = await database.GetRoleAsync(id, playerId, cancellationToken);
        if (role is null)
        {
            return NotFound();
        }

        if (memberId != playerId && role != CampaignRole.Gm)
        {
            return Forbid();
        }

        var member = await database.CampaignMembers
            .SingleOrDefaultAsync(x => x.CampaignId == id && x.PlayerId == memberId, cancellationToken);
        if (member is null)
        {
            return NotFound();
        }

        if (member.Role == CampaignRole.Gm)
        {
            return Problem(title: "The GM cannot be removed from the campaign. Archive it instead.",
                statusCode: StatusCodes.Status409Conflict);
        }

        database.CampaignMembers.Remove(member);
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<ActionResult<CampaignResponse>> SetArchivedAsync(Guid id, bool archived, CancellationToken cancellationToken)
    {
        var (campaign, failure) = await LoadForGmAsync(id, cancellationToken);
        if (campaign is null)
        {
            return failure!;
        }

        // Idempotent: archiving an archived campaign keeps its original archive time.
        if (archived != campaign.ArchivedAt.HasValue)
        {
            var now = DateTime.UtcNow;
            campaign.ArchivedAt = archived ? now : null;
            campaign.UpdatedAt = now;
            await database.SaveChangesAsync(cancellationToken);
        }

        return Ok(CampaignResponse.From(campaign, CampaignRole.Gm));
    }

    /// <summary>Loads a tracked campaign when the caller is its GM; otherwise returns 401, 404, or 403.</summary>
    private async Task<(Campaign? Campaign, ActionResult? Failure)> LoadForGmAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return (null, Unauthorized());
        }

        var role = await database.GetRoleAsync(id, playerId, cancellationToken);
        if (role is null)
        {
            return (null, NotFound());
        }

        if (role != CampaignRole.Gm)
        {
            return (null, Forbid());
        }

        return (await database.Campaigns.SingleAsync(x => x.Id == id, cancellationToken), null);
    }

    private (string Name, string Description) Validate(string? rawName, string? rawDescription)
    {
        var name = rawName?.Trim() ?? "";
        var description = rawDescription?.Trim() ?? "";

        if (name.Length is 0 or > CampaignRules.NameMaxLength)
        {
            ModelState.AddModelError("Name", $"Name must contain 1 to {CampaignRules.NameMaxLength} characters.");
        }

        if (description.Length > CampaignRules.DescriptionMaxLength)
        {
            ModelState.AddModelError("Description",
                $"Description must not exceed {CampaignRules.DescriptionMaxLength} characters.");
        }

        return (name, description);
    }
}
