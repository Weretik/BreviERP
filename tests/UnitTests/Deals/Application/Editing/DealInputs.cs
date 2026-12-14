using Deals.Application.Features.Deals.Commands.Shared;

namespace UnitTests.Deals.Application.Editing;

/// <summary>Forms of «Нова угода» and «Редагувати» for the tests.</summary>
internal static class DealInputs
{
    public static DealInput Input(Guid? customerId, string title = "Пошиття курток", string? stage = "Нове",
        decimal total = 0m, params DealLineInput[] lines) =>
        new(title, customerId, null, "Продажі", stage, total, "UAH", 0m, "Коментар", null, null, null, lines);

    public static DealLineInput Line(string title = "Куртка", decimal quantity = 2m, decimal price = 450.5m) =>
        new(title, "K-1", quantity, price);
}
