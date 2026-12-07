using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Campaigns;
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
        using var client = factory.CreateClient();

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
        using var client = factory.CreateClient();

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

    private static async Task<AuthResponse> RegisterAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Test Player", email, "correct horse"));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth;
    }

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        var auth = await RegisterAsync(client, "test@example.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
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
                        $"Data Source={Path.Combine(directory, "test.db")};Pooling=False"
                }));
        });

    public void Dispose()
    {
        Directory.Delete(directory, recursive: true);
    }
}
