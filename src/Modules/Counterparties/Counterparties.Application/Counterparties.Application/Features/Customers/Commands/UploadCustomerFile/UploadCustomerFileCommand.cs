using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Files;

namespace Counterparties.Application.Features.Customers.Commands.UploadCustomerFile;

/// <summary>Adds one file of any type to a client card (CP-003 R-01); any staff member with the Edit action.</summary>
public sealed record UploadCustomerFileCommand(Guid CustomerId, CustomerActor Actor, Stream Content, string FileName,
    string ContentType, long SizeInBytes) : ICommand<Result<CustomerFileView>>
{
    /// <summary>The file name without any folder path a browser may send.</summary>
    public string DisplayName =>
        FileName is null ? string.Empty : FileName[(FileName.LastIndexOfAny(['/', '\\']) + 1)..].Trim();
}
