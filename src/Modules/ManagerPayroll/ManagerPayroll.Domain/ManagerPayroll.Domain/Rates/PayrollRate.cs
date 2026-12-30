using BuildingBlocks.Domain.Entity;
using ManagerPayroll.Domain.Calculation;

namespace ManagerPayroll.Domain.Rates;

/// <summary>The rates in force from a month until later ones (MPAY-001 R-04): the aggregate root, one per starting month.</summary>
public sealed class PayrollRate : DomainEventSource, IAggregateRoot
{
    private PayrollRate()
    {
    }

    private PayrollRate(PayrollPeriod from, SalaryRates rates, DateTimeOffset now)
    {
        Id = PayrollRateId.New(now);
        From = from;
        Rates = rates;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public PayrollRateId Id { get; private set; }
    public PayrollPeriod From { get; private set; }
    public SalaryRates Rates { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public int Version { get; private set; }

    /// <summary>New rates from a month on; <paramref name="before"/> is what applied to that month until now.</summary>
    public static PayrollRate Create(PayrollPeriod from, SalaryRates rates, SalaryRates before, DateTimeOffset now)
    {
        var created = new PayrollRate(from, rates, now);
        created.Raise(new PayrollRatesChanged(created.Id, from, before, rates));
        return created;
    }

    /// <summary>Other rates from the same month; false when nothing differs.</summary>
    public bool Change(SalaryRates rates, DateTimeOffset now)
    {
        if (Rates == rates) return false;
        var before = Rates;
        Rates = rates;
        UpdatedAt = now;
        Version++;
        Raise(new PayrollRatesChanged(Id, From, before, rates));
        return true;
    }
}
