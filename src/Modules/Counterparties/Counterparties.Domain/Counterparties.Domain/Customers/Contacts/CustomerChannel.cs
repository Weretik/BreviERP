using System.Net.Mail;
using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.Identifiers;

namespace Counterparties.Domain.Customers.Contacts;

public sealed class CustomerChannel : BaseEntity<CustomerChannelId>
{
    private const int PhoneEndingLength = 9;

    public CustomerContactId ContactId { get; private set; }
    public string Kind { get; private set; } = null!;
    public string Value { get; private set; } = null!;
    public string NormalizedValue { get; private set; } = null!;

    private CustomerChannel() { }

    public static DomainResult<CustomerChannel> Create(string kind, string value)
    {
        if (kind is not ("email" or "phone")) return CustomerErrors.ChannelKindInvalid();
        var required = CustomerText.Required(value, kind == "email" ? 254 : 80, "channels");
        if (required.IsFailure) return required.Error!;
        var text = required.Value;
        if (kind == "email" && (!MailAddress.TryCreate(text, out var email) || email.Address != text))
            return CustomerErrors.EmailInvalid();
        var normalized = kind == "email" ? CustomerText.Normalize(text) : new string(text.Where(char.IsDigit).ToArray());
        if (kind == "phone" && (normalized.Length < 5 || normalized.Length > 20)) return CustomerErrors.PhoneInvalid();
        return new CustomerChannel { Kind = kind, Value = text, NormalizedValue = normalized };
    }

    /// <summary>What two spellings of one phone share: the last nine digits (0XX… and +380XX…), all when there are fewer.</summary>
    public static string PhoneEnding(string digits) =>
        digits.Length <= PhoneEndingLength ? digits : digits[^PhoneEndingLength..];

    /// <summary>This field already holds the other phone or e-mail; a phone field may hold several numbers.</summary>
    internal bool Covers(CustomerChannel other) => Kind == other.Kind && (Kind == "phone"
        ? NormalizedValue.Contains(PhoneEnding(other.NormalizedValue), StringComparison.Ordinal)
        : NormalizedValue == other.NormalizedValue);
}
