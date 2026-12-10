using DaggerHeart.Api.Features.Campaigns;
using DaggerHeart.Api.Features.Characters;
using DaggerHeart.Api.Features.Maps;
using DaggerHeart.Api.Features.Story;
using DaggerHeart.Api.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Data;

public sealed class CampaignDbContext(DbContextOptions<CampaignDbContext> options) : DbContext(options)
{
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignMember> CampaignMembers => Set<CampaignMember>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<CampaignMap> CampaignMaps => Set<CampaignMap>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<Quest> Quests => Set<Quest>();
    public DbSet<LoreEntry> LoreEntries => Set<LoreEntry>();
    public DbSet<LoreUnlock> LoreUnlocks => Set<LoreUnlock>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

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

        var character = modelBuilder.Entity<Character>();
        character.HasKey(x => x.Id);
        character.Property(x => x.Name).HasMaxLength(CharacterRules.NameMaxLength).IsRequired();
        foreach (var text in new[] { nameof(Character.Pronouns), nameof(Character.Ancestry), nameof(Character.Community),
                     nameof(Character.Class), nameof(Character.Subclass) })
        {
            character.Property(text).HasMaxLength(CharacterRules.ShortTextMaxLength).IsRequired();
        }
        character.Property(x => x.Notes).HasMaxLength(CharacterRules.NotesMaxLength).IsRequired();
        // One character per member per campaign.
        character.HasIndex(x => new { x.CampaignId, x.OwnerPlayerId }).IsUnique();
        character.HasOne<Campaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
        character.HasOne<Player>().WithMany().HasForeignKey(x => x.OwnerPlayerId).OnDelete(DeleteBehavior.Cascade);

        var item = modelBuilder.Entity<InventoryItem>();
        item.HasKey(x => x.Id);
        item.Property(x => x.Name).HasMaxLength(CharacterRules.ItemNameMaxLength).IsRequired();
        item.Property(x => x.Description).HasMaxLength(CharacterRules.ItemDescriptionMaxLength).IsRequired();
        item.HasIndex(x => x.CharacterId);
        item.HasOne<Character>().WithMany().HasForeignKey(x => x.CharacterId).OnDelete(DeleteBehavior.Cascade);

        var quest = modelBuilder.Entity<Quest>();
        quest.HasKey(x => x.Id);
        quest.Property(x => x.Title).HasMaxLength(StoryRules.TitleMaxLength).IsRequired();
        quest.Property(x => x.Description).HasMaxLength(StoryRules.QuestDescriptionMaxLength).IsRequired();
        quest.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        quest.HasIndex(x => x.CampaignId);
        quest.HasOne<Campaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);

        var lore = modelBuilder.Entity<LoreEntry>();
        lore.HasKey(x => x.Id);
        lore.Property(x => x.Title).HasMaxLength(StoryRules.TitleMaxLength).IsRequired();
        lore.Property(x => x.Body).HasMaxLength(StoryRules.LoreBodyMaxLength).IsRequired();
        lore.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(20);
        lore.HasIndex(x => x.CampaignId);
        lore.HasOne<Campaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);

        var unlock = modelBuilder.Entity<LoreUnlock>();
        unlock.HasKey(x => new { x.LoreEntryId, x.PlayerId });
        unlock.HasOne<LoreEntry>().WithMany().HasForeignKey(x => x.LoreEntryId).OnDelete(DeleteBehavior.Cascade);
        unlock.HasOne<Player>().WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);

        var message = modelBuilder.Entity<ChatMessage>();
        message.HasKey(x => x.Id);
        message.Property(x => x.Id).ValueGeneratedOnAdd();
        message.Property(x => x.Body).HasMaxLength(StoryRules.MessageMaxLength).IsRequired();
        message.HasIndex(x => new { x.CampaignId, x.Id });
        message.HasOne<Campaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
        message.HasOne<Player>().WithMany().HasForeignKey(x => x.SenderPlayerId).OnDelete(DeleteBehavior.Cascade);
    }
}
