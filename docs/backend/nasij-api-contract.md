# NASIJ customer design journey — API contract

Base path: `/api/v1`. Source of truth: `docs/specs/NASIJ-Endpoints.md`.
Status: proposed backend contract for the 25 operations. Fields marked **PROPOSED** are not stated in the spec.

## Conventions

- Auth: Bearer JWT (existing scheme). Identity comes only from the token (`ClaimTypes.NameIdentifier`).
  `customerId` is never read from the body or query. Role: `Customer = 1`, `Designer = 2`.
- Roles: discovery routes = any signed-in user; sizing, media, drafts, submission, tracking = `CustomerOnly`;
  designer routes = `DesignerOnly`.
- Missing vs forbidden: another owner's row answers exactly like a missing row (`404`). The wrong role answers `403`
  (existing `forbidden` code from the policy).
- Error envelope (existing): `{ "statusCode", "code", "errorMessage", "detail" }`.
  Validation errors: `{ "statusCode": 400, "code": "validation_error", "errorMessage", "errors": [{ "field", "errors": [] }] }`.
  Locale: `x-locale: en|ar` (default `en`).
- Pagination: `pageIndex` (default 1, >= 1), `pageSize` (default 20, 1..100). Response `PaginatedResponse<T>`:
  `{ "pageIndex", "pageSize", "totalCount", "totalPages", "data": [] }`.
- Draft concurrency: every draft has an integer `version`. `PUT /design-drafts/{draftId}` requires `If-Match: "<version>"`.
  Missing header -> `428`; stale version -> `412`. Responses carry `ETag: "<version>"`.
- Idempotency: `Idempotency-Key` header. The stored result is checked BEFORE version validation.
  Same key + same input -> replay stored status and body. Same key + different input -> `409 idempotency_key_reused`.
  Scope: per customer and per operation.
- Money: integer EGP piasters (150000 = EGP 1500). Budget is design only.
- Dates: date-only `yyyy-MM-dd`, calendar day in Africa/Cairo.
- Measurements are sensitive: never logged.
- Attachments: short-lived signed URLs (`exp` + `sig` query). The signed route is
  `GET /api/v1/attachments/{attachmentId}/content?exp=<unix>&sig=<hmac>` (added route, **PROPOSED**; it is the target
  of the returned `url`).

## New error codes

| Code | HTTP | Meaning |
|---|---|---|
| `designer_not_found` | 404 | Designer profile missing |
| `measurement_profile_not_found` | 404 | No saved measurement profile |
| `attachment_not_found` | 404 | Attachment missing or not owned |
| `attachment_in_use` | 409 | Attachment is referenced by a draft or request |
| `attachment_too_large` | 413 | Upload exceeds configured size |
| `attachment_type_not_allowed` | 400 | Actual file content is not an allowed type for the purpose |
| `storage_not_configured` | 503 | No storage backend configured |
| `draft_not_found` | 404 | Draft missing or not owned |
| `draft_submitted` | 409 | Draft is already submitted and cannot change or be deleted |
| `draft_already_submitted` | 409 | Submit with a new key after the draft was already submitted |
| `precondition_required` | 428 | `If-Match` missing on PUT |
| `precondition_failed` | 412 | `If-Match` does not match the current version |
| `idempotency_key_reused` | 409 | Same key with a different input |
| `idempotency_key_required` | 400 | `Idempotency-Key` missing on submit |
| `request_not_found` | 404 | Request missing or not owned/assigned |
| `invalid_status_transition` | 409 | Transition not allowed from the current status |
| `shirt_sizing_requires_approval` | 400 | Shirt guided sizing rules are not approved yet (OPEN decision) |
| `design_option_unavailable` | 400 | Catalog key is not available for the selected designer |

## Entities touched

New tables (one migration, 0 seeded rows): `DesignDrafts`, `IdempotencyRecords`, `Attachments`, `AttachmentReferences`,
`MeasurementProfiles`, `JourneyRequests`, `JourneyRequestEvents`, `DesignCatalogOptions`, `DesignerAvailabilities`.
Unchanged tables read: `UserAccounts`, `Designers`, `PortfolioItems`, `Designs`, `DesignReviews`.

## Catalog and availability data (PROPOSED)

The design catalog is **not** seeded by a migration. `DesignCatalogOptions` and `DesignerAvailabilities` are empty after
migrating. For local/development runs, `tools/Nasij.DevSeeder` seeds them (it refuses any host that is not
`127.0.0.1`/`localhost`/`::1` and is excluded from API publish output).

PROPOSED catalog rows (22) used by the example JSON and the option lists:
- garments: `blazer`, `dress`, `shirt`
- styles per garment: `classic`, `modern`
- colors: `olive`, `black`, `white`, `navy`
- fits: `regular`, `slim`, `relaxed`
- materials: `linen`, `cotton`, `wool`
- details: group `pocket` with `flap`, `patch`
- extras: `initials`

Keys `classic`, `olive`, `regular`, `linen`, `flap`, `initials` appear in the spec example JSON; the remaining keys and
all Arabic/English display names are invented and must be approved (or replaced by an admin data path) before
production. Garments, sizes `xs..xxl`, units `cm|in` and guided measurement rules come from the spec.

## Status transition table

| From | To | Actor |
|---|---|---|
| submitted | inReview | designer |
| inReview | needsClarification | designer |
| inReview | accepted | designer |
| inReview | declined | designer |
| needsClarification | inReview | designer |
| submitted | cancelled | customer |
| inReview | cancelled | customer |
| needsClarification | cancelled | customer |

Terminal: accepted, declined, cancelled. Every other transition -> `409 invalid_status_transition`.
One transition function, conditional on the current status (concurrency token). Events are append-only and written in
the same transaction as the status change. Designer events record actor id and timestamp.

---

## Discovery (any signed-in user)

### 1. GET `/designers`
- **Kept from `main`** (existing `DesignersController`, `GetPublicDesignersQuery`). Not changed by this feature.
- Access: `CustomerOnly` (stricter than the spec's "signed-in user" — kept and reported).
- Query: `cursor` (opaque), `limit`, `categoryId` (optional). Response 200: `CursorPageResponse<DesignerCardDto>`.
- Errors: 400 validation, 401, 403.
- The journey sub-routes (`/designers/{designerId}`, `/portfolio`, `/reviews`, `/design-options`) live in
  `DesignerJourneyController` and need any signed-in user.

### 2. GET `/designers/{designerId}`
- Response 200: `DesignerProfileResponse` = same shape as summary.
- Errors: 404 `designer_not_found`, 401.
- Entities: `UserAccounts`, `Designers`, `DesignerAvailabilities`.

### 3. GET `/designers/{designerId}/portfolio`
- Query: `pageIndex`, `pageSize`.
- Response 200: `PaginatedResponse<PortfolioItemResponse>`:
  `{ id, itemNumber, title, description, filePath, createdAtUtc }` (PROPOSED; `filePath` is the stored value).
- Errors: 404 `designer_not_found`, 400, 401.
- Entities: `Designers`, `PortfolioItems`.

### 4. GET `/designers/{designerId}/reviews`
- Query: `pageIndex`, `pageSize`.
- Response 200: `PaginatedResponse<DesignerReviewResponse>`:
  `{ id, designId, reviewType, decision, comments, requestedChanges, createdAtUtc }` (PROPOSED).
- Data source assumption: existing `DesignReviews` joined to `Designs` where `DesignerId = designerId`. No rating,
  no author (review authorship is OPEN). Read-only; no write route.
- Errors: 404 `designer_not_found`, 400, 401.
- Entities: `Designers`, `Designs`, `DesignReviews`.

### 5. GET `/designers/{designerId}/design-options`
- Response 200: `DesignOptionsResponse` (PROPOSED):
  ```json
  {
    "designerId": "guid",
    "locale": "en",
    "garments": [{ "key": "blazer", "name": "Blazer" }],
    "styles": { "blazer": [{ "key": "classic", "name": "Classic" }] },
    "colors": [{ "key": "olive", "name": "Olive" }],
    "fits": [{ "key": "regular", "name": "Regular" }],
    "materials": [{ "key": "linen", "name": "Linen" }],
    "details": { "pocket": [{ "key": "flap", "name": "Flap" }] },
    "extras": [{ "key": "initials", "name": "Initials" }],
    "sizes": ["xs", "s", "m", "l", "xl", "xxl"],
    "measurementRules": {
      "units": ["cm", "in"],
      "garments": {
        "blazer": { "required": ["chest", "waist", "shoulder", "arm"], "approvalRequired": false },
        "dress": { "required": ["chest", "waist", "shoulder", "arm", "hips", "height"], "approvalRequired": false },
        "shirt": { "required": [], "approvalRequired": true }
      }
    }
  }
  ```
  Only options the designer is currently available for are returned. Arabic names come from `NameAr` when `x-locale: ar`.
- Errors: 404 `designer_not_found`, 401.
- Entities: `Designers`, `DesignCatalogOptions`, `DesignerAvailabilities`.

## Sizing (CustomerOnly)

### 6. GET `/me/measurements`
- Response 200: `MeasurementProfileResponse`:
  `{ method, unit, garment, chest, waist, shoulder, arm, hips, height, updatedAtUtc }`.
  For `deferred`, values are returned to the owner only (never to a designer).
- Errors: 404 `measurement_profile_not_found`, 401, 403.
- Entities: `MeasurementProfiles`.

### 7. PUT `/me/measurements`
- Request body `MeasurementProfileRequest` (PROPOSED):
  `{ "method": "guided|deferred", "unit": "cm|in", "garment": "blazer|dress", "chest": 98, "waist": 82, "shoulder": 46, "arm": 62, "hips": 100, "height": 175 }`.
- Rules: `guided` needs `unit`, `garment`, and every required catalog field for that garment; `shirt` ->
  `400 shirt_sizing_requires_approval`; `deferred` may keep partial values. Values must be positive and plausible
  (cm: 20..250 for body, 5..150 for arm; in: 8..100 / 2..60). Unit only `cm` or `in`.
- Response 200: `MeasurementProfileResponse`. Replaces the whole profile.
- Errors: 400 validation, 401, 403.
- Entities: `MeasurementProfiles` (insert or replace one row per customer).

### 8. DELETE `/me/measurements`
- Response 204 (also 204 when nothing was saved; idempotent).
- Submitted snapshots are separate rows and never change.
- Errors: 401, 403.
- Entities: `MeasurementProfiles`.

## Media (CustomerOnly, except the signed content route)

### 9. POST `/attachments`
- Request: `multipart/form-data`: `file` (required), `purpose` (required: `inspiration|photoReference|designReference|logo|voiceNote`).
- Rules: actual content type detected from bytes (not extension or declared type); purpose must accept that type family
  (image purposes -> png/jpeg/webp/gif; `voiceNote` -> webm/ogg/wav/mpeg/mp4); size <= configured limit; purpose
  `voiceNote` requires `audioConsent: true` in the form (OPEN, consent text stays configurable).
- Response 201: `AttachmentResponse`:
  `{ id, purpose, status: "ready", contentType, sizeBytes, originalFileName, url, urlExpiresAtUtc }`.
- Errors: 400 validation / `attachment_type_not_allowed`, 413 `attachment_too_large`, 503 `storage_not_configured`,
  429 rate limit, 401, 403.
- Entities: `Attachments`.
- `url` is short-lived (configured TTL) and targets `/attachments/{id}/content?exp=&sig=`.

### 10. GET `/attachments/{attachmentId}`
- Response 200: `AttachmentResponse` with a fresh signed URL.
- Errors: 404 `attachment_not_found` (also for another customer's attachment), 401, 403.
- Entities: `Attachments`.

### 11. DELETE `/attachments/{attachmentId}`
- Response 204. Only unused attachments. A reference row (draft or request) gives `409 attachment_in_use`.
  The database FK (Restrict) is the final guard against a concurrent submit.
- Errors: 404, 409, 401, 403.
- Entities: `Attachments`, `AttachmentReferences`.

### 12. GET `/me/inspirations`
- Query: `pageIndex`, `pageSize`.
- Response 200: `PaginatedResponse<AttachmentResponse>` of this customer's `ready` attachments with purpose `inspiration`.
- OPEN decision: the spec has no create-inspirations route; the recommended default is a ready image attachment with
  purpose `inspiration` owned by the customer (route 9). Implemented as this default.
- Errors: 400, 401, 403.

### Signed content route (added, PROPOSED)
- GET `/api/v1/attachments/{attachmentId}/content?exp=<unix seconds>&sig=<hex hmac>` `[AllowAnonymous]`.
- Response 200 binary with `X-Content-Type-Options: nosniff`, `Cache-Control: private, max-age=<ttl>`.
- Errors: 403 `forbidden` (bad/expired signature), 404 `attachment_not_found`.

## Drafts (CustomerOnly)

Brief JSON is validated strictly (unknown fields rejected). Only stable names are stored:
`currentStep` in `designer, startingMethod, garment, style, color, fit, material, details, extras, sizing, deadline, budget, confirm`;
`startingMethod` in `directPiece, photoReference, occasionDiscovery, writtenIdea, voiceIdea`;
garment/style/color/fit/material/detail/extra keys must exist in the catalog and be available for the chosen designer;
attachments must be owned, ready and of the right purpose; asset paths and demo IDs are rejected.

### 13. POST `/design-drafts`
- Request (optional): `{ "currentStep": "designer" }` (PROPOSED).
- Response 201: `DraftResponse` with `ETag: "1"`.
- Errors: 400 validation, 401, 403, 429.
- Entities: `DesignDrafts`.

### 14. GET `/design-drafts`
- Query: `pageIndex`, `pageSize`. Returns resumable drafts (`status = draft`) of this customer.
- Response 200: `PaginatedResponse<DraftSummaryResponse>`: `{ draftId, currentStep, status, version, updatedAtUtc }`.
- Errors: 400, 401, 403.

### 15. GET `/design-drafts/{draftId}`
- Response 200: `DraftResponse`:
  `{ draftId, currentStep, status, version, brief, submittedAtUtc, requestId, createdAtUtc, updatedAtUtc }`.
  `requestId` is null until submitted; it is the recovery path after a submit timeout.
- Errors: 404 `draft_not_found`, 401, 403.
- Entities: `DesignDrafts`, `JourneyRequests`.

### 16. PUT `/design-drafts/{draftId}`
- Headers: `If-Match: "<version>"` (required -> 428), optional `Idempotency-Key`.
- Request body: the spec example JSON, unchanged:
  ```json
  {
    "currentStep": "confirm",
    "brief": {
      "designerId": "58b5f811-b42e-4f87-81cb-154f52ba864a",
      "startingMethod": "directPiece",
      "garment": "blazer",
      "style": "classic",
      "color": {
        "state": "selected",
        "key": "olive"
      },
      "fit": {
        "state": "selected",
        "key": "regular"
      },
      "specificMaterial": {
        "state": "selected",
        "key": "linen"
      },
      "details": {
        "pocket": {
          "state": "selected",
          "key": "flap"
        }
      },
      "extras": {
        "initials": {
          "state": "selected",
          "text": "MH",
          "placement": "left"
        }
      },
      "sizing": {
        "method": "globalSize",
        "globalSize": "m"
      },
      "deadlinePreference": "flexible",
      "budget": {
        "state": "amount",
        "piasters": 150000
      },
      "notes": "Room for layering"
    }
  }
  ```
- Choice object (PROPOSED): `{ "state": "selected|delegated", "key"?, "customColor"?, "text"?, "placement"?, "attachmentId"? }`.
  Omitted = unset. `selected` needs at least one of key / customColor (hex `#rrggbb`) / text / attachmentId.
  `delegated` = designer decides (no other field allowed).
- Brief fields: `designerId`, `startingMethod`, `garment`, `style`, `color`, `fit`, `specificMaterial`, `details`, `extras`,
  `sizing`, `deadlinePreference`, `deadlineDate`, `budget`, `notes` (PROPOSED otherwise), plus PROPOSED method fields
  `photoReferenceImageId`, `occasion`, `writtenIdea`, `voiceRecordingId`.
- `sizing`: `{ "method": "globalSize|guided|deferred", "globalSize"?: "xs..xxl", "unit"?, "chest"?, "waist"?, "shoulder"?, "arm"?, "hips"?, "height"? }`.
  `guided` requires `unit` and all catalog fields for the brief garment (shirt -> 400 OPEN); `deferred` allows partial values.
- `deadlinePreference`: `flexible|specificDate`; `deadlineDate` required only for `specificDate`, rejected otherwise.
- `budget`: `{ "state": "amount", "piasters": <int >= 0> }` or `{ "state": "open" }` (piasters omitted; rejected when present).
- Response 200: `DraftResponse`, `ETag: "<new version>"`. Replaces the whole draft (omitted choices become unset).
- Idempotency order: stored key checked first (replay 200 / mismatch 409) -> `If-Match` check -> validation -> update.
- Errors: 428 `precondition_required`, 412 `precondition_failed`, 409 `idempotency_key_reused`, 409 `draft_submitted`,
  404, 400, 401, 403, 429.
- Entities: `DesignDrafts`, `AttachmentReferences`, `IdempotencyRecords`.

### 17. DELETE `/design-drafts/{draftId}`
- Response 204 for an unsubmitted draft. Submitted draft -> `409 draft_submitted`.
- Errors: 404, 409, 401, 403.
- Entities: `DesignDrafts`, `AttachmentReferences`.

### 18. POST `/design-drafts/{draftId}/submit`
- Header: `Idempotency-Key` required (`400 idempotency_key_required` when missing).
- Validation: one available designer (active Designer, garment available), starting method, garment, size method;
  `photoReference` -> ready image (purpose `photoReference`); `occasionDiscovery` -> nonblank `occasion`;
  `writtenIdea` -> nonblank `writtenIdea`; `voiceIdea` -> ready audio (purpose `voiceNote`);
  catalog keys against current availability; `guided` brief sizing needs a saved `guided` measurement profile.
- One transaction: freeze the brief snapshot, create exactly one request per draft (unique index on `DraftId`),
  record the first event (`submitted -> submitted`, actor `customer`), snapshot the saved measurement profile
  (`guided` -> values; `deferred` -> `{ "method": "deferred" }` only), mark the draft submitted.
- A second submit with the same key replays the stored 201. A second submit with a different key ->
  `409 draft_already_submitted`.
- Response 201: `SubmitResponse`: `{ requestId, status: "submitted", submittedAtUtc, draftId }`.
- Errors: 404, 409 `draft_already_submitted`, 409 `idempotency_key_reused`, 400 validation, 401, 403, 429.
- Entities: `DesignDrafts`, `JourneyRequests`, `JourneyRequestEvents`, `MeasurementProfiles`, `AttachmentReferences`,
  `IdempotencyRecords`.

## Tracking (CustomerOnly)

### 19. GET `/design-requests`
- Query: `pageIndex`, `pageSize`.
- Response 200: `PaginatedResponse<DesignRequestSummaryResponse>`:
  `{ requestId, designerId, garment, status, deadlineDate, budgetPiasters, createdAtUtc }`.
- Errors: 400, 401, 403.
- Entities: `JourneyRequests`.

### 20. GET `/design-requests/{requestId}`
- Response 200: `DesignRequestDetailResponse`:
  `{ requestId, draftId, designerId, status, brief, measurementSnapshot, deadlineDate, budgetPiasters, createdAtUtc, updatedAtUtc }`.
  `brief` is the frozen snapshot; `measurementSnapshot` is null for `globalSize`.
- Errors: 404 `request_not_found` (also another customer's request), 401, 403.
- Entities: `JourneyRequests`.

### 21. GET `/design-requests/{requestId}/events`
- Response 200: `IReadOnlyList<RequestEventResponse>` in chronological order (createdAtUtc, id):
  `{ id, actorRole, actorId, fromStatus, toStatus, createdAtUtc }`.
- Errors: 404, 401, 403.
- Entities: `JourneyRequests`, `JourneyRequestEvents`.

### 22. POST `/design-requests/{requestId}/cancel`
- Allowed from `submitted`, `inReview`, `needsClarification`. Else `409 invalid_status_transition`.
- Response 200: `DesignRequestDetailResponse` with `status: "cancelled"`.
- Errors: 404, 409, 401, 403.
- Entities: `JourneyRequests`, `JourneyRequestEvents` (actor `customer`).

## Designer (DesignerOnly)

Designer identity = the token's user id. A designer reads only requests assigned to their own profile (`DesignerId`).
Another request -> `404 request_not_found`. A `deferred` measurement snapshot is never disclosed (it contains only
`{ "method": "deferred" }`).

### 23. GET `/designer/design-requests`
- Query: `status` (optional), `pageIndex`, `pageSize`.
- Response 200: `PaginatedResponse<DesignerRequestSummaryResponse>`:
  `{ requestId, status, garment, deadlineDate, budgetPiasters, createdAtUtc }`.
- Errors: 400, 401, 403.
- Entities: `JourneyRequests`.

### 24. GET `/designer/design-requests/{requestId}`
- Response 200: `DesignerRequestDetailResponse`:
  `{ requestId, status, brief, measurementSnapshot, deadlineDate, budgetPiasters, createdAtUtc, updatedAtUtc }`.
- Errors: 404, 401, 403.
- Entities: `JourneyRequests`.

### 25. POST `/designer/design-requests/{requestId}/events`
- Request body (PROPOSED): `{ "transition": "inReview|needsClarification|accepted|declined", "note": "optional <= 1000" }`.
- One transition function: conditional on current status (concurrency token); race against customer cancel has exactly
  one winner, the loser gets `409 invalid_status_transition`; event written in the same transaction.
- Response 201: `RequestEventResponse` with `actorRole: "designer"`, `actorId`, `createdAtUtc`.
- Errors: 404, 409 `invalid_status_transition`, 400 validation, 401, 403.
- Entities: `JourneyRequests`, `JourneyRequestEvents`. (Clarification messaging is OUT OF SCOPE: `note` is only a
  recorded event note, no messages table.)

## Rate limits (configuration, per user)

Section `RateLimits` in configuration (`appsettings.json`, overridable by env `RateLimits__...`):
`Attachments`, `DraftWrites`, `DraftSubmit`: `{ PermitLimit, WindowSeconds }`. 429 envelope code `too_many_requests`.

## Attachment storage (configuration)

Section `Attachments`: `Root` (empty -> 503 `storage_not_configured`), `UrlSigningKey` (fallback `JWT_SECRET_KEY`),
`UrlTtlSeconds`, `MaxImageBytes`, `MaxAudioBytes`, `AudioConsentText`. Limits and types come from configuration.

## Open decisions (recorded, not decided commercially or legally)

| Decision | Options | Recommended default | Impact |
|---|---|---|---|
| Upload limits | small/medium/large | config only: image 5 MB, audio 10 MB | config change, no code |
| Audio consent | checkbox / recorded consent | `audioConsent: true` required on voice upload + configurable text | UI needs the checkbox text |
| Retention of voice and measurements | keep / timed purge | keep until customer deletes; purge out of scope | housekeeping job later |
| Shirt measurement rules | which fields | reject guided shirt sizing (`shirt_sizing_requires_approval`) | needs product approval |
| Inspiration source | attachments purpose vs new route | ready image attachment with purpose `inspiration` | client uses POST /attachments |
| Designer onboarding and data source | admin tool vs seed | no rows in migrations; dev-only seeder for local use; new designers get availability rows at registration | production data path OPEN |
| Catalog option list approval | approve 22 PROPOSED rows vs admin-managed | approve the lists above | OPEN, blocks production data |
| Review authorship | named vs anonymous | read existing DesignReviews, no author exposed | needs product approval |
| Orphan attachment cleanup job | scheduled cleanup vs none | scheduled job that removes files with no row and rows with no file | OPEN, not implemented |
| Designer download of customer attachments | signed URL vs authenticated route | issue short-lived signed URLs to the assigned designer in request detail | OPEN, not implemented |
