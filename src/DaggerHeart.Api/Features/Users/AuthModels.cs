namespace DaggerHeart.Api.Features.Users;

public static class AuthRules
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 254;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
}

public sealed record RegisterRequest(string? Name, string? Email, string? Password);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record PlayerResponse(Guid Id, string Name, string Email)
{
    public static PlayerResponse From(Player player) => new(player.Id, player.Name, player.Email);
}

public sealed record AuthResponse(string Token, DateTime ExpiresAt, PlayerResponse Player);
