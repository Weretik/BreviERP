# Correspondence schema

Code model reviewed 2026-12-30. `Correspondence.Infrastructure.Persistence.CorrespondenceDbContext` owns schema `correspondence`; migration history is `correspondence.__EFMigrationsHistory`. Migration `InitialCorrespondence` creates the tables ([MAIL-001](../../specs/correspondence/001-client-lead-letters/README.md)). No foreign keys to other schemas: a letter is matched to a card at read time by address, and a letter attached by hand keeps the client's or lead's internal id.

| Table | Identity / relationships / purpose |
| --- | --- |
| Mailboxes | PK Id (UUID v7). OwnerId (Identity user, no FK) and OwnerName (snapshot), Address (≤ 254, unique), ProtectedRefreshToken (encrypted by Data Protection; null = disconnected), NeedsReconnect, ConnectedAt, RecentUntil, HistoryCursor, HistoryFloor, LastRunAt, LastError (≤ 500), CreatedAt, Version (concurrency token). One connected mailbox per person: unique OwnerId where the token is not null |
| Letters | PK Id (UUID v7). Key (Message-ID or its substitute, ≤ 300, unique: the same letter of two mailboxes is one row), SentAt (index desc), Direction, Subject (≤ 500), Snippet (≤ 300), Body (plain text), Correspondents (≤ 1000), HasFiles, Placement (by address, attached, hidden), AttachedCustomerId and AttachedLeadId (partial indexes), PlacedBy, PlacedAt, CreatedAt, Version, SearchText (stored generated column of subject and correspondents, trigram index) |
| LetterAddresses | PK Id. LetterId → Letters (cascade), Role (From, To, Cc, Bcc), Address (lower case), Name, IsCounterpart: the other side of the letter; partial index on Address where IsCounterpart |
| LetterAttachments | PK Id. LetterId → Letters (cascade), PartId (number of the MIME part), FileName, ContentType, Size, IsInline. The file itself stays in Gmail |
| LetterCopies | PK Id. LetterId → Letters (cascade), MailboxId, GmailId (unique together: a letter is never read twice), IsSource (the copy the part numbers come from) |
| OutboxMessages | «Журнал дій» records of connected mailboxes and attached letters |
