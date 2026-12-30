using ActivityLog.Contracts.Activity;
using Correspondence.Domain.Letters.Events;
using Correspondence.Domain.Mailboxes.Events;

namespace Correspondence.Application.Features.Activity.EventHandlers;

/// <summary>How the actions of «Листування» read in «Журнал дій» (ACT-001, MAIL-001 R-09, R-10).</summary>
public sealed class CorrespondenceActivity : IActivityDescriber
{
    public const string LetterSubject = "letter";
    public const string LetterTitle = "Лист";
    public const string MailboxSubject = "mailbox";
    public const string MailboxTitle = "Робоча пошта";
    private const string Module = "Correspondence";

    public ActivityDescription? Describe(object domainEvent) => domainEvent switch
    {
        LetterMoved e => new ActivityDescription(ActivityActions.Changed, LetterSubject, LetterTitle,
            e.LetterId.Value.ToString(), e.Subject.Length > 0 ? e.Subject : "Без теми",
            e.Kind == LetterMove.Attached ? "Прив'язано до картки: " + e.CardName : "Повернуто в нерозібрані", [], Module),
        MailboxRecorded e => new ActivityDescription(
            e.Kind == MailboxChange.Connected ? ActivityActions.Created : ActivityActions.Deleted, MailboxSubject,
            MailboxTitle, e.MailboxId.Value.ToString(), e.OwnerName,
            e.Kind == MailboxChange.Connected ? "Підключено читання листів" : "Відключено читання листів", [], Module),
        _ => null
    };
}
