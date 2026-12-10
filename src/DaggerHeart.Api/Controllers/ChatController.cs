using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Story;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Controllers;

/// <summary>
/// Persistent campaign group chat for members. Messages are saved before they are returned, and clients
/// catch up with ?after={lastId}. Real-time delivery (SignalR) and private conversations come later.
/// </summary>
[Route("api/campaigns/{campaignId:guid}/messages")]
public sealed class ChatController(CampaignDbContext database) : CampaignControllerBase(database)
{
    /// <summary>Without <paramref name="after"/>, the latest messages; with it, the messages that followed.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ChatMessageResponse>>> List(
        Guid campaignId, [FromQuery] long? after, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var take = Math.Clamp(limit ?? StoryRules.DefaultMessagePage, 1, StoryRules.MaxMessagePage);
        var messages = Database.ChatMessages.AsNoTracking().Where(m => m.CampaignId == campaignId);
        var page = after is { } afterId
            ? messages.Where(m => m.Id > afterId).OrderBy(m => m.Id).Take(take)
            : messages.OrderByDescending(m => m.Id).Take(take);

        var rows = await page
            .Join(Database.Players, m => m.SenderPlayerId, p => p.Id,
                (m, p) => new ChatMessageResponse(m.Id, m.SenderPlayerId, p.Name, m.Body, m.SentAt))
            .ToListAsync(cancellationToken);
        return Ok(rows.OrderBy(m => m.Id).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<ChatMessageResponse>> Send(Guid campaignId, SendMessageRequest request, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var body = ValidText(request.Body, "Body", StoryRules.MessageMaxLength, required: true);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var message = new ChatMessage { CampaignId = campaignId, SenderPlayerId = PlayerId, Body = body, SentAt = DateTime.UtcNow };
        Database.ChatMessages.Add(message);
        await Database.SaveChangesAsync(cancellationToken);

        var senderName = await Database.Players.Where(p => p.Id == PlayerId).Select(p => p.Name).SingleAsync(cancellationToken);
        return Created($"/api/campaigns/{campaignId}/messages?after={message.Id - 1}",
            new ChatMessageResponse(message.Id, PlayerId, senderName, message.Body, message.SentAt));
    }
}
