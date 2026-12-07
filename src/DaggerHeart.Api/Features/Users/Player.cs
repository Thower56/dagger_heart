
using DaggerHeart.Api.Features;
namespace DaggerHeart.Api.Features.Users;


public class Player : Base
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; } = false;
    public DateTime LastLoginAt { get; set; }
}
