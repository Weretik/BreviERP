using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Shipping.Domain.Shipments;
using Shipping.Domain.Shipments.Events;
using Shipping.Domain.Shipments.Tracking;

namespace UnitTests.Shipping.Domain;

/// <summary>Shipments with a Nova Poshta waybill and their status (SHP-001 R-03 – R-05).</summary>
public sealed class ShipmentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 19);

    internal static WaybillNumber Waybill(string value = "20450123456789") => WaybillNumber.Create(value).Value;

    internal static ShipmentDetails Details(int seats = 1, DateOnly? sentOn = null) =>
        ShipmentDetails.Create(sentOn ?? Today, seats, null, Today).Value;

    internal static Shipment New(string waybill = "20450123456789") =>
        Shipment.Create(new CustomerId(5), Waybill(waybill), Details(), AddressBookTests.Branch(), null, Now);

    [TestCase("20450123456789")]
    [TestCase("20 4501 2345 6789")]
    [TestCase("2045-0123-4567-89")]
    public void A_waybill_is_fourteen_digits_with_spaces_and_dashes_dropped(string input) =>
        Assert.That(WaybillNumber.Create(input).Value.Value, Is.EqualTo("20450123456789"));

    [TestCase("")]
    [TestCase("2045012345678")]
    [TestCase("204501234567890")]
    [TestCase("2045012345678a")]
    public void Other_waybills_are_refused(string input) =>
        Assert.That(WaybillNumber.Create(input).Error, Is.EqualTo(ShipmentErrors.WaybillInvalid));

    [Test]
    public void Details_check_the_date_the_seats_and_the_comment()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ShipmentDetails.Create(Today.AddDays(1), 1, null, Today).Error, Is.EqualTo(ShipmentErrors.SentInFuture));
            Assert.That(ShipmentDetails.Create(Today, 0, null, Today).Error, Is.EqualTo(ShipmentErrors.SeatsInvalid));
            Assert.That(ShipmentDetails.Create(Today, 100, null, Today).Error, Is.EqualTo(ShipmentErrors.SeatsInvalid));
            Assert.That(ShipmentDetails.Create(Today, 1, new string('a', 501), Today).Error, Is.EqualTo(ShipmentErrors.CommentTooLong));
            Assert.That(ShipmentDetails.Create(Today, 2, " крихке ", Today).Value.Comment, Is.EqualTo("крихке"));
        });
    }

    [Test]
    public void A_new_shipment_is_not_checked_yet_and_is_recorded_for_the_journal()
    {
        var shipment = New();

        Assert.Multiple(() =>
        {
            Assert.That((shipment.WaybillNumber, shipment.State, shipment.CheckedAt),
                Is.EqualTo(("20450123456789", TrackingState.NotChecked, (DateTimeOffset?)null)));
            Assert.That(Events(shipment).Single().Kind, Is.EqualTo(ShipmentChange.Added));
        });
    }

    [Test]
    public void A_status_is_applied_once_and_the_check_time_always_moves()
    {
        var shipment = New();
        var status = new WaybillStatus("7", "Прибув у відділення", new DateOnly(2026, 12, 20), null);

        var first = shipment.ApplyStatus(status, Now.AddHours(1));
        var repeat = shipment.ApplyStatus(status, Now.AddHours(2));

        Assert.Multiple(() =>
        {
            Assert.That((first, repeat), Is.EqualTo((true, false)));
            Assert.That((shipment.State, shipment.StatusText, shipment.ScheduledOn, shipment.CheckedAt, shipment.Version),
                Is.EqualTo((TrackingState.AtBranch, "Прибув у відділення", (DateOnly?)new DateOnly(2026, 12, 20),
                    (DateTimeOffset?)Now.AddHours(2), 1)));
        });
    }

    [Test]
    public void A_received_shipment_is_final_and_cannot_be_changed()
    {
        var shipment = New();
        shipment.ApplyStatus(new WaybillStatus("9", "Відправлення отримано", null, Now), Now);

        Assert.Multiple(() =>
        {
            Assert.That(shipment.IsFinal, Is.True);
            Assert.That(shipment.NeedsTracking(Today), Is.False);
            Assert.That(shipment.Edit(Waybill(), Details(2), AddressBookTests.Branch(), Now).Error,
                Is.EqualTo(ShipmentErrors.Received));
        });
    }

    [Test]
    public void A_new_waybill_number_forgets_the_old_status()
    {
        var shipment = New();
        shipment.ApplyStatus(new WaybillStatus("5", "Прямує до міста", null, null), Now);

        var changed = shipment.Edit(Waybill("59000123456789"), Details(), AddressBookTests.Branch(), Now.AddHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(changed.Value, Is.True);
            Assert.That((shipment.State, shipment.StatusCode, shipment.CheckedAt),
                Is.EqualTo((TrackingState.NotChecked, (string?)null, (DateTimeOffset?)null)));
            var recorded = Events(shipment).Last();
            Assert.That((recorded.Kind, recorded.Before?.WaybillNumber), Is.EqualTo((ShipmentChange.Changed, "20450123456789")));
        });
    }

    [Test]
    public void An_edit_without_differences_changes_nothing()
    {
        var shipment = New();

        Assert.That(shipment.Edit(Waybill(), Details(), AddressBookTests.Branch(), Now.AddHours(1)).Value, Is.False);
        Assert.That(shipment.Version, Is.EqualTo(0));
    }

    [Test]
    public void Only_recent_not_final_shipments_are_tracked()
    {
        var recent = Shipment.Create(new CustomerId(5), Waybill(), Details(sentOn: Today.AddDays(-60)),
            AddressBookTests.Branch(), null, Now);
        var old = Shipment.Create(new CustomerId(5), Waybill(), Details(sentOn: Today.AddDays(-61)),
            AddressBookTests.Branch(), null, Now);

        Assert.That((recent.NeedsTracking(Today), old.NeedsTracking(Today)), Is.EqualTo((true, false)));
    }

    [TestCase("1", TrackingState.Created)]
    [TestCase("5", TrackingState.InTransit)]
    [TestCase("8", TrackingState.AtBranch)]
    [TestCase("11", TrackingState.Received)]
    [TestCase("103", TrackingState.Returned)]
    [TestCase("2", TrackingState.Deleted)]
    [TestCase("3", TrackingState.NotFound)]
    [TestCase("999", TrackingState.Other)]
    public void Nova_poshta_codes_fall_into_groups(string code, TrackingState state) =>
        Assert.That(TrackingStates.Of(code), Is.EqualTo(state));

    [Test]
    public void Removal_is_recorded_for_the_journal()
    {
        var shipment = New();
        shipment.MarkRemoved();

        Assert.That(Events(shipment).Last().Kind, Is.EqualTo(ShipmentChange.Removed));
    }

    private static IReadOnlyList<ShipmentRecorded> Events(Shipment shipment) =>
        ((IHasDomainEvents)shipment).DomainEvents.OfType<ShipmentRecorded>().ToList();
}
