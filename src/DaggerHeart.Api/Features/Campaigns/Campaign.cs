namespace DaggerHeart.Api.Features.Campaigns;

public sealed class Campaign
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public DateTime CreatedAt { get; set; }
}

public static class CampaignRules
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 2000;
}

public sealed record CreateCampaignRequest(string? Name, string? Description);

public sealed record CampaignResponse(Guid Id, string Name, string Description, DateTime CreatedAt)
{
    public static CampaignResponse From(Campaign campaign) =>
        new(campaign.Id, campaign.Name, campaign.Description, campaign.CreatedAt);
}
