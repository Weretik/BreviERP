using Accounting.Contracts.Receivables;

namespace UnitTests.Accounting.Receivables;

/// <summary>Deal sums of «Угоди» kept in memory: each deal has its Kyiv opening day, sum and whether it failed.</summary>
internal sealed class FakeCustomerDealTotals : ICustomerDealTotals
{
    public List<(Guid Customer, DateOnly Opened, decimal Amount, bool Failed)> Deals { get; } = [];

    public Task<CustomerDealTotals> ReadAsync(Guid customerPublicId, DateOnly? from, CancellationToken cancellationToken)
    {
        var mine = Deals.Where(x => x.Customer == customerPublicId && !x.Failed).ToList();
        var counted = mine.Where(x => from is null || x.Opened >= from).ToList();
        var left = mine.Except(counted).ToList();
        return Task.FromResult(new CustomerDealTotals(counted.Count, counted.Sum(x => x.Amount), left.Count,
            left.Sum(x => x.Amount)));
    }
}
