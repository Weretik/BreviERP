using BuildingBlocks.Domain.Results;

namespace Counterparties.Domain.Customers.LegalEntities;

/// <summary>Business rule errors of a client's legal entities (CP-004).</summary>
public static class LegalEntityErrors
{
    public static Error NotFound() =>
        Error.NotFound("crm.legal_entity_not_found", "Юрособу не знайдено. Оновіть сторінку.");

    public static Error TooMany() =>
        Error.Validation("crm.legal_entities_too_many",
            $"У клієнта може бути не більше {Customer.MaxLegalEntities} юросіб.", "legalEntities");

    public static Error Duplicate() =>
        Error.Conflict("crm.legal_entity_duplicate", "Така юрособа вже є в цій картці.");

    /// <summary>One code belongs to one client (R-03); the message names the card to open instead.</summary>
    public static Error TaxCodeTaken(string taxCode, string clientName) =>
        Error.Conflict("crm.legal_entity_code_taken",
            $"Код {taxCode} уже записаний у клієнта «{clientName}». Відкрийте ту картку або об'єднайте клієнтів.");

    public static Error TaxCodeInvalid() =>
        Error.Validation("crm.legal_entity_code_invalid",
            "ЄДРПОУ — 8 цифр, ІПН — 10, код платника ПДВ — 12.", "taxCode");

    public static Error IbanInvalid() =>
        Error.Validation("crm.legal_entity_iban_invalid", "IBAN — UA і 27 цифр.", "iban");
}
