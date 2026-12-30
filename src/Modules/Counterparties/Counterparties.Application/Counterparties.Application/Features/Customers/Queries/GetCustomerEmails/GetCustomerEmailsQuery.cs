using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerEmails;

/// <summary>
/// The e-mails of every contact of a client and its KeepinCRM ids, for another module that finds the client's letters
/// (MAIL-001 R-04); null when there is no such card or <paramref name="Actor"/> may not open it.
/// </summary>
public sealed record GetCustomerEmailsQuery(Guid PublicId, CustomerActor Actor) : IQuery<CustomerEmailsRow?>;

/// <param name="Emails">Lower case, without repeats.</param>
public sealed record CustomerEmailsRow(IReadOnlyList<string> KeepinIds, IReadOnlyList<string> Emails);
