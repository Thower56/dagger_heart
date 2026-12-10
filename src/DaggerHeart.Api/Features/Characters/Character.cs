namespace DaggerHeart.Api.Features.Characters;

/// <summary>A player's Daggerheart character in one campaign. Only core trackers; no rules text is stored.</summary>
public sealed class Character
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public Guid OwnerPlayerId { get; set; }

    public required string Name { get; set; }
    public string Pronouns { get; set; } = "";
    public string Ancestry { get; set; } = "";
    public string Community { get; set; } = "";
    public string Class { get; set; } = "";
    public string Subclass { get; set; } = "";
    public int Level { get; set; } = 1;

    public int Agility { get; set; }
    public int Strength { get; set; }
    public int Finesse { get; set; }
    public int Instinct { get; set; }
    public int Presence { get; set; }
    public int Knowledge { get; set; }

    public int Evasion { get; set; }
    public int Armor { get; set; }
    public int HitPointsMax { get; set; } = 6;
    public int HitPointsMarked { get; set; }
    public int StressMax { get; set; } = 6;
    public int StressMarked { get; set; }
    public int Hope { get; set; } = 2;

    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class InventoryItem
{
    public Guid Id { get; set; }
    public Guid CharacterId { get; set; }
    public required string Name { get; set; }
    public string Description { get; set; } = "";
    public int Quantity { get; set; } = 1;
    public bool IsEquipped { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public static class CharacterRules
{
    public const int NameMaxLength = 100;
    public const int ShortTextMaxLength = 100;
    public const int NotesMaxLength = 4000;
    public const int MaxLevel = 10;
    public const int TraitLimit = 5;
    public const int MaxHope = 6;
    public const int MaxSlots = 20;
    public const int MaxEvasion = 30;
    public const int MaxArmor = 12;

    public const int ItemNameMaxLength = 100;
    public const int ItemDescriptionMaxLength = 1000;
    public const int MaxQuantity = 999;
}

/// <summary>Used for both create and full update; omitted numbers fall back to a new character's defaults.</summary>
public sealed record SaveCharacterRequest(
    string? Name, string? Pronouns, string? Ancestry, string? Community, string? Class, string? Subclass, int? Level,
    int? Agility, int? Strength, int? Finesse, int? Instinct, int? Presence, int? Knowledge,
    int? Evasion, int? Armor, int? HitPointsMax, int? HitPointsMarked, int? StressMax, int? StressMarked, int? Hope,
    string? Notes);

/// <summary>The full sheet, visible to the character's owner and the GM.</summary>
public sealed record CharacterResponse(
    Guid Id, Guid OwnerPlayerId, string OwnerName,
    string Name, string Pronouns, string Ancestry, string Community, string Class, string Subclass, int Level,
    int Agility, int Strength, int Finesse, int Instinct, int Presence, int Knowledge,
    int Evasion, int Armor, int HitPointsMax, int HitPointsMarked, int StressMax, int StressMarked, int Hope,
    string Notes, DateTime UpdatedAt)
{
    public static CharacterResponse From(Character c, string ownerName) => new(
        c.Id, c.OwnerPlayerId, ownerName, c.Name, c.Pronouns, c.Ancestry, c.Community, c.Class, c.Subclass, c.Level,
        c.Agility, c.Strength, c.Finesse, c.Instinct, c.Presence, c.Knowledge,
        c.Evasion, c.Armor, c.HitPointsMax, c.HitPointsMarked, c.StressMax, c.StressMarked, c.Hope,
        c.Notes, c.UpdatedAt);
}

/// <summary>What every campaign member may see about any character.</summary>
public sealed record CharacterSummaryResponse(
    Guid Id, Guid OwnerPlayerId, string OwnerName, string Name, string Pronouns,
    string Ancestry, string Community, string Class, string Subclass, int Level);

public sealed record SaveInventoryItemRequest(string? Name, string? Description, int? Quantity, bool? IsEquipped);

public sealed record InventoryItemResponse(Guid Id, string Name, string Description, int Quantity, bool IsEquipped)
{
    public static InventoryItemResponse From(InventoryItem item) =>
        new(item.Id, item.Name, item.Description, item.Quantity, item.IsEquipped);
}
