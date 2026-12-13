# Telephony schema

Code model reviewed 2026-12-13. `Telephony.Infrastructure.Persistence.TelephonyDbContext` owns schema `telephony`; migration history is `telephony.__EFMigrationsHistory`. Migration `InitialTelephony` creates the tables ([TEL-001](../../specs/telephony/001-binotel-call-history/README.md)). No foreign keys to other schemas: a call is matched to a client at read time by phone (ExternalKey against the client's contact phones from Counterparties), and an internal number keeps the Identity user id with the name.

| Table | Identity / relationships / purpose |
| --- | --- |
| Calls | PK Id (UUID v7). BinotelCallId (generalCallID, unique: the upsert key), StartedAt, Direction and Outcome (smallint), Disposition (≤ 30), ExternalNumber (≤ 30) and ExternalKey (last 9 digits), InternalNumber (≤ 20), EmployeeName (≤ 200, Binotel's name), WaitSeconds, TalkSeconds, CreatedAt, UpdatedAt, Version (concurrency token). Indexes (ExternalKey, StartedAt desc) for the client tab and InternalNumber for unassigned numbers |
| InternalLines | PK Id (UUID v7). Number (≤ 10 digits, unique), StaffUserId (Identity user, no FK), StaffName (snapshot), CreatedAt, UpdatedAt, Version |
| CallSyncs | PK Id (always 1). RecentUntil, HistoryCursor, HistoryCompletedAt, EmptyDaysInRow, LastRunAt, LastError (≤ 500), Version: where «Дзвінки Binotel» stopped |
