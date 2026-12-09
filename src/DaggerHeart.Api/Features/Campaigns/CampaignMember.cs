using System.Text.Json.Serialization;

namespace DaggerHeart.Api.Features.Campaigns;

[JsonConverter(typeof(JsonStringEnumConverter<CampaignRole>))]
public enum CampaignRole
{
    [JsonStringEnumMemberName("player")] Player,
    [JsonStringEnumMemberName("gm")] Gm
}

public sealed class CampaignMember
{
    public Guid CampaignId { get; set; }
    public Guid PlayerId { get; set; }
    public CampaignRole Role { get; set; }
}
