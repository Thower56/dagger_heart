using System.Security.Cryptography;

namespace DaggerHeart.Api.Features.Campaigns;

public sealed class Campaign
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string InviteCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ArchivedAt { get; set; }

    /// <summary>Soft delete: the row is kept, but a global query filter hides it everywhere.</summary>
    public DateTime? DeletedAt { get; set; }
}

public static class CampaignRules
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 2000;
    public const int InviteCodeLength = 10;
}

public static class InviteCodes
{
    // No 0/O or 1/I/L so codes can be read aloud and typed on a phone without confusion.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public static string Generate() => RandomNumberGenerator.GetString(Alphabet, CampaignRules.InviteCodeLength);

    // Accepts codes typed with lowercase letters, spaces, or dashes.
    public static string Normalize(string? code) =>
        new((code ?? "").Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
}

public sealed record CreateCampaignRequest(string? Name, string? Description);

public sealed record UpdateCampaignRequest(string? Name, string? Description);

public sealed record JoinCampaignRequest(string? InviteCode);

public sealed record CampaignResponse(
    Guid Id,
    string Name,
    string Description,
    DateTime CreatedAt,
    DateTime? ArchivedAt,
    CampaignRole Role,
    string? InviteCode)
{
    // Only GMs receive the invite code; players could otherwise invite people without the GM's consent.
    public static CampaignResponse From(Campaign campaign, CampaignRole role) =>
        new(campaign.Id, campaign.Name, campaign.Description, campaign.CreatedAt, campaign.ArchivedAt, role,
            role == CampaignRole.Gm ? campaign.InviteCode : null);
}

public sealed record CampaignMemberResponse(Guid PlayerId, string Name, string? Email, CampaignRole Role);
