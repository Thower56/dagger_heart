using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Campaigns;
using DaggerHeart.Api.Features.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Controllers;

[ApiController]
[Route("api/campaigns")]
public sealed class CampaignsController(CampaignDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CampaignResponse>>> List(CancellationToken cancellationToken)
    {
        var campaigns = await database.Campaigns.AsNoTracking()
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new CampaignResponse(x.Id, x.Name, x.Description, x.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(campaigns);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CampaignResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var campaign = await database.Campaigns.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        return campaign is null ? NotFound() : Ok(CampaignResponse.From(campaign));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<CampaignResponse>> Create(CreateCampaignRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var name = request.Name?.Trim() ?? "";
        var description = request.Description?.Trim() ?? "";

        if (name.Length is 0 or > CampaignRules.NameMaxLength)
        {
            ModelState.AddModelError(nameof(request.Name),
                $"Name must contain 1 to {CampaignRules.NameMaxLength} characters.");
        }

        if (description.Length > CampaignRules.DescriptionMaxLength)
        {
            ModelState.AddModelError(nameof(request.Description),
                $"Description must not exceed {CampaignRules.DescriptionMaxLength} characters.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var campaign = new Campaign
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };

        database.Campaigns.Add(campaign);
        database.CampaignMembers.Add(new CampaignMember
        {
            CampaignId = campaign.Id,
            PlayerId = playerId,
            Role = CampaignRole.Gm
        });
        await database.SaveChangesAsync(cancellationToken);

        return Created($"/api/campaigns/{campaign.Id}", CampaignResponse.From(campaign));
    }
}
