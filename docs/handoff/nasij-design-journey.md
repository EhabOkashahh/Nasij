# NASIJ customer design journey — handoff

Branch `AI-Integration`. Source of truth: `docs/specs/NASIJ-Endpoints.md`.
Live contract: `docs/backend/nasij-api-contract.md`.

## 1. Status

- Implemented: 25 spec operations (all CREATE) + 1 added signed content route, 9 tables in one migration, catalog seed,
  request status machine, idempotency, concurrency headers, storage abstraction, configuration-driven rate limits.
- Verified locally: build, 219 tests twice, `has-pending-model-changes`, 7 protection-removal mutations.
- NOT verified: anything against a real PostgreSQL (concurrency tests, smoke run), rate-limit 429 through the real
  HTTP pipeline, and 4 protection mutations that need PostgreSQL.
- CI was not executed (no push). Nothing was pushed, merged or renamed.

## 2. What was done

### Commits (current branch, local only)

| Commit | Content |
|---|---|
| `6739d8f` | Contract doc `docs/backend/nasij-api-contract.md` + inventory/progress `docs/handoff/nasij-progress.md` |
| `ad1e079` | Entities, enums, EF configurations, migration `20261215073513_CustomerDesignJourney`, catalog seed, designer availability at registration |
| `94814c8` | Discovery, measurements, media routes; storage + signed URL; `IAttachmentStorage` |
| `3c5c17d` | Drafts, submission, tracking, designer routes; rate limiting; appsettings sections |
| `0fa656b` | Journey unit tests + PostgreSQL concurrency tests |
| (next) | Enum/number parsing fixes found by the tests, final handoff docs |

### Routes (final inventory result for the 25 operations)

All 25: **CREATE** (no route existed; no CONFLICT). See the full table in `nasij-progress.md`.

| # | Method | Route | Result |
|---|---|---|---|
| 1 | GET | `/designers` | KEEP main's route (already existed: `DesignersController`, `CustomerOnly`, cursor pagination, `CursorPageResponse<DesignerCardDto>`). Our duplicate was removed. |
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

### Merge conflict resolution (main -> AI-Integration)

- `DesignersController.cs` (add/add): kept main's public `GET /designers` (CustomerOnly, cursor pagination). Moved our
  four sub-routes to `DesignerJourneyController.cs`. Removed our duplicate `GetDesignersQuery` and its test.
- `RegisterUserCommandHandler.cs`: kept main's unit-of-work structure and added our designer availability rows before
  `unitOfWork.SaveChangesAsync(...)`.
- `ErrorMessages.cs`: kept our branch's UTF-8 content (correct Arabic). Main's copy had mojibake (Arabic text corrupted
  by a wrong encoding in an earlier commit); no error codes differed. No journey code was lost.
- Divergence from spec kept: `GET /designers` is `CustomerOnly` (stricter) and uses cursor pagination, not
  `pageIndex`/`pageSize`.

### New tables (one migration, 7 migrations total = 6 write + 1 read)

`DesignDrafts`, `JourneyRequests` (unique `DraftId`), `JourneyRequestEvents`, `Attachments`, `AttachmentReferences`
(Restrict FK to attachments), `MeasurementProfiles` (unique `CustomerId`), `DesignCatalogOptions` (seeded, 22 rows),
`DesignerAvailabilities` (seeded for existing designers by SQL), `IdempotencyRecords` (unique customer+scope+key).
Concurrency token: `DesignDrafts.Version`, `JourneyRequests.Status`.

## 3. Decisions

- Auth: existing Bearer JWT is used unchanged (Customer = 1, Designer = 2, policies `CustomerOnly` / `DesignerOnly`).
  Identity always from `ClaimTypes.NameIdentifier`. No second scheme.
- Status machine: one function `JourneyTransitions.Apply`. Handlers never assign `Status` directly.
  `JourneyRequests.Status` is a concurrency token so cancel-vs-designer race has one winner; the loser gets
  `409 invalid_status_transition`.
- Idempotency: `IdempotencyRecords` per customer + scope (`PUT:draft:{id}`, `POST:submit:{id}`). Stored result is read
  before the `If-Match` check; hash = SHA-256 of canonical body/draft state; different hash -> 409.
- `If-Match` missing -> 428 `precondition_required` (assumption); stale -> 412 `precondition_failed`; `ETag` returned.
- Submit is one transaction on PostgreSQL (`BeginTransaction`), inserts request + first event (`submitted -> submitted`,
  actor customer), snapshots brief and measurement profile, flips the draft, moves draft attachment references to the
  request. Unique `DraftId` index + unique idempotency index map race losers to 409.
- Submission duplicate behaviour: same key replays the stored 201; different key -> `409 draft_already_submitted`;
  `requestId` recoverable from `GET /design-drafts/{draftId}`.
- Measurements: new `MeasurementProfiles` table (one row per customer). Guided: unit + required fields for blazer/dress;
  shirt -> 400 `shirt_sizing_requires_approval` (OPEN). Deferred: partial values allowed, snapshot at submit is only
  `{ "method": "deferred" }`. Legacy `Measurements` table untouched.
- Media: `IAttachmentStorage` + local disk root from `Attachments:Root`; unset -> 503 `storage_not_configured`.
  Content type detected from bytes (PNG/JPEG/GIF/WebP, WebM/OGG/WAV/MP3/M4A). Signed URLs via HMAC-SHA256.
- Rate limits: `RateLimits:Attachments|DraftWrites|DraftSubmit` in configuration (per user id fixed window, 429 envelope);
  startup throws if the section is missing (values are not hardcoded).
- Discovery: designers/portfolio/reviews read existing tables (`UserAccounts`/`Designers`, `PortfolioItems`,
  `DesignReviews` via `Designs`). Catalog + availability are seeded tables; new designers get availability rows at
  registration.

## 4. Assumptions

- DTO fields not in the spec are marked **PROPOSED** in the contract (list shapes, request/response field names,
  `designReference` attachment purpose, `audioConsent`, `note`, `occasion`, `writtenIdea`, `photoReferenceImageId`,
  `voiceRecordingId`, `currentStep` names).
- `GET /me/measurements` without a saved profile answers 404 `measurement_profile_not_found`.
- `DELETE /me/measurements` is idempotent (204 even when nothing was saved).
- Choice objects: `{ state: selected|delegated, key?, customColor?, text?, placement?, attachmentId? }`;
  `selected` needs one value; `delegated` carries no value; omitted choice = unset.
- Guided/deferred values must be plausible (cm body 20-250, limb 5-150; in body 8-100, limb 2-60).
- Attachment purpose -> type family: image purposes accept images; `voiceNote` accepts audio and needs `audioConsent`.
- Rate-limit values in `appsettings.json` are defaults that operators can override by config/env.

## 5. Open decisions (recorded, not decided)

| Decision | Recommended default | Status |
|---|---|---|
| Upload limits | config: image 5 MB, audio 10 MB | configurable, used |
| Audio consent | `audioConsent: true` required, text in `Attachments:AudioConsentText` | configurable, used |
| Retention of voice recordings and measurements | keep until the customer deletes; purge out of scope | OPEN |
| Shirt measurement rules | reject guided shirt sizing (`shirt_sizing_requires_approval`) | OPEN, blocked |
| Inspiration source | ready attachment with purpose `inspiration` (no create route in spec) | implemented as default |
| Designer onboarding and data source | seeded catalog + availability; seeded at registration | assumption |
| Review authorship | read existing `DesignReviews`, no author/rating exposed | OPEN |

## 6. Spec-vs-repo findings

- Repo already had Bearer JWT with role names Customer/Designer; no auth change was needed.
- Existing `DesignRequest` entity/table is a different, older customer-brief table. The journey uses `JourneyRequests`;
  the old entity is unchanged.
- Existing `Measurements` table holds legacy labelled rows; the journey profile is a new `MeasurementProfiles` table.
- No storage abstraction and no rate limiting existed in the repo; both were added.
- No designer-review table exists; reviews are read from `DesignReviews` via `Designs`.
- No designer catalog/availability data exists; seeded tables were added.
- One namespace conflict avoided: feature namespace `Journey.DesignerRequests` (not `Journey.Designer`), because
  `Designer` is also an entity name.

## 7. Current state with verification output

- `dotnet build NasijGradProject.slnx -v q`: **0 errors, 40 warnings**, all NuGet advisory warnings
  (`NU1902`/`NU1903` for AutoMapper, Identity.Core, Bcl.Cryptography). Baseline before the work: 16 warnings of the same
  kind (restore re-audit reported more packages). **0 compiler warnings.**
- `dotnet test tests/NasijGradProject.Tests/NasijGradProject.Tests.csproj --no-build` (run twice):
  after merging `main`: `Passed! - Failed: 0, Passed: 261, Skipped: 0, Total: 261`. Baseline: 160; main added 42;
  this feature added 59 (52 unit tests in `Journey/JourneyTests.cs`, 7 PostgreSQL tests in
  `Journey/JourneyPostgresConcurrencyTests.cs`). Before the merge the run was 219/219.
- `dotnet ef migrations has-pending-model-changes --context WriteDbContext`: "No changes have been made to the model
  since the last migration."
- Migrations count: 7 total (6 write + 1 read); baseline 6 (5 write + 1 read).
- Protection-removal mutations (edit, run focused test, restore original text, run recorded):

| Protection | Result |
|---|---|
| Stored idempotency result checked first (`PUT`) | test FAILED when removed (caught) |
| `If-Match` version check (`PUT`) | test FAILED when removed (caught) |
| Transition guard (`JourneyTransitions.Apply`) | test FAILED when removed (caught) |
| Request ownership filter (`GET /design-requests/{id}`) | test FAILED when removed (caught) |
| Attachment in-use guard (delete) | test FAILED when removed (caught on InMemory) |
| Attachment ownership in brief validator | test FAILED when removed (caught) |
| Delete-submitted draft guard | test FAILED when removed (caught) |
| Unique draft-per-request index | NOT DONE (needs PostgreSQL) |
| Cancel vs designer concurrency token | NOT DONE (needs PostgreSQL) |
| Delete-vs-submit FK Restrict race | NOT DONE (needs PostgreSQL) |
| Rate-limit policy | NOT DONE (needs HTTP host) |

- **Real PostgreSQL concurrency tests: NOT VERIFIED.** No local PostgreSQL/Docker/psql on this machine; the only
  database is hosted Supabase, which must not be contacted. The 7 tests run only when `JOURNEY_TEST_PG` points to a
  disposable local PostgreSQL and return early otherwise.
- **Smoke run: NOT RUN.** Same reason. No request was sent to the hosted API or database.
- **Rate-limit tests: NOT VERIFIED** (no HTTP pipeline host was run).
- CI: not executed.

## 8. Constraints

- Never push, merge, rename the branch or rewrite history.
- Never touch frontend/mobile code. Never open/print/copy `.env`.
- Never connect to or migrate the hosted Supabase database. Migrations are generated and reviewed only.
- Measurements are sensitive: no handler logs them; logs only carry route-level errors.

## 9. Next step

1. Start a disposable local PostgreSQL (for example Docker `postgres:16` on 127.0.0.1), set
   `JOURNEY_TEST_PG="Host=127.0.0.1;Port=5432;Database=nasij_test;Username=postgres;Password=postgres"`, run
   `dotnet test tests/NasijGradProject.Tests/NasijGradProject.Tests.csproj`, then finish the 3 PostgreSQL mutations.
2. Run the smoke run from the spec against the same disposable database (`ATTACHMENTS_ROOT` set to a temp folder,
   `ASPNETCORE_ENVIRONMENT=Development`), then stop and delete everything.
3. Review migration SQL `20261215073513_CustomerDesignJourney` with the DBA before applying to a real database.

## 10. Do-not-redo list

- Do not add a second authentication scheme; JWT + policies already fit the spec.
- Do not reuse or rename the old `DesignRequest` table or the legacy `Measurements` table.
- Do not add write routes for designers/portfolio/reviews/catalog (out of scope).
- Do not add clarification messaging, AI matching, checkout or manufacturing.
- Do not create a PR/push; local commits only.
- Do not hardcode rate limits or upload limits; they live in configuration.
- Do not claim PostgreSQL tests or the smoke run passed until they actually run.

## Debt list

- Real PostgreSQL concurrency tests unrun; 3 protection mutations pending.
- Rate-limit tests through the real HTTP pipeline not written.
- Smoke script not written/run.
- `DesignerLookup.RequireAsync` returns a list for a single lookup (cosmetic).
- Response shapes marked PROPOSED must be confirmed with the Flutter team.
- Open decisions (retention, shirt rules, review authorship) still need product approval.
