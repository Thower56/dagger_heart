using System.Text.Json.Serialization;

namespace DaggerHeart.Api.Features.Story;

[JsonConverter(typeof(JsonStringEnumConverter<QuestStatus>))]
public enum QuestStatus
{
    [JsonStringEnumMemberName("active")] Active,
    [JsonStringEnumMemberName("completed")] Completed,
    [JsonStringEnumMemberName("failed")] Failed
}

public sealed class Quest
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public QuestStatus Status { get; set; }
    public bool IsVisibleToPlayers { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Who can read a lore entry. GM-written entries start as <see cref="Gm"/> (secret).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LoreVisibility>))]
public enum LoreVisibility
{
    [JsonStringEnumMemberName("gm")] Gm,
    [JsonStringEnumMemberName("all")] All,
    [JsonStringEnumMemberName("selected")] Selected
}

public sealed class LoreEntry
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public required string Title { get; set; }
    public string Body { get; set; } = "";
    public LoreVisibility Visibility { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    /// <summary>When players could first read it; lets clients highlight newly unlocked lore.</summary>
    public DateTime? UnlockedAt { get; set; }
}

/// <summary>One player allowed to read a <see cref="LoreVisibility.Selected"/> lore entry.</summary>
public sealed class LoreUnlock
{
    public Guid LoreEntryId { get; set; }
    public Guid PlayerId { get; set; }
}

public sealed class ChatMessage
{
    /// <summary>Increasing id, so clients can ask for messages after the last one they have.</summary>
    public long Id { get; set; }
    public Guid CampaignId { get; set; }
    public Guid SenderPlayerId { get; set; }
    public required string Body { get; set; }
    public DateTime SentAt { get; set; }
}

public static class StoryRules
{
    public const int TitleMaxLength = 150;
    public const int QuestDescriptionMaxLength = 4000;
    public const int LoreBodyMaxLength = 10000;
    public const int MessageMaxLength = 2000;
    public const int DefaultMessagePage = 50;
    public const int MaxMessagePage = 100;
}

public sealed record SaveQuestRequest(string? Title, string? Description, QuestStatus? Status, bool? IsVisibleToPlayers);

public sealed record QuestResponse(Guid Id, string Title, string Description, QuestStatus Status,
    bool IsVisibleToPlayers, DateTime UpdatedAt)
{
    public static QuestResponse From(Quest q) => new(q.Id, q.Title, q.Description, q.Status, q.IsVisibleToPlayers, q.UpdatedAt);
}

public sealed record SaveLoreRequest(string? Title, string? Body, LoreVisibility? Visibility, IReadOnlyList<Guid>? PlayerIds);

/// <summary>
/// Players receive null <see cref="Visibility"/> and <see cref="PlayerIds"/>: who else can read an entry
/// is the GM's business.
/// </summary>
public sealed record LoreResponse(Guid Id, string Title, string Body, DateTime? UnlockedAt, DateTime UpdatedAt,
    LoreVisibility? Visibility, IReadOnlyList<Guid>? PlayerIds);

public sealed record SendMessageRequest(string? Body);

public sealed record ChatMessageResponse(long Id, Guid SenderPlayerId, string SenderName, string Body, DateTime SentAt);
