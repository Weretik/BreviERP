namespace Counterparties.Domain.Customers.History;

/// <summary>What a history line of a client card says happened (CP-002 R-06).</summary>
public static class CustomerChangeActions
{
    public const string Created = "Created";
    public const string Imported = "Imported";
    public const string Changed = "Changed";
    public const string ContactAdded = "ContactAdded";
    public const string ContactChanged = "ContactChanged";
    public const string Merged = "Merged";
    public const string MergedInto = "MergedInto";
    public const string FileAdded = "FileAdded";
    public const string FileRemoved = "FileRemoved";
    public const string NoteChanged = "NoteChanged";
    public const string NoteRemoved = "NoteRemoved";
    public const string LegalEntityAdded = "LegalEntityAdded";
    public const string LegalEntityChanged = "LegalEntityChanged";
    public const string LegalEntityRemoved = "LegalEntityRemoved";
    public const string AliasAdded = "AliasAdded";
    public const string AliasChanged = "AliasChanged";
    public const string AliasRemoved = "AliasRemoved";
    public const string LeadAccepted = "LeadAccepted";
}
