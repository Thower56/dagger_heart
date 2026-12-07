using DaggerHeart.Api.Features.Campaigns;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Data;

public sealed class CampaignDbContext(DbContextOptions<CampaignDbContext> options) : DbContext(options)
{
    public DbSet<Campaign> Campaigns => Set<Campaign>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var campaign = modelBuilder.Entity<Campaign>();
        campaign.HasKey(x => x.Id);
        campaign.Property(x => x.Name).HasMaxLength(CampaignRules.NameMaxLength).IsRequired();
        campaign.Property(x => x.Description).HasMaxLength(CampaignRules.DescriptionMaxLength).IsRequired();
        campaign.Property(x => x.CreatedAt).IsRequired();
    }
}
