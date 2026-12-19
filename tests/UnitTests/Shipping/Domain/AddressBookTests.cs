using BuildingBlocks.Domain.Identifiers.People;
using Shipping.Domain.Addresses;
using Shipping.Domain.Addresses.Content;
using Shipping.Domain.Addresses.Events;
using BuildingBlocks.Domain.Events;

namespace UnitTests.Shipping.Domain;

/// <summary>Delivery addresses of a client and the one default address (SHP-001 R-01, R-02).</summary>
public sealed class AddressBookTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    internal static AddressContent Branch(string city = "Київ", string point = "12") =>
        AddressContent.Create(DeliveryKind.Branch, city, point, "Олена Коваль", "067 123-45-67", null, null).Value;

    [Test]
    public void Content_is_trimmed_and_the_phone_kept_as_twelve_digits()
    {
        var content = AddressContent.Create(DeliveryKind.Courier, " Львів ", " вул. Зелена, 5, кв. 3 ", " Іван ",
            "+38 (050) 469-86-75", " Склад ", "  ").Value;

        Assert.That((content.City, content.Point, content.RecipientName, content.RecipientPhone, content.Label, content.Comment),
            Is.EqualTo(("Львів", "вул. Зелена, 5, кв. 3", "Іван", "380504698675", "Склад", (string?)null)));
    }

    [TestCase("0671234567", "380671234567")]
    [TestCase("380671234567", "380671234567")]
    [TestCase("+38 067 123 45 67", "380671234567")]
    public void A_ukrainian_phone_is_accepted_in_any_common_form(string input, string expected) =>
        Assert.That(RecipientPhone.Create(input).Value.Value, Is.EqualTo(expected));

    [TestCase("")]
    [TestCase("67123456")]
    [TestCase("4471234567890")]
    [TestCase("1671234567")]
    public void Other_phones_are_refused(string input) =>
        Assert.That(RecipientPhone.Create(input).Error, Is.EqualTo(AddressBookErrors.PhoneInvalid));

    [Test]
    public void Content_needs_kind_city_point_and_recipient()
    {
        Assert.Multiple(() =>
        {
            Assert.That(AddressContent.Create((DeliveryKind)9, "Київ", "1", "Іван", "0671234567", null, null).Error,
                Is.EqualTo(AddressBookErrors.KindInvalid));
            Assert.That(AddressContent.Create(DeliveryKind.Branch, " ", "1", "Іван", "0671234567", null, null).Error,
                Is.EqualTo(AddressBookErrors.CityInvalid));
            Assert.That(AddressContent.Create(DeliveryKind.Branch, "Київ", "", "Іван", "0671234567", null, null).Error,
                Is.EqualTo(AddressBookErrors.PointInvalid));
            Assert.That(AddressContent.Create(DeliveryKind.Branch, "Київ", "1", null, "0671234567", null, null).Error,
                Is.EqualTo(AddressBookErrors.RecipientInvalid));
            Assert.That(AddressContent.Create(DeliveryKind.Branch, "Київ", "1", "Іван", "0671234567", new string('a', 101), null).Error,
                Is.EqualTo(AddressBookErrors.LabelTooLong));
            Assert.That(AddressContent.Create(DeliveryKind.Branch, "Київ", "1", "Іван", "0671234567", null, new string('a', 501)).Error,
                Is.EqualTo(AddressBookErrors.CommentTooLong));
        });
    }

    [Test]
    public void The_title_names_the_branch_the_locker_or_the_street()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Branch().Title, Is.EqualTo("Київ, відділення №12"));
            Assert.That(AddressContent.Create(DeliveryKind.Postomat, "Київ", "3045", "І", "0671234567", null, null).Value.Title,
                Is.EqualTo("Київ, поштомат №3045"));
            Assert.That(AddressContent.Create(DeliveryKind.Courier, "Київ", "вул. Зелена, 5", "І", "0671234567", null, null).Value.Title,
                Is.EqualTo("Київ, вул. Зелена, 5"));
        });
    }

    [Test]
    public void The_first_address_becomes_the_default_and_the_next_does_not()
    {
        var book = AddressBook.Create(new CustomerId(5), Now);

        var first = book.Add(Branch(), null, Now).Value;
        var second = book.Add(Branch("Львів"), null, Now.AddMinutes(1)).Value;

        Assert.Multiple(() =>
        {
            Assert.That((first.IsDefault, second.IsDefault), Is.EqualTo((true, false)));
            Assert.That(book.Version, Is.EqualTo(2));
            Assert.That(Events(book).Select(x => x.Kind), Is.EqualTo(new[] { AddressChange.Added, AddressChange.Added }));
        });
    }

    [Test]
    public void Make_default_leaves_exactly_one_default_and_a_repeat_changes_nothing()
    {
        var book = AddressBook.Create(new CustomerId(5), Now);
        var first = book.Add(Branch(), null, Now).Value;
        var second = book.Add(Branch("Львів"), null, Now).Value;

        var made = book.MakeDefault(second.Id, Now).Value;
        var repeat = book.MakeDefault(second.Id, Now).Value;

        Assert.Multiple(() =>
        {
            Assert.That((made, repeat), Is.EqualTo((true, false)));
            Assert.That((first.IsDefault, second.IsDefault), Is.EqualTo((false, true)));
        });
    }

    [Test]
    public void Removing_the_default_makes_the_newest_remaining_address_the_default()
    {
        var book = AddressBook.Create(new CustomerId(5), Now);
        var first = book.Add(Branch(), null, Now).Value;
        var older = book.Add(Branch("Львів"), null, Now.AddMinutes(1)).Value;
        var newest = book.Add(Branch("Одеса"), null, Now.AddMinutes(2)).Value;

        Assert.That(book.Remove(first.Id, Now.AddMinutes(3)).IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(book.Addresses, Has.Count.EqualTo(2));
            Assert.That((older.IsDefault, newest.IsDefault), Is.EqualTo((false, true)));
            Assert.That(Events(book).Last().Kind, Is.EqualTo(AddressChange.Removed));
        });
    }

    [Test]
    public void A_change_keeps_the_old_content_for_the_journal_and_a_repeat_changes_nothing()
    {
        var book = AddressBook.Create(new CustomerId(5), Now);
        var address = book.Add(Branch(), null, Now).Value;

        var changed = book.Change(address.Id, Branch(point: "15"), Now.AddHours(1)).Value;
        var repeat = book.Change(address.Id, Branch(point: "15"), Now.AddHours(2)).Value;

        Assert.Multiple(() =>
        {
            Assert.That((changed, repeat), Is.EqualTo((true, false)));
            Assert.That((address.Content.Point, address.UpdatedAt), Is.EqualTo(("15", Now.AddHours(1))));
            var recorded = Events(book).Last();
            Assert.That((recorded.Kind, recorded.Before?.Point), Is.EqualTo((AddressChange.Changed, "12")));
        });
    }

    [Test]
    public void At_most_twenty_addresses_and_an_unknown_one_is_not_found()
    {
        var book = AddressBook.Create(new CustomerId(5), Now);
        for (var i = 0; i < AddressBook.MaxAddresses; i++) book.Add(Branch(point: (i + 1).ToString()), null, Now);

        Assert.Multiple(() =>
        {
            Assert.That(book.Add(Branch(), null, Now).Error, Is.EqualTo(AddressBookErrors.TooMany));
            var unknown = new DeliveryAddressId(Guid.NewGuid());
            Assert.That(book.Change(unknown, Branch(), Now).Error, Is.EqualTo(AddressBookErrors.NotFound));
            Assert.That(book.MakeDefault(unknown, Now).Error, Is.EqualTo(AddressBookErrors.NotFound));
            Assert.That(book.Remove(unknown, Now).Error, Is.EqualTo(AddressBookErrors.NotFound));
        });
    }

    private static IReadOnlyList<DeliveryAddressRecorded> Events(AddressBook book) =>
        ((IHasDomainEvents)book).DomainEvents.OfType<DeliveryAddressRecorded>().ToList();
}
