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
/// <summary>Each test class gets its own temporary SQLite database and upload folder.</summary>
public abstract class ApiTestBase : IDisposable
{
    protected readonly string directory = Path.Combine(Path.GetTempPath(), $"daggerheart-tests-{Guid.NewGuid():N}");

    protected ApiTestBase()
    {
        Directory.CreateDirectory(directory);
    }

    protected static async Task<Guid> PlayerIdAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PlayerResponse>("/api/auth/me"))!.Id;

    protected static async Task<AuthResponse> RegisterAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Test Player", email, "correct horse"));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth;
    }

    protected static async Task<HttpClient> CreateAuthenticatedClientAsync(
        WebApplicationFactory<Program> factory, string email = "test@example.com")
    {
        var client = factory.CreateClient();
        var auth = await RegisterAsync(client, email);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }

    protected static async Task<CampaignResponse> CreateCampaignAsync(HttpClient client, string name)
    {
        using var response = await client.PostAsJsonAsync("/api/campaigns", new CreateCampaignRequest(name, ""));
        response.EnsureSuccessStatusCode();
        var campaign = await response.Content.ReadFromJsonAsync<CampaignResponse>();
        Assert.NotNull(campaign);
        return campaign;
    }

    protected static async Task<CampaignResponse> JoinAsync(HttpClient client, string inviteCode)
    {
        using var response = await client.PostAsJsonAsync("/api/campaigns/join", new JoinCampaignRequest(inviteCode));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var campaign = await response.Content.ReadFromJsonAsync<CampaignResponse>();
        Assert.NotNull(campaign);
        return campaign;
    }

    protected WebApplicationFactory<Program> CreateFactory(string environment = "Development") =>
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
        GC.SuppressFinalize(this);
    }
}
