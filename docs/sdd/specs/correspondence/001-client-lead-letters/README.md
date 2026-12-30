# MAIL-001 — «Листування»: e-mail letters in the client and lead cards

**Status:** implemented 2026-12-30 (branch `feat/client-lead-correspondence`), not yet connected to a live mailbox (the mailbox owners connect them after the release). **Date:** 2026-12-30. **Module:** Correspondence (new, schema `correspondence`, [ADR-0028](../../../architecture/decisions/0028-correspondence-module.md)). **Owner decision:** 2026-12-28 (own module and schema, links through Contracts, sending КП stays in Crm, reading through the Gmail API). **Client answers:** 2026-12-29, correction 77. **Frontend:** brevi-web, tab «Листування» of the client card and the lead card, page «Нерозібрані листи», same branch name.

## Why

Managers write to clients and leads from their work Gmail. A letter lives only in the mailbox of the person who wrote it, so whoever opens the card does not see what was agreed. The client asked for incoming and outgoing letters in the card of the lead or client, found by e-mail address, with the letter and its attachments one click away, and for the history to stay when a lead becomes a client.

## Client's answers (2026-12-29)

1. Two work mailboxes are read; personal mail is not connected. Addresses are not written in the repository: each owner connects their own.
2. Letters in a card are seen by everyone who has access to that card, not only by the mailbox owner.
3. History: at least one year, at most two years back from the connection.
4. Letters that fit no card, or more than one, are never attached by themselves. The mailbox owner sorts their own.
5. They are in a separate page «Нерозібрані листи», which shows each person only the letters of their own mailbox.

## Decisions

- **D1 Own module.** Correspondence reads an outside system in the background with its own pace and failures, and a letter may belong to nobody yet. It asks `Counterparties.Contracts` and `Crm.Contracts` for cards by e-mail; nobody reads Correspondence, so `Correspondence.Contracts` is empty.
- **D2 A letter finds its card when it is read, not when it is saved.** A letter keeps its addresses. The card asks which letters have its addresses, as calls do with phones (TEL-001 D2). An address added to a contact shows its earlier letters at once; a client merge or a lead conversion rewrites nothing. Only a choice made by a person is saved on the letter.
- **D3 One letter, one row.** The same letter in two mailboxes has one RFC 5322 `Message-ID`. It is saved once with a copy per mailbox, so a letter sent by one manager with the other in copy shows once.
- **D4 Text only.** The body is saved as plain text (from `text/plain`, else from HTML with the markup removed). No HTML, remote image or script of a letter reaches the admin: no script injection, no tracking pixel. Attachment names and sizes are saved, the files are not: a file is read from Gmail when somebody opens it.
- **D5 Reading is a separate consent.** КП are sent with a grant for sending only (`StaffMailbox` in Crm). Reading asks for `gmail.readonly` in its own consent and its own encrypted token; Crm is not touched. The same Google OAuth client is used.
- **D6 Only the mailbox owner connects it.** The Google sign-in proves who owns the mailbox. An administrator cannot connect somebody else's mailbox or see its unsorted letters.
- **D7 Off without secrets.** Without the OAuth client id and secret the module is off: the task says so and does nothing, the page says reading is not set up, and the deploy still succeeds.
- **D8 «Приховати».** Most letters of a mailbox are not from clients (deliveries, services, advertising). The mailbox owner hides them from «Нерозібрані листи»; a hidden letter can be returned. Nothing is deleted in Gmail or in Brevi.

## Rules

- **R-01 Letter.** Key: the RFC `Message-ID` without brackets (longer than 300 characters → its SHA-256; missing → mailbox and Gmail id). It has a time (Gmail's receipt time, UTC), direction, subject (≤ 500), snippet (≤ 300), text (≤ 200 000), participants (role From, To, Cc, Bcc; address lower-cased, ≤ 254; name ≤ 200), attachments (part id, name ≤ 300, type ≤ 150, size, inline flag) and one copy per mailbox.
- **R-02 Direction.** Outgoing when Gmail marks the copy as sent, or when the sender is a mailbox known to Brevi; otherwise incoming. When a sent copy arrives after a received one, the letter takes the sent copy's facts (it alone knows Bcc).
- **R-03 Counterparts.** Of an incoming letter: the sender. Of an outgoing letter: every recipient (To, Cc, Bcc). An address of a mailbox known to Brevi is never a counterpart, so a letter between colleagues belongs to no card and is not shown.
- **R-04 Card of a letter.** Addresses of a client: the e-mail channels of all its contacts, main and additional, including contacts taken over in a merge. Addresses of a lead: every e-mail in its «Email», «Контакти» and «Кому дзвонити». Comparison ignores case. A lead that became a client, or has the client's KeepinCRM id, counts as that client. When an address belongs to an active card and to a closed one, the active card has it. If all counterparts of a letter that have a card have the same one, the letter is in that card. No card or more than one → unsorted.
- **R-05 A person's choice wins.** Attached: the letter is in the chosen card whatever its addresses. Hidden: it is in no list but «Приховані».
- **R-06 Card list.** Client: letters of R-04 for the client and its leads, and letters attached to any of them, or to a client merged into it. Lead: the same for the lead alone. Newest first, 1–100 a page (default 20), filter by direction.
- **R-07 Who reads.** Page access `correspondence` and access to the card itself: a manager opens a client by the client card's own rule (Admin every client, others the clients they own); leads are open to everyone with access. A letter and its attachments open only through a list the person can see: this client, this lead, or their own unsorted letters.
- **R-08 «Нерозібрані листи».** The letters of the current person's own mailbox that are unsorted by R-04, newest first, with the cards that fit when there are several; search by subject, name and address. A second list shows hidden ones. An administrator sees only their own mailbox too.
- **R-09 Attach, hide, return.** Only the owner of a mailbox that has a copy. Attach: one letter to one active client or one lead; repeating the same choice changes nothing. Hide: 1–100 letters; a letter that is attached is not hidden. Return: 1–100 letters back to R-04. Attaching and taking back are in «Журнал дій»; hiding advertising is not.
- **R-10 Mailbox.** One connected mailbox per person. The address comes from Google. A mailbox connected by somebody else → «Цю пошту вже підключив інший користувач». Connecting the same address again continues where reading stopped. «Відключити» forgets the token and keeps the letters.
- **R-11 Consent.** Scopes `openid email gmail.readonly`. The signed state lives 15 minutes and names the person; the callback also checks the signed-in session, so a consent link sent to somebody else connects nothing. Without the read permission or a refresh token → an error with the reason.
- **R-12 Task «Листування Gmail»** (`gmail-letters`, every 15 minutes, on from the start). For each connected mailbox: the recent period from one day before where the last run stopped, then the history backwards in 7-day windows to two years before the first connection. A step lists the ids of one window, reads up to 50 unknown letters and saves once; a window is finished when every letter in it was tried. The run works at most 8 minutes and the next one continues. Drafts, chats, spam and trash are not read.
- **R-13 Failures.** What was read is kept and the reason is saved on the mailbox. A withdrawn or expired consent marks the mailbox «потрібно підключити знову»; the other mailbox is still read. A letter that cannot be parsed is skipped and logged by its Gmail id, without its content.
- **R-14 Gmail limits.** At most 90 letter reads a minute (Google: 6,000 units a minute per user, 60 per full letter); one wait and retry on 429 or a rate-limit 403.
- **R-15 Attachment.** Read from Gmail at the moment of opening, from a copy whose mailbox is connected. Always sent as a download with the saved name. No connected copy → 503 «Пошту, з якої прийшов лист, відключено»; the letter is gone from Gmail → 404.
- **R-16 Access.** Page `correspondence` «Листування» (group «Менеджер сервісу», View) and page `unsorted-letters` «Нерозібрані листи» (View: the list and the mailbox; Edit: attach, hide, return, connect, disconnect). Defaults Admin and Manager, also for roles saved earlier.

## Scenarios

- **SC-01** A lead has two e-mails. A letter sent to the first and a reply from the second are both in its card, outgoing and incoming.
- **SC-02** The same period is read again: no letter is added twice.
- **SC-03** The lead becomes a client: its letters are in the client card.
- **SC-04** An address belongs to two active companies: the letter is in neither card and is in «Нерозібрані листи» with both named, until the owner picks one.
- **SC-05** A letter to two addresses of the same client is in the card once; a letter to two different clients is unsorted.
- **SC-06** Both managers have the letter: it shows once, and either of them can attach it.
- **SC-07** Another manager and an administrator do not see the unsorted letters of a mailbox that is not theirs, nor open one by its id.
- **SC-08** A manager without access to a client gets 404 for its letters, a letter and an attachment.
- **SC-09** An address is written with capitals in the card or in the letter: it still matches.
- **SC-10** The owner attaches a letter, then returns it: it is unsorted again.
- **SC-11** The consent is withdrawn: the mailbox asks to connect again, the letters stay, the other mailbox is read.
- **SC-12** Reading fails in the middle of the history: the next run continues from there.
- **SC-13** No OAuth secrets: the task does nothing and says so; cards say reading is not set up.
- **SC-14** A letter with HTML only, a Windows-1251 letter and a letter with an attached document are readable as text, with the file listed.

## HTTP (`/api/correspondence`, tag Correspondence)

| Method, route | operationId | Access | Body / answer |
| --- | --- | --- | --- |
| GET `customers/{customerId}/letters?direction&page&pageSize` | `getCustomerLetters` | `correspondence` | `CardLettersDto { items, page, pageSize, total, hasAddresses, connected }`; 400, 404 |
| GET `leads/{leadId}/letters?direction&page&pageSize` | `getLeadLetters` | `correspondence` | the same |
| GET `letters/{id}?customerId&leadId` | `getLetter` | `correspondence` | `LetterDto`; one card id is required; 404 outside the list |
| GET `letters/{id}/attachments/{partId}?customerId&leadId` | `getLetterAttachment` | `correspondence` | file; 404, 503 |
| GET `unsorted?hidden&search&page&pageSize` | `getUnsortedLetters` | `unsorted-letters` | `UnsortedLettersDto { items, page, pageSize, total }` |
| GET `unsorted/{id}` | `getUnsortedLetter` | `unsorted-letters` | `LetterDto`; own mailbox only |
| GET `unsorted/{id}/attachments/{partId}` | `getUnsortedLetterAttachment` | `unsorted-letters` | file |
| POST `unsorted/{id}/attach` | `attachLetter` | `unsorted-letters` Edit | `{ customerId?, leadId? }` → 204; 400, 404, 409 |
| POST `unsorted/hide` | `hideLetters` | `unsorted-letters` Edit | `{ letterIds }` → 204 |
| POST `unsorted/return` | `returnLetters` | `unsorted-letters` Edit | `{ letterIds }` → 204 |
| GET `mailbox` | `getMyMailbox` | `unsorted-letters` | `MyMailboxDto` |
| POST `mailbox/connect` | `connectMyMailbox` | `unsorted-letters` Edit | `{ consentUrl }`; 409 when not set up |
| DELETE `mailbox` | `disconnectMyMailbox` | `unsorted-letters` Edit | 204 |
| GET `mailbox/google-callback` | `mailboxGoogleCallback` | anonymous, signed state and session | redirect to the admin |

**Rate limit decision:** reads and small writes are cheap signed-in calls under the global soft limit. The two attachment downloads read a file from Gmail and use `Upload`. The anonymous callback uses `PublicRead` ([rate limit rules](../../../standards/rate-limit-rules.md)).

**Idempotency decision:** letters are added by `Message-ID` and copies by mailbox and Gmail id, both under unique indexes: a repeated or parallel run adds nothing, and a race repeats the step. Attach, hide and return set a state: a repeat changes nothing and writes no journal entry. A second callback with the same code fails at Google and changes nothing. No `requestId` is needed ([idempotency rules](../../../standards/idempotency-rules.md)).

## Data (schema `correspondence`)

Tables in [the database map](../../../architecture/data-model/correspondence.md): `Mailboxes`, `Letters`, `LetterAddresses`, `LetterAttachments`, `LetterCopies`, `OutboxMessages`. Rollout: a new schema created by the deploy's migration step. Rollback: revert the code; the schema is ignored.

## Security and privacy

Letters are personal data. The refresh token is encrypted with Data Protection (keys in PostgreSQL). Tokens, addresses, subjects and texts are never logged. The scope is read-only: Brevi cannot change or delete anything in the mailbox. Unsorted letters are visible to their owner only, checked on the server.

## Tasks and evidence

- **TS-01** Domain: `tests/UnitTests/Correspondence/Domain`.
- **TS-02** Gmail client and parser: `tests/UnitTests/Correspondence/Gmail`.
- **TS-03** Reading, cards, unsorted, mailbox: `tests/UnitTests/Correspondence/Application`.
- **TS-04** E-mail directories: `tests/UnitTests/Counterparties`, `tests/UnitTests/Crm/Leads`.
- **TS-05** Architecture, access, rate limits, endpoint snapshot, OpenAPI.

## Audit 2026-12-30

- **Domain:** `Letter` and `Mailbox` are the marked roots; addresses, files and copies change only through `Letter`; ids are typed, `EmailAddress`, `LetterKey`, `LetterCard` and `ReadWindow` are `readonly record struct`; factories and rules return results.
- **Boundaries:** other modules only through `Contracts` (`CorrespondenceDependencyTests`); reads are projections without tracking and do not load the roots; one save per command, races answer 409.
- **Structure:** no folder over six code files, the largest file is `Letter.cs` (198 lines), no shared dumping folders.
- **Privacy:** logs hold ids and reasons only; every open of a letter or a file goes through the scope of the card or of the own mailbox.
- **Found and fixed:** attaching, hiding, returning and disconnecting were saved but answered 500, because the shared result mapping did not know «no content». The mapping and the four endpoints now answer 204, with a test in `ResultToHttpResultTests`. Found in a browser run of the admin against a local server with test letters; the same run confirmed SC-01, SC-02 and the shared address of two clients.

## Open

- **Not checked with a live mailbox:** the owners connect them after the release. Gmail's answers follow its public documentation.
- **A letter restored from spam or trash** more than a day after it came is not read.
- **Storage:** two mailboxes with ~50 letters a day add about 36,000 rows a year; texts are capped.
