using System.Net;
using System.Net.Http.Json;
using DaggerHeart.Api.Features.Story;

namespace DaggerHeart.Api.Tests;

public sealed class StoryApiTests : ApiTestBase
{
    [Fact]
    public async Task PlayersSeeOnlyVisibleQuestsAndCannotWriteThem()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(player, campaign.InviteCode!);
        var quests = $"/api/campaigns/{campaign.Id}/quests";

        using var hidden = await gm.PostAsJsonAsync(quests, new SaveQuestRequest("The traitor", "Secret", null, false));
        using var shown = await gm.PostAsJsonAsync(quests, new SaveQuestRequest("Find the lighthouse", "", QuestStatus.Active, true));
        var hiddenQuest = (await hidden.Content.ReadFromJsonAsync<QuestResponse>())!;
        var playerList = await player.GetFromJsonAsync<QuestResponse[]>(quests);
        using var playerHidden = await player.GetAsync($"{quests}/{hiddenQuest.Id}");
        using var playerCreate = await player.PostAsJsonAsync(quests, new SaveQuestRequest("Mine", "", null, true));
        var json = await gm.GetStringAsync(quests);

        Assert.Equal("Find the lighthouse", Assert.Single(playerList!).Title);
        Assert.Equal(HttpStatusCode.NotFound, playerHidden.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, playerCreate.StatusCode);
        Assert.Equal(2, (await gm.GetFromJsonAsync<QuestResponse[]>(quests))!.Length);
        Assert.Contains("\"status\":\"active\"", json);

        using var complete = await gm.PutAsJsonAsync($"{quests}/{hiddenQuest.Id}",
            new SaveQuestRequest("The traitor", "Unmasked", QuestStatus.Completed, true));
        Assert.Equal(QuestStatus.Completed, (await complete.Content.ReadFromJsonAsync<QuestResponse>())!.Status);
        Assert.Equal(2, (await player.GetFromJsonAsync<QuestResponse[]>(quests))!.Length);
    }

    [Fact]
    public async Task LoreIsUnlockedForEveryoneOrSelectedPlayersOnly()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var chosen = await CreateAuthenticatedClientAsync(factory, "chosen@example.com");
        using var other = await CreateAuthenticatedClientAsync(factory, "other@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(chosen, campaign.InviteCode!);
        await JoinAsync(other, campaign.InviteCode!);
        var chosenId = await PlayerIdAsync(chosen);
        var lore = $"/api/campaigns/{campaign.Id}/lore";

        using var secret = await gm.PostAsJsonAsync(lore, new SaveLoreRequest("The true king", "...", null, null));
        using var party = await gm.PostAsJsonAsync(lore, new SaveLoreRequest("The old road", "...", LoreVisibility.All, null));
        using var selected = await gm.PostAsJsonAsync(lore, new SaveLoreRequest("A whispered name", "...", LoreVisibility.Selected, [chosenId]));
        var selectedEntry = (await selected.Content.ReadFromJsonAsync<LoreResponse>())!;

        var chosenSees = (await chosen.GetFromJsonAsync<LoreResponse[]>(lore))!;
        var otherSees = (await other.GetFromJsonAsync<LoreResponse[]>(lore))!;
        using var otherDirect = await other.GetAsync($"{lore}/{selectedEntry.Id}");
        var gmSees = (await gm.GetFromJsonAsync<LoreResponse[]>(lore))!;

        Assert.Equal(["A whispered name", "The old road"], chosenSees.Select(e => e.Title));
        Assert.All(chosenSees, e => Assert.Null(e.PlayerIds));
        Assert.All(chosenSees, e => Assert.NotNull(e.UnlockedAt));
        Assert.Equal(["The old road"], otherSees.Select(e => e.Title));
        Assert.Equal(HttpStatusCode.NotFound, otherDirect.StatusCode);
        Assert.Equal(3, gmSees.Length);
        Assert.Equal([chosenId], gmSees.Single(e => e.Id == selectedEntry.Id).PlayerIds);
        Assert.Null(gmSees.Single(e => e.Title == "The true king").UnlockedAt);
    }

    [Fact]
    public async Task LoreRejectsUnknownPlayersAndPlayerWrites()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        using var outsider = await CreateAuthenticatedClientAsync(factory, "outsider@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(player, campaign.InviteCode!);
        var lore = $"/api/campaigns/{campaign.Id}/lore";

        using var stranger = await gm.PostAsJsonAsync(lore,
            new SaveLoreRequest("Secret", "", LoreVisibility.Selected, [await PlayerIdAsync(outsider)]));
        using var empty = await gm.PostAsJsonAsync(lore, new SaveLoreRequest("Secret", "", LoreVisibility.Selected, []));
        using var playerWrite = await player.PostAsJsonAsync(lore, new SaveLoreRequest("Mine", "", LoreVisibility.All, null));

        Assert.Equal(HttpStatusCode.BadRequest, stranger.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, playerWrite.StatusCode);
    }

    [Fact]
    public async Task ChatMessagesArePersistedAndCanBeCaughtUp()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        using var outsider = await CreateAuthenticatedClientAsync(factory, "outsider@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(player, campaign.InviteCode!);
        var messages = $"/api/campaigns/{campaign.Id}/messages";

        using var first = await gm.PostAsJsonAsync(messages, new SendMessageRequest("  Welcome!  "));
        var firstMessage = (await first.Content.ReadFromJsonAsync<ChatMessageResponse>())!;
        using var second = await player.PostAsJsonAsync(messages, new SendMessageRequest("Thanks"));
        using var blank = await player.PostAsJsonAsync(messages, new SendMessageRequest(" "));
        using var outsiderRead = await outsider.GetAsync(messages);
        using var outsiderSend = await outsider.PostAsJsonAsync(messages, new SendMessageRequest("Hi"));

        var history = (await player.GetFromJsonAsync<ChatMessageResponse[]>(messages))!;
        var newer = (await gm.GetFromJsonAsync<ChatMessageResponse[]>($"{messages}?after={firstMessage.Id}"))!;
        var latestOne = (await gm.GetFromJsonAsync<ChatMessageResponse[]>($"{messages}?limit=1"))!;

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal("Welcome!", firstMessage.Body);
        Assert.Equal(["Welcome!", "Thanks"], history.Select(m => m.Body));
        Assert.Equal("Test Player", history[0].SenderName);
        Assert.Equal("Thanks", Assert.Single(newer).Body);
        Assert.Equal("Thanks", Assert.Single(latestOne).Body);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, outsiderRead.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, outsiderSend.StatusCode);
    }
}
