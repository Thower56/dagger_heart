using System.Net.Mail;
using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaggerHeart.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(CampaignDbContext database, TokenService tokens) : ControllerBase
{
    // Verified against when the email is unknown so response time doesn't reveal which emails exist.
    private static readonly string DummyHash = PasswordHasher.Hash("not-a-real-password");

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? "";
        var email = NormalizeEmail(request.Email);
        var password = request.Password ?? "";

        if (name.Length is 0 or > AuthRules.NameMaxLength)
        {
            ModelState.AddModelError(nameof(request.Name),
                $"Name must contain 1 to {AuthRules.NameMaxLength} characters.");
        }

        if (!IsValidEmail(email))
        {
            ModelState.AddModelError(nameof(request.Email), "A valid email address is required.");
        }

        if (password.Length < AuthRules.PasswordMinLength || password.Length > AuthRules.PasswordMaxLength)
        {
            ModelState.AddModelError(nameof(request.Password),
                $"Password must contain {AuthRules.PasswordMinLength} to {AuthRules.PasswordMaxLength} characters.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (await database.Players.AnyAsync(x => x.Email == email, cancellationToken))
        {
            return EmailTaken();
        }

        var now = DateTime.UtcNow;
        var player = new Player
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            PasswordHash = PasswordHasher.Hash(password),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            LastLoginAt = now
        };

        database.Players.Add(player);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent registration can win the unique-email race after the check above.
            database.ChangeTracker.Clear();
            if (await database.Players.AsNoTracking().AnyAsync(x => x.Email == email, cancellationToken))
            {
                return EmailTaken();
            }

            throw;
        }

        return Created("/api/auth/me", CreateResponse(player));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var password = request.Password ?? "";

        var player = password.Length <= AuthRules.PasswordMaxLength
            ? await database.Players.SingleOrDefaultAsync(x => x.Email == email && x.DeletedAt == null, cancellationToken)
            : null;

        var valid = PasswordHasher.Verify(password.Length <= AuthRules.PasswordMaxLength ? password : "", player?.PasswordHash ?? DummyHash);
        if (player is null || !valid || !player.IsActive)
        {
            return Problem(title: "Invalid email or password.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var now = DateTime.UtcNow;
        player.LastLoginAt = now;
        player.UpdatedAt = now;
        await database.SaveChangesAsync(cancellationToken);

        return Ok(CreateResponse(player));
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<PlayerResponse>> Me(CancellationToken cancellationToken)
    {
        if (!User.TryGetPlayerId(out var playerId))
        {
            return Unauthorized();
        }

        var player = await database.Players.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == playerId && x.DeletedAt == null, cancellationToken);

        return player is null ? Unauthorized() : Ok(PlayerResponse.From(player));
    }

    private AuthResponse CreateResponse(Player player)
    {
        var (token, expiresAt) = tokens.CreateToken(player);
        return new AuthResponse(token, expiresAt, PlayerResponse.From(player));
    }

    private ActionResult EmailTaken() =>
        Problem(title: "An account with this email already exists.", statusCode: StatusCodes.Status409Conflict);

    private static string NormalizeEmail(string? email) => email?.Trim().ToLowerInvariant() ?? "";

    private static bool IsValidEmail(string email) =>
        email.Length is > 0 and <= AuthRules.EmailMaxLength
        && MailAddress.TryCreate(email, out var address)
        && address.Address == email;
}
