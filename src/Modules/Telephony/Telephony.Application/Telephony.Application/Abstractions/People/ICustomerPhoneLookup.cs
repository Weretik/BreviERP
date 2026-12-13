namespace Telephony.Application.Abstractions.People;

/// <summary>The phones of a client's contacts in «Контрагенти › Клієнти» (TEL-001 D2); adapter over Counterparties.</summary>
public interface ICustomerPhoneLookup
{
    /// <summary>The phone numbers of every contact of the client; null when there is no such client.</summary>
    Task<IReadOnlyList<string>?> FindPhonesAsync(Guid customerPublicId, CancellationToken cancellationToken);
}
