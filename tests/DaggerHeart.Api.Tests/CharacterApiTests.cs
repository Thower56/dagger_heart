using System.Net;
using System.Net.Http.Json;
using DaggerHeart.Api.Features.Characters;
using Microsoft.AspNetCore.Http;

namespace DaggerHeart.Api.Tests;

public sealed class CharacterApiTests : ApiTestBase
{
    private static SaveCharacterRequest Sheet(string name, int hpMarked = 0, int agility = 1) => new(
        name, "she/her", "Elf", "Wildborne", "Ranger", "Beastbound", 1,
        agility, 0, 1, 2, -1, 0, 10, 3, 6, hpMarked, 6, 0, 2, "");

    private async Task<(HttpClient Gm, HttpClient Owner, HttpClient Other, Guid CampaignId)> PartyAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory)
    {
        var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        var owner = await CreateAuthenticatedClientAsync(factory, "owner@example.com");
        var other = await CreateAuthenticatedClientAsync(factory, "other@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(owner, campaign.InviteCode!);
        await JoinAsync(other, campaign.InviteCode!);
        return (gm, owner, other, campaign.Id);
    }

    private static async Task<CharacterResponse> CreateCharacterAsync(HttpClient client, Guid campaignId, string name)
    {
        using var response = await client.PostAsJsonAsync($"/api/campaigns/{campaignId}/characters", Sheet(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CharacterResponse>())!;
    }

    [Fact]
    public async Task OwnerAndGmSeeFullSheetOthersSeeSummary()
    {
        using var factory = CreateFactory();
        var (gm, owner, other, campaignId) = await PartyAsync(factory);
        var character = await CreateCharacterAsync(owner, campaignId, "  Kestrel  ");
        var url = $"/api/campaigns/{campaignId}/characters/{character.Id}";

        var summaries = await other.GetFromJsonAsync<CharacterSummaryResponse[]>($"/api/campaigns/{campaignId}/characters");
        using var otherFull = await other.GetAsync(url);
        var gmFull = await gm.GetFromJsonAsync<CharacterResponse>(url);

        Assert.Equal("Kestrel", character.Name);
        Assert.Equal(await PlayerIdAsync(owner), character.OwnerPlayerId);
        Assert.Equal("Kestrel", Assert.Single(summaries!).Name);
        Assert.Equal(HttpStatusCode.Forbidden, otherFull.StatusCode);
        Assert.Equal(1, gmFull!.Agility);
        gm.Dispose(); owner.Dispose(); other.Dispose();
    }

    [Fact]
    public async Task OnlyOwnerOrGmCanEditAndEachPlayerHasOneCharacter()
    {
        using var factory = CreateFactory();
        var (gm, owner, other, campaignId) = await PartyAsync(factory);
        var character = await CreateCharacterAsync(owner, campaignId, "Kestrel");
        var url = $"/api/campaigns/{campaignId}/characters/{character.Id}";

        using var ownerEdit = await owner.PutAsJsonAsync(url, Sheet("Kestrel", hpMarked: 2));
        using var gmEdit = await gm.PutAsJsonAsync(url, Sheet("Kestrel", hpMarked: 3));
        using var otherEdit = await other.PutAsJsonAsync(url, Sheet("Stolen"));
        using var otherDelete = await other.DeleteAsync(url);
        using var second = await owner.PostAsJsonAsync($"/api/campaigns/{campaignId}/characters", Sheet("Again"));

        Assert.Equal(HttpStatusCode.OK, ownerEdit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, gmEdit.StatusCode);
        Assert.Equal(3, (await gmEdit.Content.ReadFromJsonAsync<CharacterResponse>())!.HitPointsMarked);
        Assert.Equal(HttpStatusCode.Forbidden, otherEdit.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, otherDelete.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        gm.Dispose(); owner.Dispose(); other.Dispose();
    }

    [Theory]
    [InlineData(7, 0, "HitPointsMarked")]   // more damage marked than slots
    [InlineData(0, 6, "Agility")]           // trait above +5
    public async Task CharacterChangesAreValidatedOnTheServer(int hpMarked, int agility, string field)
    {
        using var factory = CreateFactory();
        var (gm, owner, other, campaignId) = await PartyAsync(factory);
        var character = await CreateCharacterAsync(owner, campaignId, "Kestrel");

        using var response = await owner.PutAsJsonAsync($"/api/campaigns/{campaignId}/characters/{character.Id}",
            Sheet("Kestrel", hpMarked, agility));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Contains(field, problem!.Errors.Keys);
        var unchanged = await owner.GetFromJsonAsync<CharacterResponse>($"/api/campaigns/{campaignId}/characters/{character.Id}");
        Assert.Equal(0, unchanged!.HitPointsMarked);
        gm.Dispose(); owner.Dispose(); other.Dispose();
    }

    [Fact]
    public async Task InventoryBelongsToTheOwnerAndGm()
    {
        using var factory = CreateFactory();
        var (gm, owner, other, campaignId) = await PartyAsync(factory);
        var character = await CreateCharacterAsync(owner, campaignId, "Kestrel");
        var items = $"/api/campaigns/{campaignId}/characters/{character.Id}/items";

        using var add = await owner.PostAsJsonAsync(items, new SaveInventoryItemRequest("Rope", "50 feet", 1, false));
        var rope = (await add.Content.ReadFromJsonAsync<InventoryItemResponse>())!;
        using var gmGift = await gm.PostAsJsonAsync(items, new SaveInventoryItemRequest("Healing potion", "", 2, false));
        using var update = await owner.PutAsJsonAsync($"{items}/{rope.Id}", new SaveInventoryItemRequest("Rope", "50 feet", 3, true));
        using var zero = await owner.PutAsJsonAsync($"{items}/{rope.Id}", new SaveInventoryItemRequest("Rope", "", 0, false));
        using var otherRead = await other.GetAsync(items);
        using var otherAdd = await other.PostAsJsonAsync(items, new SaveInventoryItemRequest("Stolen", "", 1, false));
        var list = await owner.GetFromJsonAsync<InventoryItemResponse[]>(items);
        using var remove = await owner.DeleteAsync($"{items}/{rope.Id}");

        Assert.Equal(HttpStatusCode.Created, add.StatusCode);
        Assert.Equal(HttpStatusCode.Created, gmGift.StatusCode);
        var updated = (await update.Content.ReadFromJsonAsync<InventoryItemResponse>())!;
        Assert.Equal((3, true), (updated.Quantity, updated.IsEquipped));
        Assert.Equal(HttpStatusCode.BadRequest, zero.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, otherRead.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, otherAdd.StatusCode);
        Assert.Equal(["Healing potion", "Rope"], list!.Select(i => i.Name));
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        gm.Dispose(); owner.Dispose(); other.Dispose();
    }

    [Fact]
    public async Task NonMembersCannotReachCharacters()
    {
        using var factory = CreateFactory();
        var (gm, owner, other, campaignId) = await PartyAsync(factory);
        using var outsider = await CreateAuthenticatedClientAsync(factory, "outsider@example.com");
        await CreateCharacterAsync(owner, campaignId, "Kestrel");

        using var list = await outsider.GetAsync($"/api/campaigns/{campaignId}/characters");
        using var create = await outsider.PostAsJsonAsync($"/api/campaigns/{campaignId}/characters", Sheet("Intruder"));

        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, create.StatusCode);
        gm.Dispose(); owner.Dispose(); other.Dispose();
    }
}
