# NASIJ customer design journey — progress handoff

Source of truth: `docs/specs/NASIJ-Endpoints.md` (25 operations, base path `/api/v1`).
Branch: `AI-Integration`. Never push, never merge, never rewrite history.
Final handoff with verification tables: `docs/handoff/nasij-design-journey.md`.

## Repo identification

- Repo: NASIJ .NET 10 API (`NasijGradProject.slnx`), Clean Architecture:
  `Domain` / `Application` (MediatR CQRS, FluentValidation) / `Infrastructure` (EF Core, Npgsql, Hangfire, Serilog) / `API`.
- Auth: Bearer JWT, claims `ClaimTypes.NameIdentifier` (user id) and `ClaimTypes.Role` (role name).
  `Role`: `Admin = 0`, `Customer = 1`, `Designer = 2`, `Factory = 3`. Policies `AdminOnly`, `CustomerOnly`,
  `DesignerOnly`, `FactoryOnly`.
- Error envelope: `ErrorResponse { statusCode, code, errorMessage, detail? }`, validation adds `errors[]`.
  Localized via `x-locale` (`en` / `ar`). Codes in `Domain/Localization/ErrorCodes.cs`, templates in `ErrorMessages.cs`.
- Migrations (after this work): 7 total (6 `write` + 1 `read`). Last write migration
  `20261215082754_CustomerDesignJourney` (9 tables, **no seed rows**). No row level security.

## Actual baseline at the start of this round (after merging `main`)

- `git`: branch `AI-Integration` at `cd0d184` (merge of `main`), clean, equals `origin/AI-Integration`.
- Build: 0 errors, 40 NuGet advisory warnings (`NU1902`/`NU1903`), 0 compiler warnings.
- Tests: 261 passed, 0 failed (the 7 PostgreSQL tests returned early without `JOURNEY_TEST_PG`).
- Migrations: 7. `has-pending-model-changes`: clean.
- Note: the original pre-merge baseline was 160 tests / 16 warnings; `main` added 42 tests and the journey work 59;
  the NuGet audit warnings grew because new advisories were published for packages already referenced.

## Inventory of the 25 operations (result)

| # | Method | Route | Result |
|---|---|---|---|
| 1 | GET | `/designers` | KEEP `main`'s route (`DesignersController`, `CustomerOnly`, cursor pagination) |
| 2 | GET | `/designers/{designerId}` | CREATE (`DesignerJourneyController`, signed-in) |
| 3 | GET | `/designers/{designerId}/portfolio` | CREATE (signed-in) |
| 4 | GET | `/designers/{designerId}/reviews` | CREATE (signed-in) |
| 5 | GET | `/designers/{designerId}/design-options` | CREATE (signed-in) |
| 6 | GET | `/me/measurements` | CREATE (`CustomerOnly`) |
| 7 | PUT | `/me/measurements` | CREATE (`CustomerOnly`) |
| 8 | DELETE | `/me/measurements` | CREATE (`CustomerOnly`) |
| 9 | POST | `/attachments` | CREATE (`CustomerOnly`, rate-limited) |
| 10 | GET | `/attachments/{attachmentId}` | CREATE (`CustomerOnly`) |
| 11 | DELETE | `/attachments/{attachmentId}` | CREATE (`CustomerOnly`) |
| 12 | GET | `/me/inspirations` | CREATE (`CustomerOnly`) |
| 13 | POST | `/design-drafts` | CREATE (`CustomerOnly`, rate-limited) |
| 14 | GET | `/design-drafts` | CREATE (`CustomerOnly`) |
| 15 | GET | `/design-drafts/{draftId}` | CREATE (`CustomerOnly`) |
| 16 | PUT | `/design-drafts/{draftId}` | CREATE (`CustomerOnly`, rate-limited) |
| 17 | DELETE | `/design-drafts/{draftId}` | CREATE (`CustomerOnly`, rate-limited) |
| 18 | POST | `/design-drafts/{draftId}/submit` | CREATE (`CustomerOnly`, rate-limited) |
| 19 | GET | `/design-requests` | CREATE (`CustomerOnly`) |
| 20 | GET | `/design-requests/{requestId}` | CREATE (`CustomerOnly`) |
| 21 | GET | `/design-requests/{requestId}/events` | CREATE (`CustomerOnly`) |
| 22 | POST | `/design-requests/{requestId}/cancel` | CREATE (`CustomerOnly`) |
| 23 | GET | `/designer/design-requests` | CREATE (`DesignerOnly`) |
| 24 | GET | `/designer/design-requests/{requestId}` | CREATE (`DesignerOnly`) |
| 25 | POST | `/designer/design-requests/{requestId}/events` | CREATE (`DesignerOnly`) |

Added route: `GET /api/v1/attachments/{attachmentId}/content?exp=&sig=` (signed URL target, `[AllowAnonymous]`).
No pre-existing route or controller was modified (route 1 was already owned by `main`).

## Work done in this round (commits)

| Commit | Content |
|---|---|
| `d4c37cf` | Warnings 40 -> 0: AutoMapper 16.3.0, Identity.Core 10.0.16, JwtBearer 10.0.16, Bcl.Cryptography pinned 10.0.16; removed 4 unreachable-code warnings |
| `11d59b3` | Migration rewritten without seed rows (new `20261215082754_CustomerDesignJourney`); catalog + availability seeding removed from EF model |
| `66f08ce` | `tools/Nasij.DevSeeder` console tool: refuses non-local hosts, not referenced by the API, `IsPublishable=false`; seeds catalog, availability, smoke accounts and read-model summaries |
| `e68e5ac` | PostgreSQL tests (FK Restrict, deterministic lost-update, stronger invariants), route-table guard, path traversal, signed URL, privacy, extra validation tests; `scripts/smoke-journey.sh` |
| `2c12930` | Docs update for the PostgreSQL verification round |
| `7b95ea8` | Linux CI fix: strict storage-key validation (backslash, drive prefix, rooted path, empty/`.`/`..` segments) in `LocalAttachmentStorage` |

## Real PostgreSQL verification (portable PostgreSQL 16.4, temp folder outside repo)

- Download: `https://get.enterprisedb.com/postgresql/postgresql-16.4-1-windows-x64-binaries.zip` (338,727,828 bytes),
  extracted to `D:\tmp\pg16`, `initdb` + start with `-p 55432 -c listen_addresses=127.0.0.1`, `-A trust`.
  No installer, no Docker, no admin rights. Databases: `nasij_test` (first run), `nasij_loop` (loop + mutations),
  `nasij_smoke` (API smoke run). `JOURNEY_TEST_PG` passed inline only; never written to a file, never printed.
- Migrations from zero: fresh database, `dotnet ef database update --context WriteDbContext` applied all 6 write
  migrations; read migrations applied by `DatabaseInitializer` at API start on a fresh `nasij_smoke`.
- Seed query after migrate (fresh DB): `UserAccounts=0, Designers=0, Customers=0, DesignCatalogOptions=0,
  DesignerAvailabilities=0, DesignDrafts=0` -> no designer rows and no demo data in migrations.
- Full suite with `JOURNEY_TEST_PG`: see final gate in `nasij-design-journey.md` section 8 (278 tests including
  10 PostgreSQL tests; run twice).
- PostgreSQL concurrency class loop of 100 runs: 100 of 100 runs passed, 0 failed (613 s)..
- Protection-removal mutations caught (disable -> named test FAIL -> restore -> pass): idempotency unique index;
  unique draft-per-request index; attachment Restrict FK; `DesignDrafts.Version` concurrency token; `JourneyRequests.Status`
  concurrency token (deterministic two-context test); route authorization guard. Details in the final handoff.
- Smoke run on a real API process: 51 OK, 0 FAIL, `SMOKE RESULT: PASS`, including a real HTTP 429 on upload and the
  submit replay/conflict, designer transitions, cancel and illegal transition, wrong-role 403 and cross-owner 404.

## Verification summary (current)

- Build: 0 errors, 0 warnings (solution). Dev seeder tool: 0 warnings.
- Tests: 278 passed without PostgreSQL; 278 passed with `JOURNEY_TEST_PG` (final gate run twice).
- `has-pending-model-changes`: clean. Migrations: 7 (6 write + 1 read).
- Seed rows in migrations: 0 (all seeded by dev-only tool).
- Rate limit 429 over HTTP: VERIFIED (upload route, smoke run).
- Orphan attachment cleanup job: NOT IMPLEMENTED.
- CI: NOT executed.
- Full 25x4 HTTP coverage matrix (cross-owner, unauthenticated, wrong-role, response-equals-database):
  partially covered; see coverage matrix and debt list in `nasij-design-journey.md`.

## Decisions

- Local PostgreSQL: option (a) accepted by the user; portable zip downloaded to a temp folder outside the repo,
  throw-away databases per run. Hosted Supabase was never contacted or migrated.
- Seeding: no rows in migrations; dev-only seeder tool for local runs/tests.
- Catalog options: 22 rows invented for the spec example (6 keys appear in the spec example JSON, the rest are
  PROPOSED); kept in `DesignCatalogSeed`, seeded by the dev tool and test fixtures; product approval OPEN.
- Warnings: fixed by package updates + direct pin; no suppression.

## Blockers / open questions

See the 5 grouped questions at the end of the final report (coverage depth, catalog approval, retention/shirt rules,
designer attachment download, production seeding path).

## Status

- [x] Step 0 inventory + baseline
- [x] Contract doc + inventory
- [x] Migration + domain
- [x] Discovery + sizing + media
- [x] Drafts + submission + tracking + designer
- [x] Unit tests + PostgreSQL concurrency tests
- [x] Merge conflict resolution with `main`
- [x] Warnings fixed (40 -> 0)
- [x] Seed review + migration cleaned + dev seeder tool
- [x] Real PostgreSQL proofs + 100-run loop + 5 PostgreSQL mutation proofs
- [x] Real API smoke run with local PostgreSQL and real HTTP 429
- [x] Route-table guard, attachment security tests, privacy tests, extra validation tests
- [x] Final handoff + contract + progress docs
- [ ] Orphan cleanup job (open decision)
- [ ] Full 25x4 HTTP test matrix (debt)

## Round 2 (closing gaps) — progress log

- Baseline at start of round 2: branch `AI-Integration` at `aebdee6`, build 0 errors / 0 warnings,
  278 tests passed (the PostgreSQL tests returned early and were counted as passed; 1 doc test removed).
- Database tests are now real skips: `PostgresFactAttribute` sets `Skip` when `JOURNEY_TEST_PG` is unset,
  the class carries `[Trait("Category", "Database")]`, and `PostgresGuard` fails loudly if the variable is set
  but the database is unreachable. Without the variable: 269 passed, 8 skipped, 0 failed.
  With a disposable local PostgreSQL 16: 8/8 database tests passed, 0 skipped. Unreachable database: test failed
  with "JOURNEY_TEST_PG is set but the disposable local PostgreSQL database is unreachable".
- CI: new `database` job in `.github/workflows/ci.yml` with a `postgres:16` service; it enforces the
  exact database test count from `tests/NasijGradProject.Tests/database-test-baseline.txt` (equality) and
  zero skips in both the database-only run and the full run with the database. NOT VERIFIED in CI (not run here).
- Section 1 research started: AutoMapper has 1 empty profile (0 mappings) and no `IMapper` use in code;
  package license metadata read; work continues after this push.
