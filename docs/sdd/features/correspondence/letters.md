# Correspondence «Листування»

The tab «Листування» of the client and lead cards: letters of the managers' work Gmail, received and sent, found by every e-mail of the card, with date, direction, subject, the text and files. Each manager connects their own mailbox in «Нерозібрані листи»; that page also lists the letters of their mailbox that no card or several cards fit, where only they attach a letter to a card, hide it or take it back. The background task «Листування Gmail» reads new letters every 15 minutes and the history two years back. Without the Google client the module is off and the deploy works as before. Sending КП stays in [Crm](../crm/clients-and-quotes.md). [SDD](../../specs/correspondence/001-client-lead-letters/README.md), [ADR-0028](../../architecture/decisions/0028-correspondence-module.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/correspondence.md), [connection runbook](../../operations/configuration/gmail-letters.md). Access: page `correspondence` (view: the tab, letters, files) and page `unsorted-letters` (view: own list and mailbox; edit: sort, connect, disconnect); defaults Admin and Manager; the client card's own access rule applies too.

| Use case | HTTP | operationId | Access |
| --- | --- | --- | --- |
| `GetCardLetters` | GET `/api/correspondence/customers/{customerId}/letters`, `/leads/{leadId}/letters` | `getCustomerLetters`, `getLeadLetters` | `correspondence` view |
| `GetCardLetter`, `GetCardLetterFile` | GET `/api/correspondence/letters/{id}`, `/letters/{id}/attachments/{partId}` (`?customerId` or `?leadId`) | `getLetter`, `getLetterAttachment` | `correspondence` view |
| `GetUnsortedLetters` | GET `/api/correspondence/unsorted?hidden&search&page&pageSize` | `getUnsortedLetters` | `unsorted-letters` view |
| `GetUnsortedLetter`, `GetUnsortedLetterFile` | GET `/api/correspondence/unsorted/{id}`, `/unsorted/{id}/attachments/{partId}` | `getUnsortedLetter`, `getUnsortedLetterAttachment` | `unsorted-letters` view |
| `AttachLetter`, `HideLetters`, `ReturnLetters` | POST `/api/correspondence/unsorted/{id}/attach`, `/unsorted/hide`, `/unsorted/return` | `attachLetter`, `hideLetters`, `returnLetters` | `unsorted-letters` edit |
| `GetMyMailbox`, `StartMailboxConnect`, `DisconnectMailbox` | GET `/api/correspondence/mailbox`, POST `/mailbox/connect`, DELETE `/mailbox` | `getMyMailbox`, `connectMyMailbox`, `disconnectMyMailbox` | `unsorted-letters` view / edit |
| `CompleteMailboxConnect` | GET `/api/correspondence/mailbox/google-callback` | `mailboxGoogleCallback` | anonymous: signed state and the same signed-in person |
| `SyncMailboxLetters` | background task `gmail-letters` (Host.Seed `GmailLettersTaskRunner`), on by default | — | «Фонові задачі» |

## Code structure

```text
src/Modules/Correspondence/
  Correspondence.Domain/Correspondence.Domain/
    Letters/         # Letter (aggregate: facts, addresses, files, copies, a person's choice of card), LetterId, errors
      Parts/, ValueObjects/, Enums/, Events/   # LetterAddress/Attachment/Copy; LetterKey, LetterCard, EmailAddress, LetterFacts; LetterMoved
    Mailboxes/       # Mailbox (aggregate: owner, address, encrypted token, how far it is read)
      Reading/, Events/                        # ReadWindow (recent or history); MailboxRecorded
  Correspondence.Application/Correspondence.Application/
    Abstractions/    # ICorrespondenceDbContext, repositories, IMailboxStaff; Cards/ (ICustomerCards, ILeadCards); Gmail/ (reader, consent, protector)
    Features/Letters/Queries/   # lists, one letter, a file: of a card, or of the own mailbox
    Features/Letters/Commands/{AttachLetter,HideLetters,ReturnLetters,SyncMailboxLetters}/   # LetterIntake adds by key and copy
    Features/Letters/Shared/Cards/   # CardResolver (address → cards), CardIndex, CardLetters (what a card shows)
    Features/Letters/Shared/         # OwnLetters (unsorted), LetterFiles (from Gmail on request), Dtos/ with LetterReads
    Features/Mailboxes/, Features/Activity/   # the own mailbox; «Журнал дій»
  Correspondence.Infrastructure/Correspondence.Infrastructure/
    Persistence/               # CorrespondenceDbContext (schema correspondence), configurations, repositories, migrations
    Integrations/Gmail/        # GmailReader (list, letter, file; paced, one retry), GoogleTokens, options
      Consent/, Letters/       # GmailConsent, MailboxProtector; GmailLetterParser, LetterBody, HtmlText (HTML → text)
    Adapters/{Counterparties,Crm,Identity}/   # e-mails of clients and leads, names of mailbox owners
  Correspondence.Api/Correspondence.Api/
    Endpoints/{Letters,Unsorted,Mailbox}/, Endpoints/Shared/   # one folder per use case; file download, direction filter
    Access/                    # access:correspondence, access:unsorted-letters; the signed-in person
src/Bootstrapper/Host.Seed/Jobs/Tasks/ClientCard/GmailLettersTaskRunner.cs   # task gmail-letters
```

E-mails of cards come from `Counterparties.Contracts/Customers/Emails/ICustomerEmailDirectory` and `Crm.Contracts/Leads/ILeadEmailDirectory`; the card of a letter is found at each read, so a new address, a merge or a conversion moves letters without rewriting them.

## Tests

`dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Correspondence|FullyQualifiedName~Leads.Emails"` (domain, Gmail client, parser and consent on a fake HTTP handler, reading, cards, sorting and mailbox handlers on SQLite, validators, contract and access); `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter IntegrationTests.Correspondence` with `BREVIERP_CATALOG_TEST_CONNECTION` (real leads, clients, merge, search and races on PostgreSQL); `tests/ArchitectureTests` `CorrespondenceDependencyTests`; `tests/HostApiTests` endpoint snapshot, access and rate limits.
