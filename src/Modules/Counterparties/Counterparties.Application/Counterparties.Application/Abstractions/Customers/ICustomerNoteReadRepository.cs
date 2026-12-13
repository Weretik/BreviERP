using Ardalis.Specification;
using Counterparties.Domain.Customers.Notes;

namespace Counterparties.Application.Abstractions.Customers;

/// <summary>Reads the notes of client cards (CP-002 R-07); they change only through the client root.</summary>
public interface ICustomerNoteReadRepository : IReadRepositoryBase<CustomerNote>;
