using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Story;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Controllers;

/// <summary>The GM writes quests; players see only the ones marked visible.</summary>
[Route("api/campaigns/{campaignId:guid}/quests")]
public sealed class QuestsController(CampaignDbContext database) : CampaignControllerBase(database)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<QuestResponse>>> List(Guid campaignId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var quests = await Visible(campaignId).AsNoTracking().ToListAsync(cancellationToken);
        return Ok(quests.OrderBy(q => q.Status).ThenByDescending(q => q.UpdatedAt).Select(QuestResponse.From).ToList());
    }

    [HttpGet("{questId:guid}")]
    public async Task<ActionResult<QuestResponse>> Get(Guid campaignId, Guid questId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var quest = await Visible(campaignId).AsNoTracking().SingleOrDefaultAsync(q => q.Id == questId, cancellationToken);
        return quest is null ? NotFound() : Ok(QuestResponse.From(quest));
    }

    [HttpPost]
    public async Task<ActionResult<QuestResponse>> Create(Guid campaignId, SaveQuestRequest request, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        var quest = new Quest { Id = Guid.NewGuid(), CampaignId = campaignId, Title = "" };
        if (!Apply(quest, request))
        {
            return ValidationProblem(ModelState);
        }

        quest.CreatedAt = quest.UpdatedAt = DateTime.UtcNow;
        Database.Quests.Add(quest);
        await Database.SaveChangesAsync(cancellationToken);
        return Created($"/api/campaigns/{campaignId}/quests/{quest.Id}", QuestResponse.From(quest));
    }

    [HttpPut("{questId:guid}")]
    public async Task<ActionResult<QuestResponse>> Update(Guid campaignId, Guid questId, SaveQuestRequest request, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        var quest = await Database.Quests.SingleOrDefaultAsync(q => q.Id == questId && q.CampaignId == campaignId, cancellationToken);
        if (quest is null)
        {
            return NotFound();
        }

        if (!Apply(quest, request))
        {
            return ValidationProblem(ModelState);
        }

        quest.UpdatedAt = DateTime.UtcNow;
        await Database.SaveChangesAsync(cancellationToken);
        return Ok(QuestResponse.From(quest));
    }

    [HttpDelete("{questId:guid}")]
    public async Task<IActionResult> Delete(Guid campaignId, Guid questId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        var deleted = await Database.Quests.Where(q => q.Id == questId && q.CampaignId == campaignId).ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private IQueryable<Quest> Visible(Guid campaignId) =>
        Database.Quests.Where(q => q.CampaignId == campaignId && (IsGm || q.IsVisibleToPlayers));

    private bool Apply(Quest quest, SaveQuestRequest r)
    {
        var title = ValidText(r.Title, "Title", StoryRules.TitleMaxLength, required: true);
        var description = ValidText(r.Description, "Description", StoryRules.QuestDescriptionMaxLength);
        if (!ModelState.IsValid)
        {
            return false;
        }

        (quest.Title, quest.Description) = (title, description);
        quest.Status = r.Status ?? QuestStatus.Active;
        quest.IsVisibleToPlayers = r.IsVisibleToPlayers ?? false;
        return true;
    }
}
