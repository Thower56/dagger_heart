namespace DaggerHeart.Api.Features.Maps;

public sealed class CampaignMap
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public required string Name { get; set; }
    /// <summary>Name of the stored file inside the campaign's upload folder; never a client-supplied name.</summary>
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    /// <summary>Players can see the map only once the GM reveals it.</summary>
    public bool IsRevealed { get; set; }
    public DateTime CreatedAt { get; set; }
}

public static class MapRules
{
    public const int NameMaxLength = 100;
    public const long MaxFileBytes = 20 * 1024 * 1024;
}

public sealed record CampaignMapResponse(Guid Id, string Name, bool IsRevealed, DateTime CreatedAt)
{
    public static CampaignMapResponse From(CampaignMap map) => new(map.Id, map.Name, map.IsRevealed, map.CreatedAt);
}

/// <summary>Partial update: omitted fields keep their current value.</summary>
public sealed record UpdateMapRequest(string? Name, bool? IsRevealed);

public static class MapImageTypes
{
    /// <summary>
    /// Identifies PNG, JPEG, and WebP from the file's first bytes. The client's content type and file
    /// extension are ignored, so a renamed file of another type is rejected.
    /// </summary>
    public static (string ContentType, string Extension)? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return ("image/png", ".png");
        }

        if (header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
        {
            return ("image/jpeg", ".jpg");
        }

        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
        {
            return ("image/webp", ".webp");
        }

        return null;
    }
}

/// <summary>Resolves where uploaded files live. Configure with Storage:UploadsPath; defaults to App_Data/uploads.</summary>
public sealed class UploadStorage(IConfiguration configuration, IHostEnvironment environment)
{
    public string Root { get; } = Path.GetFullPath(
        configuration["Storage:UploadsPath"] is { Length: > 0 } configured
            ? configured
            : Path.Combine(environment.ContentRootPath, "App_Data", "uploads"));

    public string MapDirectory(Guid campaignId) => Path.Combine(Root, "maps", campaignId.ToString("N"));
}
