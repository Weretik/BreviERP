using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Commands.UploadCustomerFile;
using Counterparties.Domain.Customers.Files;

namespace UnitTests.Counterparties.Customers.Files;

/// <summary>Upload input is checked before anything goes to the CDN, with Ukrainian messages (CP-003 SC-02).</summary>
[TestFixture]
public sealed class UploadCustomerFileValidatorTests
{
    private static readonly UploadCustomerFileValidator Validator = new();

    private static UploadCustomerFileCommand Command(string fileName = "договір.pdf", long bytes = 10) =>
        new(Guid.NewGuid(), new CustomerActor(9, IsAdmin: false), new MemoryStream(), fileName, "application/pdf", bytes);

    [Test]
    public void A_normal_file_passes() => Assert.That(Validator.Validate(Command()).IsValid, Is.True);

    [TestCase(0L, "Файл порожній.")]
    [TestCase(CustomerFile.MaxBytes + 1, "Файл більший за 100 МБ.")]
    public void An_empty_or_too_large_file_is_refused(long bytes, string message) =>
        Assert.That(Validator.Validate(Command(bytes: bytes)).Errors.Select(x => x.ErrorMessage), Is.EqualTo(new[] { message }));

    [Test]
    public void A_name_that_is_only_a_folder_path_is_refused() =>
        Assert.That(Validator.Validate(Command(@"C:\docs\")).Errors.Select(x => x.ErrorMessage),
            Is.EqualTo(new[] { "Назва файлу обов'язкова." }));

    [Test]
    public void The_folder_path_a_browser_sends_is_dropped() =>
        Assert.That(Command(@"C:\docs\договір.pdf").DisplayName, Is.EqualTo("договір.pdf"));
}
