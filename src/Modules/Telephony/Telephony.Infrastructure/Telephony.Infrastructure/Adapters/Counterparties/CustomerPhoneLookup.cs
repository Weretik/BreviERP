using Counterparties.Contracts.Customers;
using Telephony.Application.Abstractions.People;

namespace Telephony.Infrastructure.Adapters.Counterparties;

/// <summary>The client's contact phones from «Контрагенти › Клієнти» through Counterparties.Contracts (TEL-001 D2).</summary>
internal sealed class CustomerPhoneLookup(ICustomerDirectory customers) : ICustomerPhoneLookup
{
    public Task<IReadOnlyList<string>?> FindPhonesAsync(Guid customerPublicId, CancellationToken cancellationToken) =>
        customers.FindPhoneNumbersAsync(customerPublicId, cancellationToken);
}
