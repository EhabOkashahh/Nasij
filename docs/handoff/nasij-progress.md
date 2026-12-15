# NASIJ customer design journey — progress handoff

Source of truth: `docs/specs/NASIJ-Endpoints.md` (25 operations, base path `/api/v1`).
Branch: `AI-Integration`. Never push, never merge, never rewrite history.

## Repo identification

- Repo: NASIJ .NET 10 API (`NasijGradProject.slnx`), Clean Architecture:
  `Domain` / `Application` (MediatR CQRS, FluentValidation) / `Infrastructure` (EF Core, Npgsql, Hangfire, Serilog) / `API` (controllers).
- Auth scheme: **Bearer JWT already in place** (`AddJwtBearer` in `Extensions.cs`, default scheme).
  Claims: `ClaimTypes.NameIdentifier` = user id, `ClaimTypes.Role` = role name.
  `Role` enum: `Admin = 0`, `Customer = 1`, `Designer = 2`, `Factory = 3`.
  Policies: `AdminOnly`, `CustomerOnly`, `DesignerOnly`, `FactoryOnly`.
  -> The spec's auth requirement (Bearer JWT, Customer 1, Designer 2, identity from token) is ALREADY met. No auth question.
- Error envelope: `ErrorResponse { statusCode, code, errorMessage, detail? }`, validation adds `errors[]` (field + messages).
  Localized via `x-locale` header (`en` / `ar`). Codes in `Domain/Localization/ErrorCodes.cs`, templates in `ErrorMessages.cs`.
- Routing: controllers under `api/v1/...` (`LowercaseRouteConvention`), `[ApiController]`.
  Existing prefixes: `api/v1/auth`, `api/v1/designs`, `api/v1/ai`.
- Migrations: 6 total (5 `write` + 1 `read`). Last write migration `20261206195403_DropLegacyCustomerMeasurements`.
  No row level security anywhere. Convention: schema `write`, snake-free PascalCase table/column names, `BaseEntity` (`Id`, `CreatedAtUtc`, `UpdatedAtUtc`).
- Storage abstraction: **none exists** (only the AI media read proxy). No rate limiting exists.
- Tests: xUnit + FluentAssertions + NSubstitute + EF InMemory (`TestDb`), 160 tests.
  No real PostgreSQL, no Docker, no `psql` on this machine (checked 2026-12-15).

## Baseline quality gate (before any change)

- `dotnet build NasijGradProject.slnx -v q`: 0 errors, 16 warnings (all pre-existing `NU1903` AutoMapper advisory).
- `dotnet test tests/NasijGradProject.Tests/NasijGradProject.Tests.csproj`: 160 passed, 0 failed.
- Migrations: 6.
- `dotnet ef migrations has-pending-model-changes --context WriteDbContext`: "No changes have been made to the model since the last migration."

## Inventory of the 25 operations

No route below exists today (no controller file). All 25 -> **CREATE**. No CONFLICT.

| # | Method | Route | Exists? | Matches spec? | Decision |
|---|--------|-------|---------|---------------|----------|
| 1 | GET | `/designers` | no | - | CREATE |
| 2 | GET | `/designers/{designerId}` | no | - | CREATE |
| 3 | GET | `/designers/{designerId}/portfolio` | no | - | CREATE |
| 4 | GET | `/designers/{designerId}/reviews` | no | - | CREATE |
| 5 | GET | `/designers/{designerId}/design-options` | no | - | CREATE |
| 6 | GET | `/me/measurements` | no | - | CREATE |
| 7 | PUT | `/me/measurements` | no | - | CREATE |
| 8 | DELETE | `/me/measurements` | no | - | CREATE |
| 9 | POST | `/attachments` | no | - | CREATE |
| 10 | GET | `/attachments/{attachmentId}` | no | - | CREATE |
| 11 | DELETE | `/attachments/{attachmentId}` | no | - | CREATE |
| 12 | GET | `/me/inspirations` | no | - | CREATE |
| 13 | POST | `/design-drafts` | no | - | CREATE |
| 14 | GET | `/design-drafts` | no | - | CREATE |
| 15 | GET | `/design-drafts/{draftId}` | no | - | CREATE |
| 16 | PUT | `/design-drafts/{draftId}` | no | - | CREATE |
| 17 | DELETE | `/design-drafts/{draftId}` | no | - | CREATE |
| 18 | POST | `/design-drafts/{draftId}/submit` | no | - | CREATE |
| 19 | GET | `/design-requests` | no | - | CREATE |
| 20 | GET | `/design-requests/{requestId}` | no | - | CREATE |
| 21 | GET | `/design-requests/{requestId}/events` | no | - | CREATE |
| 22 | POST | `/design-requests/{requestId}/cancel` | no | - | CREATE |
| 23 | GET | `/designer/design-requests` | no | - | CREATE |
| 24 | GET | `/designer/design-requests/{requestId}` | no | - | CREATE |
| 25 | POST | `/designer/design-requests/{requestId}/events` | no | - | CREATE |

Auth per group (from spec): discovery = any signed-in user; sizing/media/drafts/submission/tracking = `CustomerOnly`;
designer routes = `DesignerOnly`. Every route requires a token (401 when missing).

## Naming conflicts found (do not overwrite existing data)

- Existing entity `DesignRequest` + table `write."DesignRequests"` is an older customer-brief table linked to `Design.RequestId`.
  It is NOT the journey request. The journey uses new tables; the old entity stays untouched.
- Existing `Measurement` table holds legacy labelled rows per customer. The journey profile uses a new single-row table.

## Plan (commit by commit)

1. Contract doc (`docs/backend/nasij-api-contract.md`) + this inventory. No code.
2. One migration + domain/config: drafts, journey requests, request events, attachments + references, measurement profiles,
   design catalog options + designer availability.
3. Discovery routes (designers, profile, portfolio, reviews, design-options).
4. Sizing routes (measurements profile).
5. Media (storage abstraction, upload/read/delete, inspirations, short-lived signed URL).
6. Drafts (create/list/get/replace/delete, If-Match 412/428, Idempotency-Key, validation).
7. Submission (single transaction, snapshot, unique draft per request, first event, measurement snapshot).
8. Tracking + designer routes (status machine, events, cancel/transition race).
9. Tests (real PostgreSQL concurrency + protection-removal + ownership/role + validation + rate limits).
10. Docs: final handoff `docs/handoff/nasij-design-journey.md`.

## Blockers / questions asked

See the question block sent to the user before step 1:
- Local PostgreSQL availability for the mandatory real-DB tests and smoke run.
- Data source assumption for designer availability/catalog and reviews.

## Status

- [x] Step 0 inventory + baseline
- [x] Contract doc (`6739d8f`)
- [x] Migration + domain (`ad1e079`): 9 new tables, seeded catalog, designer availability for existing + new designers
- [x] Discovery + sizing + media (`94814c8`): routes, storage, signed URLs
- [x] Drafts + submission + tracking + designer (`3c5c17d`): idempotency, If-Match, status machine, rate limits
- [x] Tests (`0fa656b` + next fix commit): 219 pass (160 existing + 59 new)
- [x] Final handoff: `docs/handoff/nasij-design-journey.md`
- [ ] Real PostgreSQL concurrency tests + smoke run: NOT VERIFIED (no local PostgreSQL; Supabase is hosted and off limits)
- [ ] Rate-limit HTTP pipeline tests: NOT VERIFIED

## Verification summary

- Build: 0 errors, 0 compiler warnings, 40 NuGet advisory warnings (pre-existing package advisories).
- Tests: 219 passed, run twice.
- `has-pending-model-changes`: clean. Migrations: 7 (6 write + 1 read).
- Protection-removal: 7 mutations caught, 3 PostgreSQL-only ones + rate limit not done.
- Contract: 25 routes all CREATE; 1 added signed content route.

## Decisions from the question round

- Local PostgreSQL: none on this machine. The only database is hosted Supabase, which must not be contacted or
  migrated. DB tests and smoke run stay NOT VERIFIED unless a disposable local PostgreSQL becomes available.
- Designer availability: new seeded catalog + availability tables (implemented).
- Designer reviews: read existing `DesignReviews` via `Designs` (read-only).
- Measurements: new `MeasurementProfiles` table; legacy `Measurements` untouched.
- Attachment storage: new `IAttachmentStorage` with local disk root from configuration; 503 when unset.
