using BuildingBlocks.Domain.Results;

namespace Counterparties.Domain.Customers.Aliases;

/// <summary>Business rule errors of a client's alternative names (CP-004).</summary>
public static class CustomerAliasErrors
{
    public static Error NotFound() =>
        Error.NotFound("crm.alias_not_found", "Назву не знайдено. Оновіть сторінку.");

    public static Error TooMany() =>
        Error.Validation("crm.aliases_too_many", $"У клієнта може бути не більше {Customer.MaxAliases} інших назв.", "name");

    public static Error Duplicate() =>
        Error.Conflict("crm.alias_duplicate", "Така назва вже є в цій картці.");
}
