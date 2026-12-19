using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Specs;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;
using Counterparties.Domain.Customers.History;

namespace UnitTests.Counterparties.Customers.History;

/// <summary>
/// The oldest line of «Історія змін» is «Створено картку» at the client's creation date, also for a card created before
/// history was kept or brought from KeepinCRM (Юлія 19.12, item 20).
/// </summary>
[TestFixture]
public sealed class CustomerHistoryOriginLineTests
{
    private static readonly DateTimeOffset Registered = new(2019, 3, 4, 8, 0, 0, TimeSpan.Zero);

    private static CustomerChangeView Line(int day) =>
        new(new DateTimeOffset(2026, 12, day, 10, 15, 0, TimeSpan.Zero), 7, "Юлія", CustomerChangeActions.Changed, null, []);

    [Test]
    public void A_KeepinCRM_card_without_a_created_line_ends_with_its_KeepinCRM_creation_date()
    {
        var (items, total) = CustomerHistoryOriginLine.Add([Line(19), Line(14)], 2, false,
            new CustomerOrigin(Registered, true), 1, 20);

        Assert.Multiple(() =>
        {
            Assert.That(total, Is.EqualTo(3));
            var origin = items[^1];
            Assert.That((origin.Action, origin.OccurredAt, origin.AuthorName, origin.AuthorUserId),
                Is.EqualTo((CustomerChangeActions.Created, Registered, "KeepinCRM", (int?)null)));
            Assert.That(items[0].OccurredAt, Is.EqualTo(Line(19).OccurredAt));
        });
    }

    [Test]
    public void The_origin_line_is_counted_on_every_page_but_shown_only_on_the_page_that_reaches_it()
    {
        var origin = new CustomerOrigin(Registered, false);
        var first = CustomerHistoryOriginLine.Add([Line(19), Line(18)], 3, false, origin, 1, 2);
        var second = CustomerHistoryOriginLine.Add([Line(17)], 3, false, origin, 2, 2);

        Assert.Multiple(() =>
        {
            Assert.That((first.Items.Count, first.Total), Is.EqualTo((2, 4)));
            Assert.That((second.Items.Count, second.Total), Is.EqualTo((2, 4)));
            Assert.That(second.Items[^1].AuthorName, Is.EqualTo(CustomerHistoryOriginLine.UnknownAuthor));
        });
    }

    [Test]
    public void A_card_created_in_Brevi_keeps_its_own_created_line_and_gets_no_second_one()
    {
        var (items, total) = CustomerHistoryOriginLine.Add([Line(19)], 1, true, null, 1, 20);

        Assert.That((items.Count, total), Is.EqualTo((1, 1)));
    }
}
