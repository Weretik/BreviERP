using Counterparties.Domain.Customers.Aliases;

namespace UnitTests.Counterparties.Customers.Names;

/// <summary>Matching a record that has only a company name to a client card (CARD-001).</summary>
public sealed class CompanyNameKeyTests
{
    [TestCase("ТОВ „ОРЖИЦЬКИЙ МОЛОКОЗАВОД“", "ОРЖИЦЬКИЙ МОЛОКОЗАВОД ТОВ")]
    [TestCase("ТОВ \"Оржицький  молокозавод\"", "Оржицький молокозавод")]
    [TestCase("«Папір-Мал»", "Папір-Мал ТОВ")]
    public void Quotes_case_and_the_place_of_the_legal_form_do_not_matter(string left, string right) =>
        Assert.That(CompanyNameKey.From(left)!.Value.Matches(CompanyNameKey.From(right)!.Value), Is.True);

    [TestCase("ТОВ Агро", "ПП Агро")]
    [TestCase("ТОВ Агро", "ТОВ Агро Плюс")]
    public void Another_legal_form_or_name_is_another_company(string left, string right) =>
        Assert.That(CompanyNameKey.From(left)!.Value.Matches(CompanyNameKey.From(right)!.Value), Is.False);

    [TestCase("")]
    [TestCase("ТОВ «»")]
    public void A_name_of_nothing_but_a_legal_form_matches_nobody(string name) =>
        Assert.That(CompanyNameKey.From(name), Is.Null);
}
