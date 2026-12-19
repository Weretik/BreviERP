using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.Files;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Domain.Customers;

/// <summary>Files of the card (CP-003): added and deleted only here, each with a history line.</summary>
public sealed partial class Customer
{
    public const int MaxFiles = 500;

    private readonly List<CustomerFile> _files = [];

    /// <summary>The loaded files; a command loads only the ones that are not deleted.</summary>
    public IReadOnlyCollection<CustomerFile> Files => _files;

    /// <summary>The loaded files that are not deleted.</summary>
    public IReadOnlyCollection<CustomerFile> ActiveFiles => _files.Where(x => !x.IsDeleted).ToArray();

    public DomainResult<CustomerFile> AddFile(ChangeAuthor author, string name, string contentType, long bytes,
        string storageKey, DateTimeOffset now)
    {
        if (author.UserId is not { } userId) return CustomerErrors.FileAuthorRequired();
        if (ActiveFiles.Count >= MaxFiles) return CustomerErrors.TooManyFiles();
        var created = CustomerFile.Create(new UserId(userId), name, contentType, bytes, storageKey, now);
        if (created.IsFailure) return created.Error!;
        created.Value.MoveTo(Id);
        _files.Add(created.Value);
        Raise(new CustomerFileChanged(this, created.Value.Name, true));
        RecordFile(author, CustomerChangeActions.FileAdded, created.Value.Name, now);
        return created.Value;
    }

    public DomainResult<CustomerFile> RemoveFile(ChangeAuthor author, Guid filePublicId, DateTimeOffset now)
    {
        if (author.UserId is not { } userId) return CustomerErrors.FileAuthorRequired();
        var file = ActiveFiles.FirstOrDefault(x => x.PublicId == filePublicId);
        if (file is null) return CustomerErrors.FileNotFound();
        file.Delete(new UserId(userId), now);
        Raise(new CustomerFileChanged(this, file.Name, false));
        RecordFile(author, CustomerChangeActions.FileRemoved, file.Name, now);
        return file;
    }

    private void MoveFilesFrom(Customer victim)
    {
        var moved = victim.ActiveFiles;
        foreach (var file in moved) file.MoveTo(Id);
        _files.AddRange(moved);
        victim._files.RemoveAll(x => !x.IsDeleted);
    }
}
