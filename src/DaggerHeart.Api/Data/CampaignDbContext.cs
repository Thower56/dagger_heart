using DaggerHeart.Api.Features.Campaigns;
using DaggerHeart.Api.Features.Maps;
using DaggerHeart.Api.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Data;

public sealed class CampaignDbContext(DbContextOptions<CampaignDbContext> options) : DbContext(options)
{
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignMember> CampaignMembers => Set<CampaignMember>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<CampaignMap> CampaignMaps => Set<CampaignMap>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var campaign = modelBuilder.Entity<Campaign>();
        campaign.HasKey(x => x.Id);
        campaign.Property(x => x.Name).HasMaxLength(CampaignRules.NameMaxLength).IsRequired();
        campaign.Property(x => x.Description).HasMaxLength(CampaignRules.DescriptionMaxLength).IsRequired();
        campaign.Property(x => x.CreatedAt).IsRequired();
        campaign.Property(x => x.InviteCode).HasMaxLength(CampaignRules.InviteCodeLength).IsRequired();
        campaign.HasIndex(x => x.InviteCode).IsUnique();
        campaign.HasQueryFilter(x => x.DeletedAt == null);

        var player = modelBuilder.Entity<Player>();
        player.HasKey(x => x.Id);
        player.Property(x => x.Name).HasMaxLength(AuthRules.NameMaxLength).IsRequired();
        player.Property(x => x.Email).HasMaxLength(AuthRules.EmailMaxLength).IsRequired();
        player.Property(x => x.PasswordHash).IsRequired();
        player.HasIndex(x => x.Email).IsUnique();

        var member = modelBuilder.Entity<CampaignMember>();
        member.HasKey(x => new { x.CampaignId, x.PlayerId });
        member.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        member.HasOne<Campaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
        member.HasOne<Player>().WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);

        var map = modelBuilder.Entity<CampaignMap>();
        map.HasKey(x => x.Id);
        map.Property(x => x.Name).HasMaxLength(MapRules.NameMaxLength).IsRequired();
        map.Property(x => x.FileName).HasMaxLength(64).IsRequired();
        map.Property(x => x.ContentType).HasMaxLength(32).IsRequired();
        map.HasIndex(x => x.CampaignId);
        map.HasOne<Campaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
    }
}
