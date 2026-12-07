namespace DaggerHeart.Api.Features.Campaigns;

public enum CampaignRole { Player, Gm }

public sealed class CampaignMember
{
    public Guid CampaignId { get; set; }
    public Guid PlayerId { get; set; }
    public CampaignRole Role { get; set; }
}
