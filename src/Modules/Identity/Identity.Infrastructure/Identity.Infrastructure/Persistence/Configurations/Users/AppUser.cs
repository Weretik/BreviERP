
namespace Identity.Infrastructure.Persistence.Configurations.Users;

public class AppUser : IdentityUser<int>
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Avatar file key relative to the avatars folder; the URL is built at read time.</summary>
    public string? AvatarPath { get; set; }

    /// <summary>«Доступ через CLI» (CLI-001 D3): set only by the director; the director has it always.</summary>
    public bool CliAccessAllowed { get; set; }
    public virtual ICollection<AppUserRole> UserRoles { get; set; } = new List<AppUserRole>();
}
