using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DaggerHeart.Api.Features.Maps;

namespace DaggerHeart.Api.Tests;

public sealed class MapApiTests : ApiTestBase
{
    // A PNG signature plus padding; the API only inspects the leading bytes.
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

    private static async Task<CampaignMapResponse> UploadAsync(HttpClient gm, Guid campaignId, string name = "World")
    {
        using var upload = await gm.PostAsync($"/api/campaigns/{campaignId}/maps", MapForm(PngBytes, "map.png", name));
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        return (await upload.Content.ReadFromJsonAsync<CampaignMapResponse>())!;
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
        Assert.False(map.IsRevealed);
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
    public async Task PlayersSeeOnlyRevealedMapsAndCannotManageThem()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory, "gm@example.com");
        using var player = await CreateAuthenticatedClientAsync(factory, "player@example.com");
        using var outsider = await CreateAuthenticatedClientAsync(factory, "outsider@example.com");
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        await JoinAsync(player, campaign.InviteCode!);
        var map = await UploadAsync(gm, campaign.Id);
        var mapUrl = $"/api/campaigns/{campaign.Id}/maps/{map.Id}";

        // Hidden: players cannot list or download it, or tell it exists.
        Assert.Empty((await player.GetFromJsonAsync<CampaignMapResponse[]>($"/api/campaigns/{campaign.Id}/maps"))!);
        using (var hidden = await player.GetAsync($"{mapUrl}/image"))
        {
            Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        }

        using var reveal = await gm.PatchAsJsonAsync(mapUrl, new UpdateMapRequest(null, true));
        Assert.Equal(HttpStatusCode.OK, reveal.StatusCode);

        var visible = await player.GetFromJsonAsync<CampaignMapResponse[]>($"/api/campaigns/{campaign.Id}/maps");
        using var image = await player.GetAsync($"{mapUrl}/image");
        using var playerUpload = await player.PostAsync($"/api/campaigns/{campaign.Id}/maps", MapForm(PngBytes, "x.png"));
        using var playerPatch = await player.PatchAsJsonAsync(mapUrl, new UpdateMapRequest("Mine", null));
        using var playerDelete = await player.DeleteAsync(mapUrl);
        using var outsiderImage = await outsider.GetAsync($"{mapUrl}/image");
        using var anonymousImage = await factory.CreateClient().GetAsync($"{mapUrl}/image");

        Assert.Equal(map.Id, Assert.Single(visible!).Id);
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, playerUpload.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, playerPatch.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, playerDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, outsiderImage.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousImage.StatusCode);
    }

    [Fact]
    public async Task GmCanRenameAndDeleteMap()
    {
        using var factory = CreateFactory();
        using var gm = await CreateAuthenticatedClientAsync(factory);
        var campaign = await CreateCampaignAsync(gm, "Ashen");
        var map = await UploadAsync(gm, campaign.Id);
        var mapUrl = $"/api/campaigns/{campaign.Id}/maps/{map.Id}";

        using var rename = await gm.PatchAsJsonAsync(mapUrl, new UpdateMapRequest("  The Ashen Coast  ", null));
        var renamed = await rename.Content.ReadFromJsonAsync<CampaignMapResponse>();
        using var blank = await gm.PatchAsJsonAsync(mapUrl, new UpdateMapRequest(" ", null));
        using var delete = await gm.DeleteAsync(mapUrl);
        using var image = await gm.GetAsync($"{mapUrl}/image");

        Assert.Equal("The Ashen Coast", renamed!.Name);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, image.StatusCode);
        Assert.Empty(Directory.GetFiles(Path.Combine(directory, "uploads", "maps", campaign.Id.ToString("N"))));
    }
}
