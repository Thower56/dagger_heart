using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Characters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Controllers;

/// <summary>
/// Characters and their inventories. Every member sees character summaries; only the owner and the GM
/// see or change the full sheet and inventory.
/// </summary>
[Route("api/campaigns/{campaignId:guid}/characters")]
public sealed class CharactersController(CampaignDbContext database) : CampaignControllerBase(database)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CharacterSummaryResponse>>> List(Guid campaignId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var characters = await Database.Characters.AsNoTracking()
            .Where(c => c.CampaignId == campaignId)
            .Join(Database.Players, c => c.OwnerPlayerId, p => p.Id, (c, p) => new CharacterSummaryResponse(
                c.Id, c.OwnerPlayerId, p.Name, c.Name, c.Pronouns, c.Ancestry, c.Community, c.Class, c.Subclass, c.Level))
            .ToListAsync(cancellationToken);

        return Ok(characters.OrderBy(c => c.Name).ThenBy(c => c.Id).ToList());
    }

    [HttpGet("{characterId:guid}")]
    public async Task<ActionResult<CharacterResponse>> Get(Guid campaignId, Guid characterId, CancellationToken cancellationToken)
    {
        var (character, failure) = await LoadEditableAsync(campaignId, characterId, cancellationToken);
        return character is null ? failure! : Ok(CharacterResponse.From(character, await OwnerNameAsync(character, cancellationToken)));
    }

    /// <summary>Creates the caller's own character. Each member has at most one per campaign.</summary>
    [HttpPost]
    public async Task<ActionResult<CharacterResponse>> Create(Guid campaignId, SaveCharacterRequest request, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var character = new Character { Id = Guid.NewGuid(), CampaignId = campaignId, OwnerPlayerId = PlayerId, Name = "" };
        if (!Apply(character, request))
        {
            return ValidationProblem(ModelState);
        }

        if (await Database.Characters.AnyAsync(c => c.CampaignId == campaignId && c.OwnerPlayerId == PlayerId, cancellationToken))
        {
            return Problem(title: "You already have a character in this campaign.", statusCode: StatusCodes.Status409Conflict);
        }

        character.CreatedAt = character.UpdatedAt = DateTime.UtcNow;
        Database.Characters.Add(character);
        try
        {
            await Database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent request created the character first; the unique index rejected this one.
            return Problem(title: "You already have a character in this campaign.", statusCode: StatusCodes.Status409Conflict);
        }

        return Created($"/api/campaigns/{campaignId}/characters/{character.Id}",
            CharacterResponse.From(character, await OwnerNameAsync(character, cancellationToken)));
    }

    [HttpPut("{characterId:guid}")]
    public async Task<ActionResult<CharacterResponse>> Update(Guid campaignId, Guid characterId, SaveCharacterRequest request, CancellationToken cancellationToken)
    {
        var (character, failure) = await LoadEditableAsync(campaignId, characterId, cancellationToken);
        if (character is null)
        {
            return failure!;
        }

        if (!Apply(character, request))
        {
            return ValidationProblem(ModelState);
        }

        character.UpdatedAt = DateTime.UtcNow;
        await Database.SaveChangesAsync(cancellationToken);
        return Ok(CharacterResponse.From(character, await OwnerNameAsync(character, cancellationToken)));
    }

    [HttpDelete("{characterId:guid}")]
    public async Task<IActionResult> Delete(Guid campaignId, Guid characterId, CancellationToken cancellationToken)
    {
        var (character, failure) = await LoadEditableAsync(campaignId, characterId, cancellationToken);
        if (character is null)
        {
            return failure!;
        }

        Database.Characters.Remove(character);
        await Database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("{characterId:guid}/items")]
    public async Task<ActionResult<IReadOnlyList<InventoryItemResponse>>> Items(Guid campaignId, Guid characterId, CancellationToken cancellationToken)
    {
        var (character, failure) = await LoadEditableAsync(campaignId, characterId, cancellationToken);
        if (character is null)
        {
            return failure!;
        }

        var items = await Database.InventoryItems.AsNoTracking()
            .Where(i => i.CharacterId == characterId)
            .OrderBy(i => i.Name).ThenBy(i => i.Id)
            .ToListAsync(cancellationToken);
        return Ok(items.Select(InventoryItemResponse.From).ToList());
    }

    [HttpPost("{characterId:guid}/items")]
    public async Task<ActionResult<InventoryItemResponse>> AddItem(Guid campaignId, Guid characterId, SaveInventoryItemRequest request, CancellationToken cancellationToken)
    {
        var (character, failure) = await LoadEditableAsync(campaignId, characterId, cancellationToken);
        if (character is null)
        {
            return failure!;
        }

        var item = new InventoryItem { Id = Guid.NewGuid(), CharacterId = characterId, Name = "" };
        if (!Apply(item, request))
        {
            return ValidationProblem(ModelState);
        }

        item.CreatedAt = item.UpdatedAt = DateTime.UtcNow;
        Database.InventoryItems.Add(item);
        await Database.SaveChangesAsync(cancellationToken);
        return Created($"/api/campaigns/{campaignId}/characters/{characterId}/items/{item.Id}", InventoryItemResponse.From(item));
    }

    [HttpPut("{characterId:guid}/items/{itemId:guid}")]
    public async Task<ActionResult<InventoryItemResponse>> UpdateItem(Guid campaignId, Guid characterId, Guid itemId, SaveInventoryItemRequest request, CancellationToken cancellationToken)
    {
        var (item, failure) = await LoadItemAsync(campaignId, characterId, itemId, cancellationToken);
        if (item is null)
        {
            return failure!;
        }

        if (!Apply(item, request))
        {
            return ValidationProblem(ModelState);
        }

        item.UpdatedAt = DateTime.UtcNow;
        await Database.SaveChangesAsync(cancellationToken);
        return Ok(InventoryItemResponse.From(item));
    }

    [HttpDelete("{characterId:guid}/items/{itemId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid campaignId, Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        var (item, failure) = await LoadItemAsync(campaignId, characterId, itemId, cancellationToken);
        if (item is null)
        {
            return failure!;
        }

        Database.InventoryItems.Remove(item);
        await Database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>Loads a tracked character the caller may see in full: their own, or any when they are the GM.</summary>
    private async Task<(Character? Character, ActionResult? Failure)> LoadEditableAsync(Guid campaignId, Guid characterId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return (null, failure);
        }

        var character = await Database.Characters
            .SingleOrDefaultAsync(c => c.Id == characterId && c.CampaignId == campaignId, cancellationToken);
        if (character is null)
        {
            return (null, NotFound());
        }

        return character.OwnerPlayerId == PlayerId || IsGm ? (character, null) : (null, Forbid());
    }

    private async Task<(InventoryItem? Item, ActionResult? Failure)> LoadItemAsync(Guid campaignId, Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        var (character, failure) = await LoadEditableAsync(campaignId, characterId, cancellationToken);
        if (character is null)
        {
            return (null, failure);
        }

        var item = await Database.InventoryItems.SingleOrDefaultAsync(i => i.Id == itemId && i.CharacterId == characterId, cancellationToken);
        return item is null ? (null, NotFound()) : (item, null);
    }

    private async Task<string> OwnerNameAsync(Character character, CancellationToken cancellationToken) =>
        await Database.Players.Where(p => p.Id == character.OwnerPlayerId).Select(p => p.Name).SingleOrDefaultAsync(cancellationToken) ?? "";

    /// <summary>Validates every field before changing the entity, so a rejected request leaves it untouched.</summary>
    private bool Apply(Character c, SaveCharacterRequest r)
    {
        const int text = CharacterRules.ShortTextMaxLength;
        const int trait = CharacterRules.TraitLimit;
        var name = ValidText(r.Name, "Name", CharacterRules.NameMaxLength, required: true);
        var pronouns = ValidText(r.Pronouns, "Pronouns", text);
        var ancestry = ValidText(r.Ancestry, "Ancestry", text);
        var community = ValidText(r.Community, "Community", text);
        var @class = ValidText(r.Class, "Class", text);
        var subclass = ValidText(r.Subclass, "Subclass", text);
        var notes = ValidText(r.Notes, "Notes", CharacterRules.NotesMaxLength);
        var level = ValidRange(r.Level, "Level", 1, CharacterRules.MaxLevel, 1);
        var agility = ValidRange(r.Agility, "Agility", -trait, trait, 0);
        var strength = ValidRange(r.Strength, "Strength", -trait, trait, 0);
        var finesse = ValidRange(r.Finesse, "Finesse", -trait, trait, 0);
        var instinct = ValidRange(r.Instinct, "Instinct", -trait, trait, 0);
        var presence = ValidRange(r.Presence, "Presence", -trait, trait, 0);
        var knowledge = ValidRange(r.Knowledge, "Knowledge", -trait, trait, 0);
        var evasion = ValidRange(r.Evasion, "Evasion", 0, CharacterRules.MaxEvasion, 0);
        var armor = ValidRange(r.Armor, "Armor", 0, CharacterRules.MaxArmor, 0);
        var hpMax = ValidRange(r.HitPointsMax, "HitPointsMax", 1, CharacterRules.MaxSlots, 6);
        var hpMarked = ValidRange(r.HitPointsMarked, "HitPointsMarked", 0, hpMax, 0);
        var stressMax = ValidRange(r.StressMax, "StressMax", 1, CharacterRules.MaxSlots, 6);
        var stressMarked = ValidRange(r.StressMarked, "StressMarked", 0, stressMax, 0);
        var hope = ValidRange(r.Hope, "Hope", 0, CharacterRules.MaxHope, 2);
        if (!ModelState.IsValid)
        {
            return false;
        }

        (c.Name, c.Pronouns, c.Ancestry, c.Community, c.Class, c.Subclass, c.Notes, c.Level) =
            (name, pronouns, ancestry, community, @class, subclass, notes, level);
        (c.Agility, c.Strength, c.Finesse, c.Instinct, c.Presence, c.Knowledge) =
            (agility, strength, finesse, instinct, presence, knowledge);
        (c.Evasion, c.Armor, c.HitPointsMax, c.HitPointsMarked, c.StressMax, c.StressMarked, c.Hope) =
            (evasion, armor, hpMax, hpMarked, stressMax, stressMarked, hope);
        return true;
    }

    private bool Apply(InventoryItem item, SaveInventoryItemRequest r)
    {
        var name = ValidText(r.Name, "Name", CharacterRules.ItemNameMaxLength, required: true);
        var description = ValidText(r.Description, "Description", CharacterRules.ItemDescriptionMaxLength);
        var quantity = ValidRange(r.Quantity, "Quantity", 1, CharacterRules.MaxQuantity, 1);
        if (!ModelState.IsValid)
        {
            return false;
        }

        (item.Name, item.Description, item.Quantity, item.IsEquipped) = (name, description, quantity, r.IsEquipped ?? false);
        return true;
    }
}
