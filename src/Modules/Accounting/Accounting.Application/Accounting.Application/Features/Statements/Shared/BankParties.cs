using Accounting.Application.Abstractions;
using Accounting.Domain.Categories;
using Accounting.Domain.Counterparties;
using Accounting.Domain.Ledger;
using Accounting.Domain.Statements;
using BuildingBlocks.Domain.Identifiers.People;

namespace Accounting.Application.Features.Statements.Shared;

/// <summary>A recognised counterparty and the category it puts on bank lines (only a confirmed one with auto-apply).</summary>
internal sealed record BankParty(CounterpartyState State, FinanceCategory? AutoCategory)
{
    public FinanceCategoryId? CategoryFor(CategoryDirection? type) =>
        AutoCategory is { Active: true, Scope: LedgerScope.Current } category && category.Direction == type
            ? category.Id
            : null;
}

/// <summary>Counterparties a line can be matched with: finance ones of this module, clients and suppliers.</summary>
internal sealed class BankParties
{
    private readonly Dictionary<string, BankParty> byCode = [];
    private readonly HashSet<string> ambiguous = [];
    private readonly Dictionary<string, BankParty> byIban = [];
    private readonly Dictionary<string, BankParty> byName = [];

    public static async Task<BankParties> LoadAsync(IAccountingDbContext db, IAccountingCustomerReader customers,
        IAccountingSupplierReader suppliers, IReadOnlyList<BankStatementLine> lines, CancellationToken cancellationToken)
    {
        var result = new BankParties();
        var financial = await db.Counterparties.AsNoTracking().Where(x => x.Active && x.MergedIntoId == null)
            .OrderByDescending(x => x.Verified).ThenBy(x => x.Name).ToListAsync(cancellationToken);
        var categoryIds = financial.Where(x => x.AutoApplyCategory && x.DefaultCategoryId != null)
            .Select(x => x.DefaultCategoryId!.Value).Distinct().ToList();
        var categories = await db.Categories.AsNoTracking().Where(x => categoryIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        BankParty Of(FinanceCounterparty x) => new(x.State,
            x is { AutoApplyCategory: true, Verified: true, DefaultCategoryId: { } id } ? categories.GetValueOrDefault(id) : null);

        var codes = lines.Select(x => x.Edrpou).Where(x => x.Length > 0).Distinct().ToList();
        foreach (var x in financial.Where(x => x.Edrpou.Length > 0)) result.byCode.TryAdd(x.Edrpou, Of(x));
        if (codes.Count > 0)
            foreach (var owners in (await customers.FindByTaxIdsAsync(codes, cancellationToken)).GroupBy(x => x.TaxId.Trim()))
                if (owners.DistinctBy(x => x.Id).Count() == 1)
                    result.byCode.TryAdd(owners.Key, External(CounterpartyKind.Client, owners.First()));
                else if (!result.byCode.ContainsKey(owners.Key)) result.ambiguous.Add(owners.Key);
        if (codes.Count > 0)
            foreach (var supplier in (await suppliers.ListAsync(cancellationToken)).Where(x => x.Active && x.TaxId.Length > 0))
                result.byCode.TryAdd(supplier.TaxId.Trim(), External(CounterpartyKind.Supplier, supplier));

        foreach (var x in financial.Where(x => x.Iban.Length > 0)) result.byIban.TryAdd(x.Iban, Of(x));
        foreach (var x in financial)
            foreach (var name in new[] { x.Name, x.BankName }.Concat(x.Details.AliasList))
                if (Key(name) is { Length: > 0 } key) result.byName.TryAdd(key, Of(x));
        return result;
    }

    /// <summary>By ЄДРПОУ, then IBAN, then the bank name (or, in a card statement without one, the description).</summary>
    public BankParty? Find(BankStatementLine line) => IsAmbiguous(line) ? null :
        (line.Edrpou.Length > 0 ? byCode.GetValueOrDefault(line.Edrpou) : null)
        ?? (line.Iban.Length > 0 ? byIban.GetValueOrDefault(line.Iban) : null)
        ?? byName.GetValueOrDefault(Key(line.BankName.Length > 0 ? line.BankName : line.Purpose));

    /// <summary>The code belongs to several clients (old duplicate cards): a person must choose (CP-004 R-04).</summary>
    public bool IsAmbiguous(BankStatementLine line) => ambiguous.Contains(line.Edrpou);

    private static BankParty External(CounterpartyKind kind, AccountingParty party) =>
        new(new CounterpartyState(CounterpartyLink.Of(kind, party.Id).Value, party.Name, party.Active, Verified: true)
        {
            LegalEntity = party.LegalEntity is { } x
                          && CounterpartyLegalEntity.Create(new CustomerLegalEntityId(x.Id), x.Name, x.TaxCode) is { IsSuccess: true } entity
                ? entity.Value
                : null,
        }, null);

    private static string Key(string text) => FinanceText.Name(text).ToLowerInvariant();
}
