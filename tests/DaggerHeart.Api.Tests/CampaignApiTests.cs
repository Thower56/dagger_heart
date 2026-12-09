using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Campaigns;
using DaggerHeart.Api.Features.Maps;
using DaggerHeart.Api.Features.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DaggerHeart.Api.Tests;

public sealed class CampaignApiTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), $"daggerheart-tests-{Guid.NewGuid():N}");

    public CampaignApiTests()
    {
        Directory.CreateDirectory(directory);
    }

    [Fact]
    public async Task HealthEndpointReturnsOk()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task NewDatabaseHasNoCampaigns()
    {
        using var factory = CreateFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        var campaigns = await client.GetFromJsonAsync<CampaignResponse[]>("/api/campaigns");

        Assert.NotNull(campaigns);
        Assert.Empty(campaigns);
    }

    [Fact]
    public async Task CreatedCampaignIsTrimmedAndCanBeRetrieved()
    {
        using var factory = CreateFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.PostAsJsonAsync("/api/campaigns",
            new CreateCampaignRequest("  Ashen Coast  ", "  A new adventure.  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CampaignResponse>();
        Assert.NotNull(created);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Ashen Coast", created.Name);
        Assert.Equal("A new adventure.", created.Description);
        Assert.Equal(DateTimeKind.Utc, created.CreatedAt.Kind);
        Assert.Equal($"/api/campaigns/{created.Id}", response.Headers.Location?.OriginalString);

        var retrieved = await client.GetFromJsonAsync<CampaignResponse>(response.Headers.Location);
        Assert.Equal(created, retrieved);
    }

    [Fact]
    public async Task CampaignSurvivesApplicationRestart()
    {
        Guid campaignId;
        using (var factory = CreateFactory())
        using (var client = await CreateAuthenticatedClientAsync(factory))
        using (var response = await client.PostAsJsonAsync("/api/campaigns",
            new CreateCampaignRequest("Persistent world", null)))
        {
            response.EnsureSuccessStatusCode();
            var created = await response.Content.ReadFromJsonAsync<CampaignResponse>();
            Assert.NotNull(created);
            campaignId = created.Id;
        }

        using var restartedFactory = CreateFactory();
        using var restartedClient = restartedFactory.CreateClient();
        using var login = await restartedClient.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("test@example.com", "correct horse"));
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        restartedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        var campaigns = await restartedClient.GetFromJsonAsync<CampaignResponse[]>("/api/campaigns");

        Assert.NotNull(campaigns);
        var campaign = Assert.Single(campaigns);
        Assert.Equal(campaignId, campaign.Id);
        Assert.Equal("", campaign.Description);
    }

    [Fact]
    public async Task CampaignListIsOrderedByName()
    {
        using var factory = CreateFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);
        using var first = await client.PostAsJsonAsync("/api/campaigns", new CreateCampaignRequest("Zephyr", ""));
        using var second = await client.PostAsJsonAsync("/api/campaigns", new CreateCampaignRequest("Ashen", ""));
        first.EnsureSuccessStatusCode();
        second.EnsureSuccessStatusCode();

        var campaigns = await client.GetFromJsonAsync<CampaignResponse[]>("/api/campaigns");

        Assert.NotNull(campaigns);
        Assert.Equal(["Ashen", "Zephyr"], campaigns.Select(x => x.Name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyNameReturnsValidationProblemWithoutSaving(string? name)
    {
        await AssertInvalidRequest(new CreateCampaignRequest(name, ""), "Name");
    }

    [Fact]
    public async Task OverlongNameIsRejected()
    {
        await AssertInvalidRequest(new CreateCampaignRequest(new string('n', 101), ""), "Name");
    }

    [Fact]
    public async Task OverlongDescriptionIsRejected()
    {
        await AssertInvalidRequest(new CreateCampaignRequest("Valid name", new string('d', 2001)), "Description");
    }

    [Fact]
    public async Task MaximumFieldLengthsAreAccepted()
    {
        using var factory = CreateFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.PostAsJsonAsync("/api/campaigns",
            new CreateCampaignRequest(new string('n', 100), new string('d', 2000)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task MissingCampaignReturnsNotFound()
    {
        using var factory = CreateFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.GetAsync($"/api/campaigns/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public void StarterRefusesToRunInProduction()
    {
        using var factory = CreateFactory("Production");

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("no authentication", exception.Message);
    }

    [Fact]
    public async Task CreatingCampaignWithoutSignInReturnsUnauthorized()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/campaigns", new CreateCampaignRequest("Ashen", ""));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CampaignCreatorBecomesGm()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var auth = await RegisterAsync(client, "gm@example.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        using var response = await client.PostAsJsonAsync("/api/campaigns", new CreateCampaignRequest("Ashen", ""));
        var created = await response.Content.ReadFromJsonAsync<CampaignResponse>();

        Assert.NotNull(created);
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<CampaignDbContext>();
        var member = await database.CampaignMembers.SingleAsync(x => x.CampaignId == created.Id);
        Assert.Equal(auth.Player.Id, member.PlayerId);
        Assert.Equal(CampaignRole.Gm, member.Role);
    }

    [Fact]
    public async Task RegisterThenLoginReturnsToken()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await RegisterAsync(client, "Player@Example.com");

        using var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(" player@example.com ", "correct horse"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrEmpty(auth.Token));
        Assert.Equal("player@example.com", auth.Player.Email);
    }

    [Fact]
    public async Task WrongPasswordAndUnknownEmailBothReturnUnauthorized()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await RegisterAsync(client, "player@example.com");

        using var wrongPassword = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("player@example.com", "wrong password"));
        using var unknownEmail = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("nobody@example.com", "correct horse"));

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
    }

    [Fact]
    public async Task DuplicateEmailIsRejected()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await RegisterAsync(client, "player@example.com");

        using var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Other", "PLAYER@example.com", "correct horse"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("", "a@example.com", "correct horse", "Name")]
    [InlineData("Ana", "not-an-email", "correct horse", "Email")]
    [InlineData("Ana", "a@example.com", "short", "Password")]
    public async Task InvalidRegistrationIsRejected(string name, string email, string password, string field)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(name, email, password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains(field, problem.Errors.Keys);
    }

    [Fact]
    public async Task MeReturnsSignedInPlayer()
    {
        using var factory = CreateFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        var me = await client.GetFromJsonAsync<PlayerResponse>("/api/auth/me");

        Assert.NotNull(me);
        Assert.Equal("test@example.com", me.Email);
    }

    [Fact]
    public async Task CampaignReadsRequireSignIn()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var list = await client.GetAsync("/api/campaigns");
        using var single = await client.GetAsync($"/api/campaigns/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, single.StatusCode);
    }

    [Fact]
    public async Task NonMembersCannotSeeOrManageCampaign()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var outsider = await CreateAuthenticatedClientAsync(factory, "outsider@example.com");
        var campaign = await CreateCampaignAsync(gm, "Secret world");

        var list = await outsider.GetFromJsonAsync<CampaignResponse[]>("/api/campaigns");
        using var get = await outsider.GetAsync($"/api/campaigns/{campaign.Id}");
        using var members = await outsider.GetAsync($"/api/campaigns/{campaign.Id}/members");
        using var update = await outsider.PutAsJsonAsync($"/api/campaigns/{campaign.Id}",
            new UpdateCampaignRequest("Stolen", ""));

        Assert.NotNull(list);
        Assert.Empty(list);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, members.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
    }

    [Fact]
    public async Task GmSeesInviteCodeAndRoleWhilePlayerDoesNotSeeCode()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");

        Assert.Equal(CampaignRole.Gm, campaign.Role);
        Assert.NotNull(campaign.InviteCode);
        Assert.Equal(CampaignRules.InviteCodeLength, campaign.InviteCode.Length);

        var joined = await JoinAsync(player, campaign.InviteCode);
        Assert.Equal(CampaignRole.Player, joined.Role);
        Assert.Null(joined.InviteCode);

        var playerView = await player.GetFromJsonAsync<CampaignResponse>($"/api/campaigns/{campaign.Id}");
        Assert.NotNull(playerView);
        Assert.Null(playerView.InviteCode);
        Assert.Equal(CampaignRole.Player, playerView.Role);
    }

    [Fact]
    public async Task CampaignRolesAreSerializedAsLowercaseStrings()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory);
        await CreateCampaignAsync(gm, "Ashen");

        var json = await gm.GetStringAsync("/api/campaigns");

        Assert.Contains("\"role\":\"gm\"", json);
    }

    [Fact]
    public async Task JoinAcceptsFormattedCodesAndIsIdempotent()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        var formatted = $" {campaign.InviteCode![..5].ToLowerInvariant()}-{campaign.InviteCode[5..]} ";

        await JoinAsync(player, formatted);
        await JoinAsync(player, campaign.InviteCode);
        var gmRejoin = await JoinAsync(gm, campaign.InviteCode);

        Assert.Equal(CampaignRole.Gm, gmRejoin.Role);
        var members = await gm.GetFromJsonAsync<CampaignMemberResponse[]>($"/api/campaigns/{campaign.Id}/members");
        Assert.NotNull(members);
        Assert.Equal(2, members.Length);
        Assert.Equal(CampaignRole.Gm, members[0].Role);
        Assert.Equal("player@example.com", members[1].Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABCDEFGHJK")]
    [InlineData("too-short")]
    public async Task UnknownInviteCodeReturnsNotFound(string code)
    {
        using var factory = CreateFactory();
        using var player = await CreateAuthenticatedClientAsync(factory);

        using var response = await player.PostAsJsonAsync("/api/campaigns/join", new JoinCampaignRequest(code));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RegeneratingInviteCodeInvalidatesOldCode()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");

        using var regenerate = await gm.PostAsync($"/api/campaigns/{campaign.Id}/invite-code", null);
        var updated = await regenerate.Content.ReadFromJsonAsync<CampaignResponse>();
        using var oldCode = await player.PostAsJsonAsync("/api/campaigns/join", new JoinCampaignRequest(campaign.InviteCode));

        Assert.Equal(HttpStatusCode.OK, regenerate.StatusCode);
        Assert.NotNull(updated);
        Assert.NotEqual(campaign.InviteCode, updated.InviteCode);
        Assert.Equal(HttpStatusCode.NotFound, oldCode.StatusCode);
        await JoinAsync(player, updated.InviteCode!);
    }

    [Fact]
    public async Task PlayersCannotManageCampaign()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(player, campaign.InviteCode!);
        var gmId = (await gm.GetFromJsonAsync<PlayerResponse>("/api/auth/me"))!.Id;

        using var update = await player.PutAsJsonAsync($"/api/campaigns/{campaign.Id}", new UpdateCampaignRequest("Mine", ""));
        using var archive = await player.PostAsync($"/api/campaigns/{campaign.Id}/archive", null);
        using var invite = await player.PostAsync($"/api/campaigns/{campaign.Id}/invite-code", null);
        using var removeGm = await player.DeleteAsync($"/api/campaigns/{campaign.Id}/members/{gmId}");
        var members = await player.GetFromJsonAsync<CampaignMemberResponse[]>($"/api/campaigns/{campaign.Id}/members");

        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, archive.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, invite.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, removeGm.StatusCode);
        Assert.NotNull(members);
        Assert.All(members, m => Assert.Null(m.Email));
    }

    [Fact]
    public async Task GmCanEditCampaign()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory);
        var campaign = await CreateCampaignAsync(gm, "Ashen");

        using var response = await gm.PutAsJsonAsync($"/api/campaigns/{campaign.Id}",
            new UpdateCampaignRequest("  Ashen Coast  ", "  Salt and smoke.  "));
        using var invalid = await gm.PutAsJsonAsync($"/api/campaigns/{campaign.Id}",
            new UpdateCampaignRequest(" ", ""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await gm.GetFromJsonAsync<CampaignResponse>($"/api/campaigns/{campaign.Id}");
        Assert.NotNull(updated);
        Assert.Equal("Ashen Coast", updated.Name);
        Assert.Equal("Salt and smoke.", updated.Description);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task ArchivedCampaignIsReadOnlyAndClosedToNewPlayers()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");

        using var archive = await gm.PostAsync($"/api/campaigns/{campaign.Id}/archive", null);
        var archived = await archive.Content.ReadFromJsonAsync<CampaignResponse>();
        using var edit = await gm.PutAsJsonAsync($"/api/campaigns/{campaign.Id}", new UpdateCampaignRequest("New", ""));
        using var join = await player.PostAsJsonAsync("/api/campaigns/join", new JoinCampaignRequest(campaign.InviteCode));

        Assert.Equal(HttpStatusCode.OK, archive.StatusCode);
        Assert.NotNull(archived?.ArchivedAt);
        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, join.StatusCode);

        using var restore = await gm.PostAsync($"/api/campaigns/{campaign.Id}/restore", null);
        var restored = await restore.Content.ReadFromJsonAsync<CampaignResponse>();
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        Assert.Null(restored?.ArchivedAt);
        await JoinAsync(player, campaign.InviteCode!);
    }

    [Fact]
    public async Task GmCanRemovePlayerAndPlayerCanLeave()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var first = await CreateAuthenticatedClientAsync(factory, "first@example.com");
        using var second = await CreateAuthenticatedClientAsync(factory, "second@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(first, campaign.InviteCode!);
        await JoinAsync(second, campaign.InviteCode!);
        var firstId = (await first.GetFromJsonAsync<PlayerResponse>("/api/auth/me"))!.Id;
        var secondId = (await second.GetFromJsonAsync<PlayerResponse>("/api/auth/me"))!.Id;
        var gmId = (await gm.GetFromJsonAsync<PlayerResponse>("/api/auth/me"))!.Id;

        using var removeOther = await first.DeleteAsync($"/api/campaigns/{campaign.Id}/members/{secondId}");
        using var removed = await gm.DeleteAsync($"/api/campaigns/{campaign.Id}/members/{firstId}");
        using var left = await second.DeleteAsync($"/api/campaigns/{campaign.Id}/members/{secondId}");
        using var gmLeave = await gm.DeleteAsync($"/api/campaigns/{campaign.Id}/members/{gmId}");
        using var afterRemoval = await first.GetAsync($"/api/campaigns/{campaign.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, removeOther.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, gmLeave.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, afterRemoval.StatusCode);
        var members = await gm.GetFromJsonAsync<CampaignMemberResponse[]>($"/api/campaigns/{campaign.Id}/members");
        Assert.Equal(gmId, Assert.Single(members!).PlayerId);
    }

    [Fact]
    public async Task GmCanSoftDeleteCampaign()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        using var newcomer = await CreateAuthenticatedClientAsync(factory, "new@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(player, campaign.InviteCode!);

        using var playerDelete = await player.DeleteAsync($"/api/campaigns/{campaign.Id}");
        using var gmDelete = await gm.DeleteAsync($"/api/campaigns/{campaign.Id}");
        using var get = await gm.GetAsync($"/api/campaigns/{campaign.Id}");
        using var join = await newcomer.PostAsJsonAsync("/api/campaigns/join", new JoinCampaignRequest(campaign.InviteCode));
        using var deleteAgain = await gm.DeleteAsync($"/api/campaigns/{campaign.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, playerDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, gmDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, join.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
        Assert.Empty((await gm.GetFromJsonAsync<CampaignResponse[]>("/api/campaigns"))!);
        Assert.Empty((await player.GetFromJsonAsync<CampaignResponse[]>("/api/campaigns"))!);

        // Soft delete: the row is still in the database.
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<CampaignDbContext>();
        var stored = await database.Campaigns.IgnoreQueryFilters().SingleAsync(x => x.Id == campaign.Id);
        Assert.NotNull(stored.DeletedAt);
    }

    // Smallest valid PNG signature plus padding; the API only inspects the leading bytes.
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5, 6, 7, 8];

    private static MultipartFormDataContent MapForm(byte[] bytes, string fileName, string? name = null)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", fileName);
        if (name is not null)
        {
            form.Add(new StringContent(name), "name");
        }
        return form;
    }

    [Fact]
    public async Task GmCanUploadListAndDownloadMap()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory);
        var campaign = await CreateCampaignAsync(gm, "Ashen");

        using var upload = await gm.PostAsync($"/api/campaigns/{campaign.Id}/maps", MapForm(PngBytes, "world-map.png"));
        var map = await upload.Content.ReadFromJsonAsync<CampaignMapResponse>();
        var maps = await gm.GetFromJsonAsync<CampaignMapResponse[]>($"/api/campaigns/{campaign.Id}/maps");
        using var image = await gm.GetAsync($"/api/campaigns/{campaign.Id}/maps/{map!.Id}/image");

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        Assert.Equal("world-map", map.Name);
        Assert.Equal(map.Id, Assert.Single(maps!).Id);
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await image.Content.ReadAsByteArrayAsync());
        Assert.Contains("nosniff", image.Headers.GetValues("X-Content-Type-Options"));
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { (byte)'<', (byte)'s', (byte)'v', (byte)'g', (byte)'>' })]
    public async Task NonImageMapUploadsAreRejected(byte[] bytes)
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory);
        var campaign = await CreateCampaignAsync(gm, "Ashen");

        using var upload = await gm.PostAsync($"/api/campaigns/{campaign.Id}/maps", MapForm(bytes, "map.png", "World"));

        Assert.Equal(HttpStatusCode.BadRequest, upload.StatusCode);
        Assert.Empty((await gm.GetFromJsonAsync<CampaignMapResponse[]>($"/api/campaigns/{campaign.Id}/maps"))!);
    }

    [Fact]
    public async Task OnlyTheGmCanUseMaps()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        using var outsider = await CreateAuthenticatedClientAsync(factory, "outsider@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(player, campaign.InviteCode!);
        using var upload = await gm.PostAsync($"/api/campaigns/{campaign.Id}/maps", MapForm(PngBytes, "map.png", "World"));
        var map = await upload.Content.ReadFromJsonAsync<CampaignMapResponse>();
        var imageUrl = $"/api/campaigns/{campaign.Id}/maps/{map!.Id}/image";

        using var playerImage = await player.GetAsync(imageUrl);
        using var playerList = await player.GetAsync($"/api/campaigns/{campaign.Id}/maps");
        using var playerUpload = await player.PostAsync($"/api/campaigns/{campaign.Id}/maps", MapForm(PngBytes, "x.png"));
        using var outsiderImage = await outsider.GetAsync(imageUrl);
        using var anonymousImage = await factory.CreateClient().GetAsync(imageUrl);

        Assert.Equal(HttpStatusCode.Forbidden, playerImage.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, playerList.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, playerUpload.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, outsiderImage.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousImage.StatusCode);
    }

    private static async Task<AuthResponse> RegisterAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Test Player", email, "correct horse"));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth;
    }

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(
        WebApplicationFactory<Program> factory, string email = "test@example.com")
    {
        var client = factory.CreateClient();
        var auth = await RegisterAsync(client, email);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }

    private static async Task<CampaignResponse> CreateCampaignAsync(HttpClient client, string name)
    {
        using var response = await client.PostAsJsonAsync("/api/campaigns", new CreateCampaignRequest(name, ""));
        response.EnsureSuccessStatusCode();
        var campaign = await response.Content.ReadFromJsonAsync<CampaignResponse>();
        Assert.NotNull(campaign);
        return campaign;
    }

    private static async Task<CampaignResponse> JoinAsync(HttpClient client, string inviteCode)
    {
        using var response = await client.PostAsJsonAsync("/api/campaigns/join", new JoinCampaignRequest(inviteCode));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var campaign = await response.Content.ReadFromJsonAsync<CampaignResponse>();
        Assert.NotNull(campaign);
        return campaign;
    }

    private async Task AssertInvalidRequest(CreateCampaignRequest request, string field)
    {
        using var factory = CreateFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.PostAsJsonAsync("/api/campaigns", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains(field, problem.Errors.Keys);
        var campaigns = await client.GetFromJsonAsync<CampaignResponse[]>("/api/campaigns");
        Assert.NotNull(campaigns);
        Assert.Empty(campaigns);
    }

    private WebApplicationFactory<Program> CreateFactory(string environment = "Development") =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Campaigns"] =
                        $"Data Source={Path.Combine(directory, "test.db")};Pooling=False",
                    ["Storage:UploadsPath"] = Path.Combine(directory, "uploads")
                }));
        });

    public void Dispose()
    {
        Directory.Delete(directory, recursive: true);
    }
}
