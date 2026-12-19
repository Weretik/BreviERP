using Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;

namespace UnitTests.Counterparties.Customers;

/// <summary>A client's call is found by any of its phones (TEL-001 D2), also when one field holds several numbers.</summary>
public sealed class CustomerPhoneNumbersTests
{
    [TestCase("+38 (050) 111-22-33", new[] { "380501112233" })]
    [TestCase("050 111 22 33, 067 444 55 66", new[] { "0501112233", "0674445566" })]
    [TestCase("050 111 22 33; 067 444 55 66 / 093 777 88 99", new[] { "0501112233", "0674445566", "0937778899" })]
    [TestCase("050 111 22 33 067 444 55 66", new[] { "0501112233", "0674445566" })]
    [TestCase("050 111 22 33\n067 444 55 66", new[] { "0501112233", "0674445566" })]
    [TestCase("1234, тел.", new string[0])]
    public void Every_number_of_a_phone_field_is_a_number_of_its_own(string value, string[] expected) =>
        Assert.That(PhoneChannelNumbers.Split(value), Is.EqualTo(expected));
}
