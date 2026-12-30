using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers.Staff;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.AcceptLead;
using Counterparties.Application.Features.Customers.Shared.Responsibles;
using Counterparties.Contracts.Customers.Leads;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;

namespace IntegrationTests.Counterparties.Customers.Leads;

/// <summary>Client cards and leads given to them over the real counterparties schema (LEAD-003).</summary>
public abstract class LeadCustomerFixture : CounterpartiesDatabaseFixture
{
    protected static readonly ChangeAuthor Director = ChangeAuthor.Staff(new UserId(1));

    protected static LeadCustomerCard Lead(long id = 41, string company = "Ромашка", string? taxCode = null, long? keepinId = null,
        string[]? phones = null, string[]? emails = null, Guid? requestId = null) =>
        new(id, keepinId, company, taxCode, "Олена", phones ?? ["+380501112233"], emails ?? ["info@site.ua"], 18, 17,
            requestId ?? Guid.NewGuid());

    protected async Task<Result<CustomerDetail>> Accept(LeadCustomerCard lead, Guid? customer = null)
    {
        await using var db = Context();
        return await new AcceptLeadHandler(new CustomerMutationStore(db), new CustomerResponsibleChoice(new Staff()), TimeProvider.System)
            .Handle(new AcceptLeadCommand(customer, lead), default);
    }

    protected async Task<Guid> Card(string name, string? taxCode = null, bool active = true, string? responsible = null,
        params (string Kind, string Value)[] channels)
    {
        await using var db = Context();
        var card = Customer.Create("organization", name, null, taxCode, new UserId(1),
            responsible: responsible is null ? null : CustomerResponsible.Create(new UserId(17), responsible).Value).Value;
        if (channels.Length > 0)
            card.SaveContact(Director, card.Revision, null, "Контакт", null, true, true,
                channels.Select(x => CustomerChannel.Create(x.Kind, x.Value).Value));
        if (!active) card.Revise(Director, card.Revision, card.Kind, name, null, taxCode, false);
        db.Customers.Add(card);
        await db.SaveChangesAsync();
        return card.PublicId;
    }

    private sealed class Staff : ICustomerStaffLookup
    {
        private static readonly CustomerStaffMember[] People = [new(17, "Анастасія"), new(18, "Вадим")];

        public Task<IReadOnlyList<CustomerStaffMember>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CustomerStaffMember>>(People);

        public Task<CustomerStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(People.FirstOrDefault(x => x.Id == userId));
    }
}
