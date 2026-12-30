using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months.Payouts;

namespace UnitTests.ManagerPayroll.Domain;

/// <summary>Deals and payouts of the domain tests.</summary>
internal static class SalaryDeals
{
    public static readonly DateTimeOffset Now = new(2026, 12, 5, 8, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = new(2026, 12, 5);
    public static readonly UserId Nastia = new(3);

    public static PayrollPeriod Period(string value = "2026-11") => PayrollPeriod.Create(value).Value;

    public static SalaryDeal Deal(decimal total, decimal retro = 0) => new(new DealId(Guid.CreateVersion7()), "Кітелі", "ТОВ Діксон",
        new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 3), total, retro);

    public static PayoutOrder Order(decimal expected, params SalaryDeal[] deals) => new(Nastia, "Настя", SalaryRates.Default,
        deals, expected, Today, Today, "director@example.com", RequestKey.Create(Guid.NewGuid(), new string('a', 64)));
}
