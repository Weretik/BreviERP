using BuildingBlocks.Domain.Identifiers.People;
using Identity.Application.Abstractions.AccessTokens;
using Identity.Domain.Authorization.Roles;
using Identity.Infrastructure.Persistence;

namespace Identity.Infrastructure.Integrations.AspNetIdentity.AccessTokens;

/// <summary>«Доступ через CLI» (CLI-001 D3): the director always; anyone else when the director turned it on.</summary>
internal sealed class CliAccess(AppIdentityDbContext db) : ICliAccess
{
    public Task<bool> AllowsAsync(UserId person, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking()
            .Where(x => x.Id == person.Value)
            .AnyAsync(x => x.CliAccessAllowed || x.UserRoles.Any(r => r.Role.Name == RoleNames.Director), cancellationToken);
}
