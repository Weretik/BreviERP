using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers.Staff;
using Counterparties.Application.Features.Customers.Shared.Inputs;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Profile;

namespace Counterparties.Application.Features.Customers.Shared.Responsibles;

/// <summary>
/// Turns the form's «Відповідальний менеджер» into the value the card keeps (CP-002 R-10): only an active staff
/// account; the same account as now keeps its saved name; no account keeps a KeepinCRM name that matched no employee.
/// </summary>
public sealed class CustomerResponsibleChoice(ICustomerStaffLookup staff)
{
    /// <returns>Null when the card keeps its responsible as it is.</returns>
    public async Task<DomainResult<CustomerResponsible>?> ResolveAsync(CustomerResponsibleInput? input, Customer? current,
        CancellationToken cancellationToken)
    {
        if (input is null) return null;
        if (input.UserId is not { } userId)
            return current is { ResponsibleUserId: null } ? null : CustomerResponsible.None;
        if (current?.ResponsibleUserId?.Value == userId) return null;
        var member = await staff.FindActiveAsync(userId, cancellationToken);
        if (member is null) return CustomerErrors.ResponsibleNotFound();
        return CustomerResponsible.Create(new UserId(member.Id), member.Name);
    }
}
