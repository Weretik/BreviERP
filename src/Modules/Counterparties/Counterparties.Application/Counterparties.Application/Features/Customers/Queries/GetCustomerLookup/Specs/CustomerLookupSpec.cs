using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerLookup.Specs;

internal class CustomerLookupSpec : Specification<Customer>
{
    public CustomerLookupSpec(GetCustomerLookupQuery query, bool paged) => Filter(Query, query, paged);

    internal static void Filter(ISpecificationBuilder<Customer> builder, GetCustomerLookupQuery query, bool paged)
    {
        builder.AsNoTracking().Where(x => x.MergedIntoId == null);
        if (query.Ids is { } ids)
        {
            var wanted = ids.ToList();
            builder.Where(x => wanted.Contains(x.PublicId));
        }
        else
        {
            if (query.ActiveOnly) builder.Where(x => x.Active);
            foreach (var pattern in SearchWords.Patterns(query.Search))
                builder.Where(x => EF.Functions.Like(EF.Property<string>(x, SearchWords.Column), pattern, SearchWords.Escape) ||
                x.LegalEntities.Any(e => EF.Functions.Like(EF.Property<string>(e, SearchWords.Column), pattern, SearchWords.Escape)) ||
                x.Aliases.Any(a => EF.Functions.Like(EF.Property<string>(a, SearchWords.Column), pattern, SearchWords.Escape)));
        }

        if (!paged) return;
        builder.OrderBy(x => x.DisplayName).ThenBy(x => x.PublicId)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize);
    }
}
