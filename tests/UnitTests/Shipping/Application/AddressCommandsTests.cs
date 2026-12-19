using Ardalis.Result;
using static UnitTests.Shipping.Application.ShippingTestHarness;

namespace UnitTests.Shipping.Application;

/// <summary>«Адреси доставки» of a client (SHP-001 R-01, R-02).</summary>
public sealed class AddressCommandsTests
{
    private ShippingTestHarness _h = null!;

    [SetUp]
    public void SetUp() => _h = new ShippingTestHarness();

    [TearDown]
    public void TearDown() => _h.Dispose();

    [Test]
    public async Task The_first_address_is_saved_with_its_fields_and_becomes_the_default()
    {
        var created = await _h.AddAddressAsync(Client, Branch());

        Assert.That(created.Status, Is.EqualTo(ResultStatus.Created));
        var list = (await _h.AddressesAsync(Client)).Value;
        Assert.That(list, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(list[0].IsDefault, Is.True);
            Assert.That(list[0].Kind, Is.EqualTo("branch"));
            Assert.That(list[0].City, Is.EqualTo("Київ"));
            Assert.That(list[0].RecipientPhone, Is.EqualTo("380671234567"));
            Assert.That(list[0].Title, Is.EqualTo("Київ, відділення №12"));
        });
    }

    [Test]
    public async Task A_repeated_request_returns_the_first_address_and_adds_nothing()
    {
        var request = Guid.NewGuid();
        var first = await _h.AddAddressAsync(Client, Branch(), request);
        var again = await _h.AddAddressAsync(Client, Branch(), request);

        Assert.That(again.IsSuccess, Is.True);
        Assert.That(again.Value.Id, Is.EqualTo(first.Value.Id));
        Assert.That((await _h.AddressesAsync(Client)).Value, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task The_same_request_id_with_other_fields_is_a_conflict()
    {
        var request = Guid.NewGuid();
        await _h.AddAddressAsync(Client, Branch(), request);

        var other = await _h.AddAddressAsync(Client, Branch(point: "30"), request);

        Assert.That(other.Status, Is.EqualTo(ResultStatus.Conflict));
    }

    [Test]
    public async Task An_archived_or_unknown_client_gets_no_address()
    {
        Assert.That((await _h.AddAddressAsync(ArchivedClient, Branch())).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.AddAddressAsync(Guid.NewGuid(), Branch())).Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public async Task Addresses_of_an_archived_client_are_still_shown()
    {
        Assert.That((await _h.AddressesAsync(ArchivedClient)).Value, Is.Empty);
        Assert.That((await _h.AddressesAsync(Guid.NewGuid())).Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public async Task Changing_making_default_and_removing_keep_one_default()
    {
        var first = (await _h.AddAddressAsync(Client, Branch())).Value;
        var second = (await _h.AddAddressAsync(Client, Branch("Львів", "3"))).Value;

        var changed = await _h.ChangeAddressAsync(second.Id, Branch("Львів", "5"));
        Assert.That(changed.Value.Point, Is.EqualTo("5"));

        Assert.That((await _h.MakeDefaultAsync(second.Id)).IsSuccess, Is.True);
        var list = (await _h.AddressesAsync(Client)).Value;
        Assert.That(list[0].Id, Is.EqualTo(second.Id), "the default comes first");
        Assert.That(list.Count(x => x.IsDefault), Is.EqualTo(1));

        Assert.That((await _h.DeleteAddressAsync(second.Id)).IsSuccess, Is.True);
        list = (await _h.AddressesAsync(Client)).Value;
        Assert.That(list.Single().Id, Is.EqualTo(first.Id));
        Assert.That(list.Single().IsDefault, Is.True);
    }

    [Test]
    public async Task Removing_a_missing_address_succeeds_and_changing_it_is_not_found()
    {
        Assert.That((await _h.DeleteAddressAsync(Guid.NewGuid())).IsSuccess, Is.True);
        Assert.That((await _h.ChangeAddressAsync(Guid.NewGuid(), Branch())).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.MakeDefaultAsync(Guid.NewGuid())).Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public async Task A_wrong_phone_is_refused_with_its_field()
    {
        var result = await _h.AddAddressAsync(Client, Branch(phone: "12345"));

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
    }
}
