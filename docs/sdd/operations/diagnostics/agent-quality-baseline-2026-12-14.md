# Agent pull request quality

Generated 2026-12-14 from GitHub history. First pass means the `verify` job of the first CI run passed.

## Summary

- Pull requests measured: 259 (248 with a CI run)
- Passed CI on the first run: 222 of 248 (90%)
- Passed on the first run, not counting outside causes: 229 of 248 (92%)
- Failures from outside causes (new NuGet security advisories), not counted below: 7
- Failed CI runs in total: 231
- Follow-up commits after the first commit: 822
- Review corrections (changes requested and review comments): 0

## By week

| Week | PRs | First-pass CI (own causes) | Failed runs | Follow-up commits | Review corrections |
| --- | ---: | ---: | ---: | ---: | ---: |
| 2026-W43 | 2 | n/a | 2 | 0 | 0 |
| 2026-W44 | 7 | n/a | 6 | 11 | 0 |
| 2026-W45 | 86 | 88% | 107 | 363 | 0 |
| 2026-W46 | 88 | 97% | 93 | 213 | 0 |
| 2026-W47 | 39 | 95% | 9 | 158 | 0 |
| 2026-W48 | 5 | 40% | 4 | 11 | 0 |
| 2026-W49 | 2 | 100% | 0 | 0 | 0 |
| 2026-W50 | 27 | 100% | 8 | 58 | 0 |
| 2026-W51 | 3 | 67% | 2 | 8 | 0 |

## Failing checks

| Failed step | Failures |
| --- | ---: |
| Run dotnet test BreviERP.sln --no-build --configuration Release | 115 |
| Unit and integration tests | 91 |
| Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 7 |
| Run dotnet build BreviERP.sln --no-restore --configuration Release | 4 |
| Check the branch name | 2 |
| Run python3 tools/ci/migrations.py --configuration Release --no-build | 2 |
| Check the pull request title | 2 |
| Run dotnet test tests/ArchitectureTests/ArchitectureTests.csproj --no-build --configuration Release | 1 |

## Repeated mistakes

Steps that failed in 2 or more pull requests. Each is a candidate for a new rule in `AGENTS.md` or a test (see the agent error log).

| Failed step | Pull requests |
| --- | ---: |
| Unit and integration tests | 34 |
| Run dotnet test BreviERP.sln --no-build --configuration Release | 31 |
| Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 7 |
| Run dotnet build BreviERP.sln --no-restore --configuration Release | 3 |
| Check the pull request title | 2 |

## Pull requests that needed fixes

| PR | Failed runs | Failed steps | Review corrections |
| --- | ---: | --- | ---: |
| #262 feat(production): apply client answers on overuse, shipments | 1 | Check the pull request title | 0 |
| #261 feat(production): track fabric returns, work rates and task  | 1 | Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 0 |
| #252 feat(production): add fabric availability and model layers | 2 | Unit and integration tests | 0 |
| #231 docs: set commit format and no ai attribution rules | 1 | Check the pull request title | 0 |
| #229 Counterparty cards: link quotes to clients and filter card l | 1 | Unit and integration tests | 0 |
| #228 Redesign access rights: action labels, manager tasks and emb | 1 | Unit and integration tests | 0 |
| #227 Production list: stage rules, forecast of sewing orders, row | 1 | Unit and integration tests | 0 |
| #209 Recognize new purchase originals in a background task | 1 | Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 0 |
| #207 Deploy production on every merge to master (ADR-0018) | 1 | Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 0 |
| #200 Keep Domain types out of the Api layer | 1 | Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 0 |
| #199 Answer every API error with a Ukrainian ProblemDetails | 1 | Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 0 |
| #198 Add /health/ready, Telegram alert for outbox give-ups, depen | 1 | Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 0 |
| #193 Close stage-1 audit gaps: vulnerability check, Dependabot, b | 1 | Run dotnet test tests/HostApiTests/HostApiTests.csproj --no-build --configuration Release | 0 |
| #184 Add the staff activity log module and wire Crm and Productio | 3 | Run dotnet test tests/ArchitectureTests/ArchitectureTests.csproj --no-build --configuration Release, Unit and integration tests | 0 |
| #180 Database audit fixes and shared database rules | 2 | Run python3 tools/ci/migrations.py --configuration Release --no-build | 0 |
| #166 Minimal API part 6: Reference, Production and Accounting mod | 1 | Unit and integration tests | 0 |
| #165 Minimal API part 5: Identity module | 3 | Unit and integration tests | 0 |
| #164 Minimal API part 4: Reminders and Media modules | 3 | Unit and integration tests | 0 |
| #163 Minimal API part 3: Warehouse module | 3 | Unit and integration tests | 0 |
| #162 Minimal API part 2: Purchasing module | 3 | Unit and integration tests | 0 |
| #161 Minimal API part 1: endpoint snapshot, shared HTTP mapping,  | 3 | Unit and integration tests | 0 |
| #160 Architecture stage 10: final audit fixes and current feature | 3 | Unit and integration tests | 0 |
| #159 Architecture stage 9: tests grouped by module, CI selects on | 3 | Unit and integration tests | 0 |
| #158 Architecture stage 8: Host.Seed jobs are thin runners of mod | 3 | Unit and integration tests | 0 |
| #157 Stage 7 part 2: Api code uses no domain type except enums | 3 | Unit and integration tests | 0 |
| #156 Stage 7 part 1: Api folders by feature | 3 | Unit and integration tests | 0 |
| #155 Stage 6 part 2: one Infrastructure entry point per module, H | 3 | Unit and integration tests | 0 |
| #154 Stage 6 part 1: Infrastructure folders by aggregate and exte | 3 | Unit and integration tests | 0 |
| #153 Stage 5 part 3: Application use cases of Reference, Crm, Cat | 3 | Unit and integration tests | 0 |
| #152 Stage 5 part 2: Application use cases of Reminders, Accounti | 3 | Unit and integration tests | 0 |
| #151 Stage 5 part 1: use case folders in Media, Ai, Purchasing, W | 3 | Unit and integration tests | 0 |
| #150 Stage 4: Domain folders by aggregate | 3 | Unit and integration tests | 0 |
| #149 Jobs audit: move deploy and deployment scripts under tools | 3 | Unit and integration tests | 0 |
| #148 Outbox stage: transactional outbox for Telegram posts and pr | 3 | Unit and integration tests | 0 |
| #147 Stage 3c: keep only shared code in BuildingBlocks | 3 | Unit and integration tests | 0 |
| #146 Errors part 3: parse errors of uploads and sheets return res | 3 | Unit and integration tests | 0 |
| #145 Errors part 2b: business rules return results in Reference,  | 3 | Unit and integration tests | 0 |
| #144 Errors part 2a: business rules return results in seven modul | 3 | Unit and integration tests | 0 |
| #143 Errors part 1: shared Error and ErrorType, one result mappin | 3 | Unit and integration tests | 0 |
| #142 Validation, one global exception handler, module data isolat | 3 | Unit and integration tests | 0 |
| #141 Stage 3b: solution root props, CI test selection, today's ru | 3 | Unit and integration tests | 0 |
| #140 Stage 3: Catalog, Crm and Production contracts, module entry | 3 | Unit and integration tests | 0 |
| #139 Add module Contracts projects and move host adapters into mo | 5 | Run dotnet test BreviERP.sln --no-build --configuration Release, Unit and integration tests | 0 |
| #138 Adopt module Contracts and business folder rules (stage 1) | 5 | Run dotnet test BreviERP.sln --no-build --configuration Release, Unit and integration tests | 0 |
| #137 docs: add product screenshots and key figures to the README | 2 | Check the branch name | 0 |
| #93 feat(crm): «Ліди» — leads from the AI sheet, calls and «Подз | 2 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #80 feat(crm): client corrections — fabric line (R-31), КП witho | 2 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #63 «Рахунки на закупку»: Purchasing module, sheet sync, list AP | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #40 КП stage 3: send a КП from the manager's own Gmail | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #39 feat(crm): «Налаштування КП» and the КП PDF (stage 2) | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #36 feat(crm): new КП in «Менеджер сервісу» (stage 1), remove th | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #35 feat(catalog): «Імпорт цін» stage 2 — Monday АВ-Центр, 3C-Ма | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #34 feat(catalog): «Імпорт цін» — PPE supplier sources, discount | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #33 feat(identity): phone number when creating a staff account | 1 | Run dotnet build BreviERP.sln --no-restore --configuration Release | 0 |
| #32 Own staff profile: photo, name, phone; admin edits staff det | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #31 feat(media): photo previews and dimensions (MED-001 stage 3) | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #30 feat(catalog): client feedback — server list page, no review | 5 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #29 feat(identity): cookie sign-in like Kedr, staff accounts, cl | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #28 feat(catalog): automatic Sewing price publication (CAT-012) | 6 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #27 feat(media): photo library with folders (MED-001, stage 1 ba | 2 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #26 feat(catalog): prices on the product list and one-button rec | 6 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #25 feat(catalog): create products from admin pages (CAT-009) an | 7 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #24 feat(catalog): PPE product card supplier fields (CAT-008) | 7 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #23 feat(catalog): sewing product card summary and line comments | 7 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #22 feat(catalog): «Товари» page overview fields and list (CAT-0 | 7 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #21 feat(reference): product sections «Типи і розділи» from the  | 7 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #20 feat(crm): keep the last KeepinCRM client sync time | 7 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #18 feat(crm): clients from KeepinCRM with a daily sync step (CR | 8 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #15 Reference: operations from the Calculator sheet «Операції» ( | 8 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #14 feat(reference): fabrics and accessories fields from the Cal | 8 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #13 feat(reference): suppliers from KeepinCRM + shared daily syn | 8 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #6 docs(ideas): public catalog API for the new Brevi storefront | 2 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #5 docs(ideas): auth audit and plan to match Kedr sign-in | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #4 docs: drop NuGet version copies and add sections to pricing  | 1 | Run dotnet build BreviERP.sln --no-restore --configuration Release | 0 |
| #3 docs: speed up AI context search and fix stale indexes | 2 | Run dotnet build BreviERP.sln --no-restore --configuration Release | 0 |
| #2 Add SessionStart hook for Claude Code cloud sessions | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
| #1 Add CLAUDE.md that imports AGENTS.md | 1 | Run dotnet test BreviERP.sln --no-build --configuration Release | 0 |
