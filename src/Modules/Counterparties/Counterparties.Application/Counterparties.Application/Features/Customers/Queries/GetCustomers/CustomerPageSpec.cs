using Ardalis.Specification;
using Counterparties.Domain.Customers;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
namespace Counterparties.Application.Features.Customers.Queries.GetCustomers;

public sealed class CustomerPageSpec : Specification<Customer, CustomerSummary>
{
    public CustomerPageSpec(CustomerActor actor, string? search, bool? active, int page, int pageSize)
    {
        var digits = search == null ? null : new string(search.Where(char.IsDigit).ToArray());
        Query.AsNoTracking().Where(x => x.MergedIntoId == null && (actor.IsAdmin || x.OwnerId == new BuildingBlocks.Domain.Identifiers.People.UserId(actor.UserId)));
        if (active.HasValue) Query.Where(x => x.Active == active.Value);
        foreach (var pattern in SearchWords.Patterns(search))
            Query.Where(x => EF.Functions.Like(EF.Property<string>(x, SearchWords.Column), pattern, SearchWords.Escape) ||
                x.LegalEntities.Any(e => EF.Functions.Like(EF.Property<string>(e, SearchWords.Column), pattern, SearchWords.Escape)) ||
                x.Aliases.Any(a => EF.Functions.Like(EF.Property<string>(a, SearchWords.Column), pattern, SearchWords.Escape)) ||
                x.Contacts.Any(c => c.Channels.Any(v =>
                EF.Functions.Like(EF.Property<string>(v, SearchWords.Column), pattern, SearchWords.Escape) ||
                (v.Kind == "phone" && digits != null && digits.Length >= 5 && v.NormalizedValue.Contains(digits)))));
        Query.OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.PublicId).Skip((page - 1) * pageSize).Take(pageSize);
        Query.Select(x => new CustomerSummary(x.PublicId, x.Kind, x.DisplayName, x.LegalName, x.TaxIdentity,
            x.OwnerId.Value, x.Active, x.Revision, x.UpdatedAt,
            x.ExternalIdentities.Where(i => i.Source == KeepinCrmClientIdentity.Source && i.Type == KeepinCrmClientIdentity.Type)
                .Select(i => i.ExternalId).FirstOrDefault(),
            x.Contacts.Where(c => c.Active).OrderByDescending(c => c.IsPrimary).Select(c => c.Name).FirstOrDefault(),
            x.Contacts.Where(c => c.Active).SelectMany(c => c.Channels).Where(v => v.Kind == "phone").Select(v => v.Value).ToList(),
            x.KeepinSyncedAt, x.ActivityType, x.EmployeeCount.HasValue ? x.EmployeeCount.Value.Value : null,
            x.ResponsibleName));
    }
}
