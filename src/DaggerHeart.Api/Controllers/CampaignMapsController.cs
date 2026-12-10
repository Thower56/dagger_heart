using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Maps;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Controllers;

/// <summary>
/// Campaign maps. The GM uploads and manages them; players see only maps the GM has revealed, since an
/// unrevealed map can give away places the party has not found yet.
/// </summary>
[Route("api/campaigns/{campaignId:guid}/maps")]
public sealed class CampaignMapsController(CampaignDbContext database, UploadStorage storage) : CampaignControllerBase(database)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CampaignMapResponse>>> List(Guid campaignId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var maps = await Visible(campaignId).AsNoTracking()
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        return Ok(maps.Select(CampaignMapResponse.From).ToList());
    }

    [HttpPost]
    [RequestSizeLimit(MapRules.MaxFileBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MapRules.MaxFileBytes + 1024 * 1024)]
    public async Task<ActionResult<CampaignMapResponse>> Upload(
        Guid campaignId, [FromForm] string? name, IFormFile? file, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError("File", "Choose an image file to upload.");
            return ValidationProblem(ModelState);
        }

        if (file.Length > MapRules.MaxFileBytes)
        {
            ModelState.AddModelError("File", $"Map images must be {MapRules.MaxFileBytes / 1024 / 1024} MB or smaller.");
            return ValidationProblem(ModelState);
        }

        var header = new byte[16];
        int read;
        await using (var stream = file.OpenReadStream())
        {
            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        }

        if (MapImageTypes.Detect(header.AsSpan(0, read)) is not var (contentType, extension))
        {
            ModelState.AddModelError("File", "Maps must be PNG, JPEG, or WebP images.");
            return ValidationProblem(ModelState);
        }

        var mapName = name?.Trim() is { Length: > 0 } trimmed ? trimmed : Path.GetFileNameWithoutExtension(file.FileName).Trim();
        if (mapName.Length == 0)
        {
            mapName = "Map";
        }

        if (mapName.Length > MapRules.NameMaxLength)
        {
            ModelState.AddModelError("Name", $"Name must not exceed {MapRules.NameMaxLength} characters.");
            return ValidationProblem(ModelState);
        }

        var map = new CampaignMap
        {
            Id = Guid.NewGuid(),
            CampaignId = campaignId,
            Name = mapName,
            FileName = $"{Guid.NewGuid():N}{extension}",
            ContentType = contentType,
            SizeBytes = file.Length,
            CreatedAt = DateTime.UtcNow
        };

        var directory = storage.MapDirectory(campaignId);
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, map.FileName);
        await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
        {
            await file.CopyToAsync(target, cancellationToken);
        }

        Database.CampaignMaps.Add(map);
        try
        {
            await Database.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            System.IO.File.Delete(path);
            throw;
        }

        return Created($"/api/campaigns/{campaignId}/maps/{map.Id}/image", CampaignMapResponse.From(map));
    }

    [HttpGet("{mapId:guid}/image")]
    public async Task<IActionResult> Image(Guid campaignId, Guid mapId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken) is { } failure)
        {
            return failure;
        }

        var map = await Visible(campaignId).AsNoTracking().SingleOrDefaultAsync(x => x.Id == mapId, cancellationToken);
        var path = map is null ? null : Path.Combine(storage.MapDirectory(campaignId), map.FileName);
        if (map is null || !System.IO.File.Exists(path))
        {
            return NotFound();
        }

        // Private maps must not be stored by shared caches, and the browser must not guess another type.
        Response.Headers.CacheControl = "private, max-age=300";
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path!, map.ContentType);
    }

    [HttpPatch("{mapId:guid}")]
    public async Task<ActionResult<CampaignMapResponse>> Update(Guid campaignId, Guid mapId, UpdateMapRequest request, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        var map = await Database.CampaignMaps.SingleOrDefaultAsync(x => x.Id == mapId && x.CampaignId == campaignId, cancellationToken);
        if (map is null)
        {
            return NotFound();
        }

        if (request.Name is not null)
        {
            map.Name = ValidText(request.Name, "Name", MapRules.NameMaxLength, required: true);
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        map.IsRevealed = request.IsRevealed ?? map.IsRevealed;
        await Database.SaveChangesAsync(cancellationToken);
        return Ok(CampaignMapResponse.From(map));
    }

    [HttpDelete("{mapId:guid}")]
    public async Task<IActionResult> Delete(Guid campaignId, Guid mapId, CancellationToken cancellationToken)
    {
        if (await AuthorizeAsync(campaignId, cancellationToken, gmOnly: true) is { } failure)
        {
            return failure;
        }

        var map = await Database.CampaignMaps.SingleOrDefaultAsync(x => x.Id == mapId && x.CampaignId == campaignId, cancellationToken);
        if (map is null)
        {
            return NotFound();
        }

        Database.CampaignMaps.Remove(map);
        await Database.SaveChangesAsync(cancellationToken);
        // The row is gone, so the file is unreachable even if deleting it fails.
        try
        {
            System.IO.File.Delete(Path.Combine(storage.MapDirectory(campaignId), map.FileName));
        }
        catch (IOException)
        {
        }

        return NoContent();
    }

    private IQueryable<CampaignMap> Visible(Guid campaignId) =>
        Database.CampaignMaps.Where(x => x.CampaignId == campaignId && (IsGm || x.IsRevealed));
}
