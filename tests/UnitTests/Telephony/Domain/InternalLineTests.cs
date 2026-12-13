using BuildingBlocks.Domain.Identifiers.People;
using Telephony.Domain.Lines;

namespace UnitTests.Telephony.Domain;

/// <summary>Internal numbers tied to managers (TEL-001 D6, R-09).</summary>
public sealed class InternalLineTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public void A_line_keeps_its_number_and_the_name_of_its_manager()
    {
        var line = InternalLine.Create(" 901 ", new UserId(7), " Олена Коваль ", Now).Value;

        Assert.That((line.Number, line.StaffUserId, line.StaffName), Is.EqualTo(("901", new UserId(7), "Олена Коваль")));
    }

    [TestCase("")]
    [TestCase("90a")]
    [TestCase("12345678901")]
    public void A_number_must_be_one_to_ten_digits(string number) =>
        Assert.That(InternalLine.Create(number, new UserId(7), "Олена", Now).Error, Is.EqualTo(InternalLineErrors.NumberInvalid));

    [Test]
    public void A_line_needs_a_manager_with_a_name()
    {
        Assert.Multiple(() =>
        {
            Assert.That(InternalLine.Create("901", new UserId(0), "Олена", Now).Error, Is.EqualTo(InternalLineErrors.StaffRequired));
            Assert.That(InternalLine.Create("901", new UserId(7), " ", Now).Error, Is.EqualTo(InternalLineErrors.StaffNameRequired));
        });
    }

    [Test]
    public void Reassign_changes_the_manager_and_a_repeat_changes_nothing()
    {
        var line = InternalLine.Create("901", new UserId(7), "Олена", Now).Value;

        var changed = line.Reassign(new UserId(8), "Ірина", Now.AddHours(1));
        var repeat = line.Reassign(new UserId(8), "Ірина", Now.AddHours(2));

        Assert.Multiple(() =>
        {
            Assert.That((changed.Value, repeat.Value), Is.EqualTo((true, false)));
            Assert.That((line.StaffUserId, line.StaffName, line.UpdatedAt, line.Version),
                Is.EqualTo((new UserId(8), "Ірина", Now.AddHours(1), 1)));
        });
    }
}
