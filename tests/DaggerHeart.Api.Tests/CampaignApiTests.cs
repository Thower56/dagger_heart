using System.Net;
using System.Net.Http.Json;
using DaggerHeart.Api.Features.Campaigns;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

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
        using var client = factory.CreateClient();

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
        using (var client = factory.CreateClient())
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
        using var client = factory.CreateClient();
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
        using var client = factory.CreateClient();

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

    private async Task AssertInvalidRequest(CreateCampaignRequest request, string field)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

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
