using Counterparties.Application.Features.Suppliers.Commands.ResolveSupplierNames;
using Counterparties.Application.Features.Suppliers.Queries.GetSupplierByName;
using Counterparties.Contracts.Suppliers;
using Counterparties.Domain.Suppliers;
using Counterparties.Infrastructure.Contracts.Suppliers;
using Mediator;
using Moq;

namespace UnitTests.Counterparties.Suppliers;

/// <summary>
/// CP-001 keeps the Reference behaviour for long supplier names: a sheet import cuts a long name to 200 characters
/// instead of failing validation, and a form with a too long name finds no supplier.
/// </summary>
public sealed class SupplierNameLengthTests
{
    [Test]
    public async Task A_long_sheet_name_is_cut_and_the_answer_keeps_the_name_as_given()
    {
        var longName = "  " + new string('Т', 250) + " ";
        var cut = new string('Т', Supplier.NameMaxLength);
        ResolveSupplierNamesCommand? sent = null;
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<ResolveSupplierNamesCommand>(), It.IsAny<CancellationToken>()))
            .Callback<ICommand<SupplierNameResolution>, CancellationToken>((command, _) => sent = (ResolveSupplierNamesCommand)command)
            .ReturnsAsync(new SupplierNameResolution(new Dictionary<string, int> { [cut] = 12, ["Тексика"] = 5 }, [cut]));

        var result = await new SupplierRegistry(sender.Object).ResolveAsync([longName, "Тексика"], true, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(sent!.Names, Is.EqualTo(new[] { cut, "Тексика" }));
            Assert.That(new ResolveSupplierNamesValidator().Validate(sent).IsValid, Is.True);
            Assert.That(result.IdOf(longName), Is.EqualTo(12));
            Assert.That(result.IdOf("Тексика"), Is.EqualTo(5));
            Assert.That(result.NewSuppliers, Is.EqualTo(new[] { cut }));
        });
    }

    [Test]
    public async Task A_too_long_form_name_finds_no_supplier_without_a_query()
    {
        var sender = new Mock<ISender>(MockBehavior.Strict);

        var found = await new SupplierDirectory(sender.Object).FindByNameAsync(new string('Т', 201), CancellationToken.None);

        Assert.That(found, Is.Null);
        sender.Verify(x => x.Send(It.IsAny<GetSupplierByNameQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
