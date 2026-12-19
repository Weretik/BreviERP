# Telephony «Дзвінки Binotel»

The client card tab «Дзвінки»: every incoming, outgoing and missed call of any phone of any contact of the client from Binotel (a field with several numbers counts each; manager numbers are not needed), with date and time, outside number, manager, result, length and «Слухати». New calls come at once through Binotel's «API CALL COMPLETED» webhook; the background task «Дзвінки Binotel» catches up what the webhook missed and loads the whole history backward in 24-hour windows. «Адміністрування → Телефонія Binotel» shows what is set up and ties internal numbers to managers. Without key and secret (`binotel-key`, `binotel-secret`) and the webhook token (`binotel-webhook-token`) the module is off and the deploy works as before. [SDD](../../specs/telephony/001-binotel-call-history/README.md), [ADR-0025](../../architecture/decisions/0025-telephony-module.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/telephony.md), [connection runbook](../../operations/configuration/binotel.md). Access: page `calls` (view: the tab and «Слухати»; defaults Admin and Manager) and page `telephony-settings` (view: status and numbers, edit: tie numbers; default Admin); the Director always passes.

| Use case | HTTP | operationId | Access |
| --- | --- | --- | --- |
| `RecordBinotelCall` | POST `/api/telephony/binotel/webhook/{token}` | `receiveBinotelWebhook` (not in the contract) | anonymous, token in the path; global limit |
| `GetCustomerCalls` | GET `/api/telephony/customers/{customerId}/calls?kind&page&pageSize` | `getCustomerCalls` | `calls` view |
| `GetCallRecording` | GET `/api/telephony/calls/{id}/recording` | `getCallRecording` | `calls` view |
| `GetTelephonyStatus` | GET `/api/telephony/status` | `getTelephonyStatus` | `telephony-settings` view |
| `GetInternalLines`, `GetTelephonyStaff` | GET `/api/telephony/lines`, `/api/telephony/lines/staff` | `getInternalLines`, `getTelephonyStaff` | `telephony-settings` view |
| `Create/Update/DeleteInternalLine` | POST, PUT, DELETE `/api/telephony/lines[/{id}]` | `createInternalLine`, `updateInternalLine`, `deleteInternalLine` | `telephony-settings` edit |
| `SyncBinotelCalls` | background task `binotel-calls` (Host.Seed `BinotelCallsTaskRunner`), on by default | — | «Фонові задачі» |

## Code structure

```text
src/Modules/Telephony/
  Telephony.Domain/Telephony.Domain/
    Calls/           # Call (aggregate: Binotel id, start, direction, outcome, numbers, manager name, seconds), CallFacts, errors
      Enums/, ValueObjects/   # CallDirection, CallOutcome(s); BinotelCallId, ExternalPhone (match key = last 9 digits)
    Lines/           # InternalLine (aggregate: number → staff user + name snapshot), InternalNumber
    Sync/            # CallSync (one row: recent cursor forward, history cursor backward, 180 empty days stop), CallWindow
  Telephony.Application/Telephony.Application/
    Abstractions/    # ITelephonyDbContext, repositories; Binotel/ (IBinotelApi, IBinotelSettings); People/ (client phones, staff)
    Features/Calls/Commands/{RecordBinotelCall,SyncBinotelCalls}/   # upsert by Binotel id, one save; steps of ≤ 30 windows
    Features/Calls/Queries/{GetCustomerCalls,GetCallRecording}/      # tab page by match keys; fresh recording link
    Features/Calls/Shared/   # CallUpsert; Binotel/ BinotelFields (form or JSON) and BinotelCallReader
    Features/Lines/, Features/Sync/   # internal numbers and staff; status
  Telephony.Infrastructure/Telephony.Infrastructure/
    Persistence/               # TelephonyDbContext (schema telephony), configurations, repositories, migrations
    Integrations/Binotel/      # BinotelApiClient (REST 4.0, paced, retry on 106), parser, options, settings
    Adapters/Counterparties/   # CustomerPhoneLookup over ICustomerDirectory.FindPhoneNumbersAsync
    Adapters/Identity/         # TelephonyStaff over IStaffDirectory
  Telephony.Api/Telephony.Api/
    Endpoints/
      Binotel/                 # ReceiveBinotelWebhook: token, address, company checks; form or JSON body
      Calls/                   # GetCustomerCalls, GetCallRecording
      Lines/                   # GetInternalLines, GetTelephonyStaff, Create/Update/DeleteInternalLine
      Sync/                    # GetTelephonyStatus
    Access/TelephonyAccess.cs  # access:calls, access:telephony-settings
```

## Tests

`dotnet test tests/UnitTests/UnitTests.csproj --filter UnitTests.Telephony` (domain, upsert and sync handlers, queries, internal numbers, validators, Binotel reader, REST client on a fake HTTP handler, settings, contract and access); `tests/HostApiTests` `BinotelWebhookEndpointTests` and the endpoint snapshot; `tests/ArchitectureTests` `TelephonyDependencyTests`.
