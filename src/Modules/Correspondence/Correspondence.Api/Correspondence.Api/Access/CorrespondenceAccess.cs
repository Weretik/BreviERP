namespace Correspondence.Api.Access;

/// <summary>
/// «Права доступу» of «Листування» (MAIL-001 R-16): page <c>correspondence</c> (the tab of the client and lead cards)
/// and page <c>unsorted-letters</c> «Нерозібрані листи» (the own mailbox and its letters; Edit sorts them and connects
/// the mailbox). Admin and Manager by default.
/// </summary>
internal static class CorrespondenceAccess
{
    public const string Letters = "access:correspondence";
    public const string Unsorted = "access:unsorted-letters";
}
