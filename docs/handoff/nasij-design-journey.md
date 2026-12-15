# NASIJ customer design journey — handoff

Branch `AI-Integration`. Source of truth: `docs/specs/NASIJ-Endpoints.md`.
Live contract: `docs/backend/nasij-api-contract.md`.
Companion progress log: `docs/handoff/nasij-progress.md`.

## 1. Status (2026-12-15, after the real-PostgreSQL verification round)

- Implemented: 25 spec operations (route 1 kept from `main`, the other 24 created) + 1 added signed content route,
  9 tables in one migration (no seeded rows), status machine, idempotency, concurrency headers, storage abstraction,
  configuration-driven rate limits, dev-only seeder tool, local smoke script.
- VERIFIED locally against a disposable portable **PostgreSQL 16.4** (127.0.0.1:55432, outside the repo):
  - all write migrations applied from zero, read migrations applied by API startup;
  - full test suite passed twice with `JOURNEY_TEST_PG` set (278 tests, 0 failed);
  - PostgreSQL concurrency test class run in a loop of 100 runs (result in section 7);
  - 5 PostgreSQL-only protection-removal mutations caught (section 7);
  - real API process smoke run: 51 checks passed, 0 failed, including a real HTTP 429 (section 7).
- VERIFIED locally without PostgreSQL: build 0 errors / 0 warnings, 278 tests pass, route-table guard,
  path traversal / signed URL / privacy tests.
- NOT VERIFIED: CI (not executed, nothing pushed), orphan cleanup job (does not exist), full 25x4 HTTP route matrix
  (see section 7 table), designer download of attachments (no signed URL is issued to designers yet).
- Nothing was pushed, merged, or renamed. No hosted database was contacted. No `.env` file was opened.

## 2. What was done

### Commits (current branch, local only; no push, no merge, no history rewrite)

| Commit | Content |
|---|---|
| `6739d8f` | Contract doc `docs/backend/nasij-api-contract.md` + inventory/progress `docs/handoff/nasij-progress.md` |
| `ad1e079` | Entities, enums, EF configurations, migration `CustomerDesignJourney`, designer availability at registration |
| `94814c8` | Discovery, measurements, media routes; storage + signed URL; `IAttachmentStorage` |
| `3c5c17d` | Drafts, submission, tracking, designer routes; rate limiting; appsettings sections |
| `0fa656b` | Journey unit tests + PostgreSQL concurrency tests |
| `db24d23` | Enum/numeric parsing fixes found by the tests |
| `65bc04c` | First handoff + progress docs |
| `cd0d184` | Merge of `main` into `AI-Integration` and conflict resolution (kept `main`'s `GET /designers`, fixed `ErrorMessages.cs` encoding) |
| `d4c37cf` | Package updates (AutoMapper 16.3.0, Identity.Core 10.0.16, JwtBearer 10.0.16, Bcl.Cryptography 10.0.16 pinned); removed unreachable code; **warnings 40 -> 0** |
| `11d59b3` | Removed all seed rows from the journey migration (new migration `20261215082754_CustomerDesignJourney`, 0 inserts, 0 SQL seed) |
| `66f08ce` | Dev-only seeder tool `tools/Nasij.DevSeeder` (refuses non-local databases, not referenced by the API, `IsPublishable=false`) |
| `e68e5ac` | PostgreSQL FK + lost-update tests, route-table guard, path traversal, signed URL, privacy and remaining spec validation tests; smoke script `scripts/smoke-journey.sh` |
| `7b95ea8` | Linux CI fix: `LocalAttachmentStorage.ResolvePath` now rejects backslashes, drive/URI prefixes, rooted paths and empty/`.`/`..` segments on every OS (the path-traversal tests failed on Linux only) |
| (next) | Handoff + contract + progress docs update for this round |

### Routes (final inventory result for the 25 operations)

| # | Method | Route | Result |
|---|---|---|---|
| 1 | GET | `/designers` | KEEP `main`'s route (`DesignersController`, `CustomerOnly`, cursor pagination, `CursorPageResponse<DesignerCardDto>`) |
| 2-5 | GET | `/designers/{id}`, `/portfolio`, `/reviews`, `/design-options` | CREATE (`DesignerJourneyController`, any signed-in user) |
| 6-8 | GET/PUT/DELETE | `/me/measurements` | CREATE (`CustomerOnly`) |
| 9-11 | POST/GET/DELETE | `/attachments`, `/attachments/{id}` | CREATE (`CustomerOnly`, upload rate-limited) |
| 12 | GET | `/me/inspirations` | CREATE (`CustomerOnly`) |
| 13-17 | POST/GET/GET/PUT/DELETE | `/design-drafts`, `/design-drafts/{id}` | CREATE (`CustomerOnly`, writes rate-limited) |
| 18 | POST | `/design-drafts/{id}/submit` | CREATE (`CustomerOnly`, submit rate-limited) |
| 19-22 | GET/GET/GET/POST | `/design-requests`, `/{id}`, `/{id}/events`, `/{id}/cancel` | CREATE (`CustomerOnly`) |
| 23-25 | GET/GET/POST | `/designer/design-requests`, `/{id}`, `/{id}/events` | CREATE (`DesignerOnly`) |

Added route (PROPOSED): `GET /api/v1/attachments/{id}/content?exp=&sig=` (signed URL target, `[AllowAnonymous]`).
Route totals: 25 spec routes + 1 added route. Existing routes touched: none (no UPDATE).

Divergences from spec kept: `GET /designers` is `CustomerOnly` (stricter) with cursor pagination; attachment content
route trusts the HMAC signature instead of a bearer token (the URL is short-lived and per-attachment).

### New tables (one migration, 7 migrations total = 6 write + 1 read)

`DesignDrafts`, `JourneyRequests` (unique `DraftId`), `JourneyRequestEvents`, `Attachments`, `AttachmentReferences`
(Restrict FK to attachments), `MeasurementProfiles` (unique `CustomerId`), `DesignCatalogOptions` (empty after
migration), `DesignerAvailabilities` (empty after migration), `IdempotencyRecords` (unique customer+scope+key).
Concurrency token: `DesignDrafts.Version`, `JourneyRequests.Status`.

## 3. Decisions

- Auth: existing Bearer JWT unchanged (Customer = 1, Designer = 2, policies `CustomerOnly` / `DesignerOnly`).
  Identity always from `ClaimTypes.NameIdentifier`.
- Status machine: one function `JourneyTransitions.Apply`; `JourneyRequests.Status` is a concurrency token.
  Cancel-vs-designer race has one winner; the loser gets `409 invalid_status_transition`.
- Idempotency: `IdempotencyRecords` per customer + scope (`PUT:draft:{id}`, `POST:submit:{id}`). Stored result is read
  before the `If-Match` check; different hash -> 409. Unique index is the database-level guard.
- `If-Match` missing -> 428; stale -> 412; `ETag` returned. Submit requires `Idempotency-Key` (400 if missing).
- Submit is one PostgreSQL transaction: request + first event + snapshot + draft flip + attachment references.
  Same key replays 201; different key -> 409 `draft_already_submitted`.
- Measurements: `MeasurementProfiles` (one row per customer); guided/deferred; shirt guided ->
  400 `shirt_sizing_requires_approval` (OPEN); legacy `Measurements` untouched.
- Media: `IAttachmentStorage` (local disk, `Attachments:Root`); unset -> 503; content type from bytes; HMAC signed URLs.
- Rate limits: `RateLimits:Attachments|DraftWrites|DraftSubmit` in configuration; startup throws if missing.
- Seed data: **no seed rows in any migration**. Catalog options, designer availability and smoke accounts are seeded
  only by the dev-only tool `tools/Nasij.DevSeeder`, which refuses any host other than `127.0.0.1` / `localhost` / `::1`.
  Reason for editing the unapplied migration instead of adding a corrective one: it was never applied to any shared
  database, so the single migration stays clean and `has-pending-model-changes` stays empty.

## 4. Seed review result (migration `20261215082754_CustomerDesignJourney`)

| Table | Rows inserted by migration | Sample keys |
|---|---|---|
| `DesignCatalogOptions` | 0 | - |
| `DesignerAvailabilities` | 0 | - |
| `Designers` / `UserAccounts` / `Customers` | 0 | - |
| All other new tables | 0 | - |

Proof: on a fresh database after `dotnet ef database update --context WriteDbContext`, counts were
`UserAccounts=0, Designers=0, Customers=0, DesignCatalogOptions=0, DesignerAvailabilities=0, DesignDrafts=0`.
The catalog option list (22 rows: garments blazer/dress/shirt, styles classic/modern, colors olive/black/white/navy,
fits regular/slim/relaxed, materials linen/cotton/wool, detail pocket flap/patch, extra initials) was invented for the
spec example (keys `classic`, `olive`, `regular`, `linen`, `flap`, `initials` are in the spec example JSON; the rest are
PROPOSED). It now lives only in `DesignCatalogSeed` + the dev seeder and is marked PROPOSED in the contract; SQL smoke
tests and the API unit tests seed it in test fixtures. It still needs product approval before production (OPEN).

## 5. Assumptions

- DTO fields not in the spec are marked **PROPOSED** in the contract.
- `GET /me/measurements` without a saved profile answers 404 `measurement_profile_not_found`.
- `DELETE /me/measurements` is idempotent (204 even when nothing was saved).
- Choice objects `{ state: selected|delegated, ... }`; selected needs one value; delegated carries none; omitted = unset.
- Guided/deferred values must be plausible (cm body 20-250, limb 5-150; in body 8-100, limb 2-60).
- Attachment purpose -> type family: image purposes accept images; `voiceNote` accepts audio and needs `audioConsent`.
- `deadlineDate` is date-only `yyyy-MM-dd` (`DateOnly`, no timezone conversion) and only for `specificDate`.
- Rate-limit values in `appsettings.json` are defaults that operators can override.

## 6. Open decisions (recorded, not decided)

| Decision | Recommended default | Status |
|---|---|---|
| Upload limits | config: image 5 MB, audio 10 MB | configurable, used |
| Audio consent | `audioConsent: true` required, text in `Attachments:AudioConsentText` | configurable, used |
| Retention of voice recordings and measurements | keep until the customer deletes; purge out of scope | OPEN |
| Shirt measurement rules | reject guided shirt sizing (`shirt_sizing_requires_approval`) | OPEN, blocked |
| Inspiration source | ready attachment with purpose `inspiration` | implemented as default |
| Designer onboarding and data source | dev seeder in dev only; production admin flow out of scope | OPEN (seeding removed from migrations) |
| Review authorship | read existing `DesignReviews`, no author/rating exposed | OPEN |
| Catalog option list approval | approve the 22 PROPOSED option rows before production | OPEN |
| Orphan attachment cleanup job | not implemented (no spec route/job) | OPEN |
| Designer download of customer attachments | signed URL issued to designers; not implemented | OPEN |

## 7. Verification output

### Build, tests, migrations

- `dotnet build NasijGradProject.slnx -v q`: **0 errors, 0 warnings** (was 40 NU advisory warnings).
- Full suite (`dotnet test tests/NasijGradProject.Tests/NasijGradProject.Tests.csproj`) without PostgreSQL: 278 passed,
  0 failed (the 10 PostgreSQL tests return early when `JOURNEY_TEST_PG` is unset and are counted as passed; they are
  NOT a proof without the variable).
- Full suite WITH `JOURNEY_TEST_PG` pointing at the local database: see section 8 raw tails (run twice).
- `dotnet ef migrations has-pending-model-changes --context WriteDbContext`: clean.
- Migrations: 7 total (6 write + 1 read).

### Warnings result

Before this round: 40 warnings, all NuGet advisories (`NU1902` / `NU1903`). Unique advisories:
AutoMapper 16.2.0 (direct, `GHSA-gpwp-5797-mjff`, `GHSA-6vhm-j9h7-f9gh`); Microsoft.Extensions.Identity.Core 10.0.9
(direct in Application, transitive to the other projects, `GHSA-fq9x-gv3c-8fxr`, `GHSA-47j5-f64q-w7xc`);
Microsoft.Bcl.Cryptography 10.0.2 (transitive via the ASP.NET/JWT packages, `GHSA-jhxf-6qff-p2jg`).
The journey work added **no** package reference (`git diff` on csproj files since the pre-work commit was empty); the
increase from the 16-warning baseline came from advisories published against packages already referenced by the repo.
Fix: AutoMapper 16.3.0, Microsoft.Extensions.Identity.Core 10.0.16, Microsoft.AspNetCore.Authentication.JwtBearer
10.0.16, and Microsoft.Bcl.Cryptography pinned to 10.0.16 in `NasijGradProject.Application.csproj`. No warning was
suppressed. Dev seeder tool: 0 warnings (Newtonsoft.Json 13.0.3 pinned for its transitive 11.0.1 advisory).

### Real PostgreSQL proofs (portable PostgreSQL 16.4, `127.0.0.1:55432`, temp folder outside the repo)

Setup: downloaded `https://get.enterprisedb.com/postgresql/postgresql-16.4-1-windows-x64-binaries.zip` (338,727,828
bytes) to `D:\tmp\pg16`, extracted, `initdb -U postgres -A trust -E UTF8`, started with
`-p 55432 -c listen_addresses=127.0.0.1`. Throw-away databases created per purpose. `JOURNEY_TEST_PG` was passed
inline to each test command only, never written to a file, never printed. No Docker, no installer, no admin rights.

- Migrations from zero: fresh `nasij_loop` database, `dotnet ef database update --context WriteDbContext` applied all
  write migrations. Read migrations applied by the dev seeder / API startup on fresh `nasij_smoke`.
- Concurrency test class run twice as part of the full suite with `JOURNEY_TEST_PG`: 10/10 passed both times
  (9 real tests + 1 documentation test).
- Loop of 100 runs of `JourneyPostgresConcurrencyTests`: 100 of 100 runs passed (0 failed; 613 seconds; 100 TRX files and 100 per-run logs written outside the repo; bad_logs=0). The PostgreSQL server log had no FATAL/PANIC; its ERROR lines are the expected duplicate-key and constraint violations from the race/negative tests and the mutation runs.
  Raw logs and TRX files were written per run outside the repo with failure output captured. The loop stops at the
  first failing run; all runs after run 1 are independent fixtures in the same database.

### PostgreSQL-only protection mutations (disable -> named test FAIL -> restore -> pass)

| # | Protection disabled | How | Named test that failed | Restore |
|---|---|---|---|---|
| 1 | Idempotency unique index under 20 concurrent same-key submits | `DROP INDEX write."IX_IdempotencyRecords_CustomerId_Scope_Key"` | `ConcurrentSubmits_SameKey_CreateOneRequestWithIdenticalResponses` FAILED; after `CREATE UNIQUE INDEX ...` PASSED | recreated identical unique index |
| 2 | Unique draft-per-request index under 20 concurrent different-key submits | `DROP INDEX write."IX_JourneyRequests_DraftId"` | `ConcurrentSubmits_DifferentKeys_CreateExactlyOneRequest` FAILED (mutation produced duplicate requests for one draft; database restored from zero afterwards) | recreated unique index on clean database; test PASSED |
| 3 | Attachment-in-use FK Restrict | `ALTER TABLE write."AttachmentReferences" DROP CONSTRAINT "FK_AttachmentReferences_Attachments_AttachmentId"` | `DatabaseRejectsDeletingAttachmentReferencedByASubmittedRequest` FAILED; after restoring the FK PASSED | orphan row from the mutated run cleaned, FK re-added as `ON DELETE RESTRICT` |
| 4 | `DesignDrafts.Version` concurrency token under concurrent PUT with same If-Match | removed `.IsConcurrencyToken()` in `JourneyConfigurations.cs` | `ConcurrentPuts_SameIfMatch_HaveOneWinnerAnd412ForTheRest` FAILED; after `git checkout` + rebuild PASSED | file restored |
| 5 | `JourneyRequests.Status` concurrency token for cancel vs designer decision | removed `.IsConcurrencyToken()` in `JourneyConfigurations.cs` | `CancelAndAcceptLoadedTogether_StatusConcurrencyTokenRejectsTheStaleSave` FAILED; after restore PASSED. Note: the timing-based `CancelVersusDesignerAccept_...` test still passed without the token because task scheduling often serialises the two handlers; the deterministic two-context test was added to make the token observable | file restored |
| 6 | Route guard (authorization attribute) | changed `DesignerJourneyController` from `[Authorize]` to `[Authorize(Policy = "CustomerOnly")]` | `RouteTable_HasAll25SpecRoutesWithMethodPathSuccessCodeAndAuthorization` FAILED; after restore PASSED | file restored |

Earlier InMemory mutations (7) remain valid for the unit-test level: stored idempotency check, If-Match check,
transition guard, request ownership, attachment in-use handler guard, brief attachment ownership, delete-submitted guard.

### Real API smoke run (same local PostgreSQL)

Script: `scripts/smoke-journey.sh` (bash + curl + node JSON reader; prints status codes only, never tokens or bodies).
API: built DLL started from a temp working directory (so the repo `.env` is not discovered), local connection
variables set inline, `ATTACHMENTS_ROOT` in temp, `RateLimits__Attachments__PermitLimit=3`, `DraftSubmit` raised to
100 for the run. Accounts/catalog seeded by `tools/Nasij.DevSeeder` on local database `nasij_smoke`.
Result: **51 OK, 0 FAIL, `SMOKE RESULT: PASS`**. Covered: login customer/designer/other customer; search designers;
design-options; measurements 404 -> PUT -> GET -> DELETE -> 404; start draft 201; replace with spec example JSON 200;
stale If-Match 412; missing If-Match 428; keyed PUT replay 200 and same key + different payload 409; uploads 201 x3
then real HTTP 429 with code `too_many_requests`; submit without key 400; submit 201; replay 201 with same requestId;
different key 409 `draft_already_submitted`; list/read request/events; designer list/read; designer `inReview` 201;
designer `needsClarification` 201; customer cancel from `needsClarification` 200 `cancelled`; illegal designer
transition 409 `invalid_status_transition`; second cancel 409; wrong role 403 both directions; other customer gets
404 for request, events, draft and attachment.
Nuance: "reuse the key with a different payload (409)" is provable on keyed `PUT /design-drafts/{id}` (done). For
`POST /submit` the input hash covers the frozen draft, and a submitted draft cannot change, so the only same-key
different-payload case for submit is a different draft, which is a different scope by design and is not a 409.
A repeat submit with a different key gives 409 `draft_already_submitted`.
After the run the server and database were stopped and temp files deleted (see section 8).

### Coverage matrix (route -> tests)

Legend: X = covered by an automated test at some level; H = HTTP smoke check on the real API; - = missing.
`DB-eq` = response fields compared against stored database rows.

| # | Route | Cross-owner | Unauthenticated | Wrong role | DB-eq |
|---|---|---|---|---|---|
| 1 | GET `/designers` | - (list; scoped by query) | route guard only | H (designer -> 403) | - |
| 2 | GET `/designers/{id}` | - | route guard only | route guard | handler test (profile fields) |
| 3 | GET `/designers/{id}/portfolio` | - | route guard only | route guard | X (total count) |
| 4 | GET `/designers/{id}/reviews` | - | route guard only | route guard | X (comments) |
| 5 | GET `/designers/{id}/design-options` | - | route guard only | route guard | H + X (keys/sizes/rules) |
| 6-8 | `/me/measurements` | per-user table, unique `CustomerId` | route guard only | route guard | X (method/chest) |
| 9-11 | `/attachments` | X (handler 404, H 404) | route guard only | route guard | X (content type/size) |
| 12 | GET `/me/inspirations` | X (only own ready rows) | route guard only | route guard | X (total count) |
| 13-18 | `/design-drafts*` | X (draft 404; H 404) | route guard only | route guard + H 403 | X (version/brief/status) |
| 19-22 | `/design-requests*` | X (request/events 404; H 404) | route guard only | route guard + H 403 | X (status/events) + H |
| 23-25 | `/designer/design-requests*` | X (other designer 404, list empty) | route guard only | route guard + H 403 | X (detail/event) |

Gap to close later: unauthenticated 401 is proven only by the route-guard (the policy requires a token) and by the
real HTTP smoke for a couple of routes, not by a per-route HTTP 401 test. Cross-owner is tested at handler level for
all owner-scoped routes and at HTTP level for representative routes. This matrix is recorded as debt.

### Attachment security tests

- Path traversal: `LocalStorage_RejectsKeysThatEscapeTheRoot` (`../`, `..\`, `sub/../../`, absolute path) throws
  `InvalidOperationException`; `LocalStorage_WritesReadsAndDeletesInsideTheRoot` proves normal use.
- Content sniffing: `Upload_DetectsRealContentType_AndRejectsMismatchedPurpose` (PNG named `.exe`, text named `.png`,
  audio purpose with PNG); size limit: `Upload_WithoutStorage_Is503_AndOversizeIs413`.
- Signed URL: `SignedUrl_RejectsTamperedExpiredOrForeignSignatures` and
  `ContentRoute_WithRealSigner_RejectsTamperedAndExpiredUrls` (real `AttachmentUrlSigner` + fixed clock).
- Download route: signed URL target is `[AllowAnonymous]` by design and checks HMAC + expiry; metadata route
  (`GET /attachments/{id}`) and delete are owner-scoped (`AttachmentMetadata_IsOwnerScoped_AndDeleteInUseIs409`).
  Designers do not receive signed URLs yet (OPEN).
- Delete in use: handler 409 test + PostgreSQL Restrict FK test + race invariant test.
- Orphan cleanup job: NOT IMPLEMENTED (no job exists; open decision).

### Privacy tests

- `LoggingBehavior_NeverLogsMeasurementValues`: capture logger on success and error path; measurement values never
  appear in log lines (only request name and elapsed ms).
- `MeasurementValidationErrors_DoNotEchoSubmittedValues` and `UploadErrors_NeverEchoFileBytes`:
  error codes/messages never echo the submitted value or the file bytes; failed upload stores nothing.
- Journey handlers accept no `ILogger`, and the request logging middleware logs route/status only.

### Remaining spec validation tests added

`DraftStep_UnknownStepIsRejected_AllSpecStepsAreAccepted`, `Budget_MustBeWholeNonNegativePiasters`,
`DeadlineDate_IsDateOnly_OnlyForSpecificDate` (accepts `2028-02-29`, rejects `10/01/2027`, `2027-13-40`, ISO datetime;
stores `DateOnly`; rejects date with `flexible`). Existing tests cover catalog keys vs designer availability, guided
measurements, sizes `xs..xxl`, submit requirements per starting method (directPiece, photoReference,
occasionDiscovery, writtenIdea, voiceIdea), predicted 428/412/409 cases and ownership 404s.

## 8. Quality gate raw tails (final run of this round)

```
=== BUILD ===
    0 Error(s)
    0 Warning(s)
Build succeeded.
=== FULL SUITE (no PG) run 1 ===
Passed!  - Failed:     0, Passed:   278, Skipped:     0, Total:   278, Duration: 2 s - NasijGradProject.Tests.dll (net10.0)
=== FULL SUITE (no PG) run 2 ===
Passed!  - Failed:     0, Passed:   278, Skipped:     0, Total:   278, Duration: 2 s - NasijGradProject.Tests.dll (net10.0)
=== DB SUITE (fresh nasij_final) run 1 ===
Passed!  - Failed:     0, Passed:   278, Skipped:     0, Total:   278, Duration: 4 s - NasijGradProject.Tests.dll (net10.0)
=== DB SUITE run 2 ===
Passed!  - Failed:     0, Passed:   278, Skipped:     0, Total:   278, Duration: 4 s - NasijGradProject.Tests.dll (net10.0)
=== PENDING MODEL CHANGES ===
No changes have been made to the model since the last migration.
=== GIT STATUS ===
 M docs/backend/nasij-api-contract.md
 M docs/handoff/nasij-design-journey.md
 M docs/handoff/nasij-progress.md
```

All commands were run after the last code change and before the docs-only commit that added these lines.
The database tests ran on a fresh `nasij_final` database (migrations from zero inside the test fixture).

## 9. Constraints

- Never push, merge, rename the branch or rewrite history.
- Never touch frontend/mobile code. Never open/print/copy `.env`.
- Never connect to or migrate the hosted Supabase database. Only disposable local PostgreSQL was used.
- Measurements are sensitive: no handler logs them; logs carry route-level errors only.

## 10. Do-not-redo list

- Do not add a second authentication scheme; JWT + policies already fit the spec.
- Do not reuse or rename the old `DesignRequest` table or the legacy `Measurements` table.
- Do not add seed rows to migrations again; use `tools/Nasij.DevSeeder` for local data.
- Do not hardcode rate limits or upload limits; they live in configuration.
- Do not claim CI passed; CI was not executed.

## Debt list

- Unauthenticated 401 and cross-owner tests at HTTP level are not done for every one of the 25 routes (matrix above).
- Orphan attachment cleanup job not implemented.
- Designers do not get signed URLs for customer attachments (download path OPEN).
- 3 InMemory-only protections remain unit-test level (idempotency stored-result check, If-Match header check, transition
  guard) although their database-level counterparts are now proven on PostgreSQL.
- `DesignerLookup.RequireAsync` returns a list for a single lookup (cosmetic).
- Response shapes and catalog option list marked PROPOSED need product/Flutter confirmation.
- Open decisions (retention, shirt rules, review authorship, designer onboarding in production) need approval.
