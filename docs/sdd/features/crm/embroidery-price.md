# «Менеджер сервісу»: embroidery price

**Implemented:** stage 1 of [EMB-001](../../specs/crm/005-embroidery-price/README.md) (2026-11-04). «Ціна вишивки» computes the cost and one price «Ціна» with a 100 % markup (R-17, 2026-12-13; before it two categories «Категорія 1», «Категорія 2», and before 2026-11-08 «Опт», «Стандарт», «Терміново»; saved calculations keep their old names and prices) of an embroidery on a garment or of chevrons, with the repeat price and the cut layout of stabilizer and fabric. Prices need «Ціна вишивки» (`embroidery`); the cost and «Налаштування» need «Ціна вишивки: собівартість і налаштування» (`embroidery-settings`, Director and Admin by default; [ACC-002](../../specs/identity/002-access-rights/README.md) R-02). The embroiderer's rate comes from «Параметри ціноутворення». Stage 2 adds «Збережені»: a saved calculation keeps its form, frozen rates and result, with an optional client, search by name, client or «ВШ-0042»; deleting one needs the delete action of «Ціна вишивки». Saving keeps one chosen category and its price (`Category`; an older calculation stands for «Стандарт», shown as «Категорія 1»). «Додати в КП» puts a saved calculation into a КП as one Embroidery row with that price in all three tiers. «Імпорт архіву» (Director and Admin) moves the old calculator's saved calculations with their dates, authors and old rates, checking that each gives its old prices. Stage 4: «Макет» — a photo of the design from «Медіа» on a saved calculation, which the workshop sees in the order; the photo cannot be deleted while used.

Client card ([CARD-001](../../specs/crm/008-counterparty-cards/README.md)): the saved calculations list takes `customerPublicId`, `from` and `to` (creation date, Kyiv days).

## Code structure

```text
src/Modules/Crm/
  Crm.Domain/Crm.Domain/Embroidery/
    Calculation/EmbroideryCalculator.cs   the formula (pure)
    Calculation/EmbroideryCutLayout.cs    blanks across a roll, rows, charge
    Calculation/Rational.cs               exact fractions, half-up rounding
    Calculation/EmbroideryInput.cs, EmbroideryResult.cs
    Settings/EmbroiderySettings.cs        singleton record with Version
    Settings/EmbroiderySettingsContent.cs rates, markups, materials, hoops, extra costs
    Settings/EmbroiderySettingsRules.cs, EmbroiderySettingsDefaults.cs
    Saved/EmbroiderySavedCalculation.cs   saved record, number «ВШ-0042», name rule
    Saved/EmbroideryRateSnapshot.cs       stitch rate + settings content at saving
  Crm.Application/Crm.Application/Abstractions/Embroidery/  IEmbroideryStore, IEmbroideryStitchRateReader (pricing parameter), IEmbroideryMediaReader
  Crm.Application/Crm.Application/Features/Embroidery/
    Queries/                              GetEmbroideryForm CalculateEmbroidery GetEmbroiderySettings
                                          GetEmbroideryCalculations GetEmbroideryCalculation («Збережені») GetEmbroideryMockupUsages (for «Медіа»)
    Commands/                             SaveEmbroiderySettings SaveEmbroideryCalculation DeleteEmbroideryCalculation
                                          ImportEmbroideryArchive («Імпорт архіву» of the old calculator) SetEmbroideryMockup («Макет»)
    Shared/Access/                        EmbroideryActor (`access:embroidery-settings:view` sees cost), messages
    Shared/                               EmbroideryPricing (shared by calculate and save), responses, Mapping/, Validation/
  Crm.Application/Crm.Application/Features/Quotes/
    Commands/AddEmbroideryToQuote/        «Додати в КП» command
    Shared/Embroidery/QuoteEmbroideryItems.cs  saved calculation → КП item, kept on save
  Crm.Infrastructure/.../Persistence/Configurations/Embroidery/  settings row, saved calculations
  Crm.Api/Crm.Api/Endpoints/Embroidery/  /api/crm/embroidery (EmbroideryEndpoints, one <UseCase>/ folder per use case; actor from Access/EmbroideryActorClaims)
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Adapters/Reference/EmbroideryStitchRateReader.cs  Reference.Contracts adapter
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Adapters/Media/EmbroideryMediaReader.cs        Media.Contracts adapter for «Макет»
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Contracts/Embroidery/EmbroideryCalculationReader.cs  Crm.Contracts IEmbroideryCalculationReader: saved calculations for the workshop and «Медіа»
```

[API contract](../../contracts/openapi.json), [database ownership](../../architecture/data-model/crm.md).

## Tests

- `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Crm.Embroidery"` — specification examples, rounding, missing rates, validators, Manager response.
- `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter EmbroideryPersistenceTests` — settings and calculation over PostgreSQL (`BREVIERP_CRM_TEST_CONNECTION`).
- `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter EmbroiderySavedPersistenceTests` — saved calculations keep their rates, search, delete rights, «Макет».
- `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter EmbroideryArchivePersistenceTests` — old archive: check, import once, refuse different prices.
- `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter QuoteEmbroideryPersistenceTests` and `dotnet test tests/UnitTests/UnitTests.csproj --filter QuoteEmbroideryTests` — «Додати в КП».
