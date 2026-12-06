# NASIJ AI Integration — Phase 2 (Design Persistence)

Status: **implemented, builds, 86/86 tests pass, deployed to MonsterASP**.
Phase 1 remains the transport/proxy layer; Phase 2 adds designer-owned projects on
top of it:

```
Frontend → .NET API (JWT + DesignerOnly) → Postgres (Designs / DesignRevisions / TechPacks / FabricEstimates)
                                      └──→ NASIJ FastAPI (only when a tech pack or estimate is generated)
```

Every Phase 2 route is scoped to the authenticated designer. A design that belongs
to somebody else is reported as `404 design_not_found`, never `403`, so ids cannot
be enumerated.

## What was added

### Entities (`Domain/Entities`)

| Entity | Table | Purpose |
|---|---|---|
| `Design` | `write.Designs` | Owner, title, description, status, current revision |
| `DesignRevision` | `write.DesignRevisions` | Immutable snapshot: `GarmentSpec` as `jsonb`, asset URLs, instruction/engine |
| `TechPack` | `write.TechPacks` | Persisted upstream tech pack: style id, URLs, full response `jsonb` |
| `FabricEstimate` | `write.FabricEstimates` | Persisted deterministic consumption numbers + full response `jsonb` |

- `DesignStatus`: `Draft`, `Active`, `Archived` (serialized as strings).
- `DesignRevisions` has a unique index on `(DesignId, RevisionNumber)`.
- Deleting a design cascades revisions; revisions cascade their tech packs and
  estimates.
- `Design.CurrentRevisionId` is a pointer, not a database FK, so no circular
  constraint is needed.

### Migration

`src/Infrastructure/.../Persistence/Write/Migrations/20261206175439_Phase2Designs.cs`

Applied automatically by `DatabaseInitializer` on startup (`MigrateAsync`).

## Routes (all Designer role only)

| # | Method | Route | Purpose |
|---|---|---|---|
| 1 | POST | `/api/v1/designs` | Create a design, optionally with revision 1 |
| 2 | GET | `/api/v1/designs` | Paged list of the caller's designs |
| 3 | GET | `/api/v1/designs/{designId}` | Design detail with all revisions |
| 4 | PATCH | `/api/v1/designs/{designId}` | Rename / describe / change status |
| 5 | DELETE | `/api/v1/designs/{designId}` | Archive (soft delete) |
| 6 | POST | `/api/v1/designs/{designId}/revisions` | Add a revision and make it current |
| 7 | GET | `/api/v1/designs/{designId}/revisions` | List revisions in order |
| 8 | GET | `/api/v1/designs/{designId}/revisions/{revisionId}` | One revision |
| 9 | POST | `/api/v1/designs/{designId}/revisions/{revisionId}/tech-pack` | Generate + persist a tech pack |
| 10 | GET | `/api/v1/designs/{designId}/tech-packs` | List persisted tech packs |
| 11 | POST | `/api/v1/designs/{designId}/revisions/{revisionId}/fabric-estimate` | Generate + persist an estimate |
| 12 | GET | `/api/v1/designs/{designId}/fabric-estimates` | List persisted estimates |

### 1. Create design

```json
{
  "title": "Emerald evening gown",
  "description": "Silk mermaid with corset bodice",
  "spec": { "...GarmentSpec..." },
  "notes": "Initial concept",
  "frontPngUrl": "/api/v1/ai/media/outputs/front.png",
  "frontSvgUrl": "/api/v1/ai/media/outputs/front.svg",
  "backPngUrl": null,
  "backSvgUrl": null,
  "frontEditorialFlatUrl": "/api/v1/ai/media/outputs/flat.png",
  "backEditorialFlatUrl": null
}
```

- `title` is required (1–150 chars).
- `spec` is optional. Omit it to create an empty project; add revision 1 later.
- `spec` accepts camelCase or snake_case keys, or the whole `image-to-sketch`
  response (its nested `spec` object is extracted), matching the Phase 1 proxy.
- When `spec` is present, revision 1 is created and selected.
- Asset URLs are optional strings (≤ 2048 chars). They are normally copied from an
  `image-to-sketch` / `editorial-flat` response. The API stores them as given.

Response `201`:

```json
{
  "id": "…",
  "title": "Emerald evening gown",
  "description": "Silk mermaid with corset bodice",
  "status": "Active",
  "currentRevisionId": "…",
  "revisionCount": 1,
  "createdAtUtc": "2026-12-06T17:54:39Z",
  "updatedAtUtc": null,
  "currentRevision": { "...DesignRevision..." }
}
```

### 2. List designs

```
GET /api/v1/designs?search=gown&status=Active&pageIndex=1&pageSize=20
```

- `search` matches title or description (contains, case-sensitive per database).
- `status` is optional; string enum values are accepted.
- `pageIndex` ≥ 1, `pageSize` 1–100 (defaults 1 / 20).
- Only the caller's designs are returned.

Response: the standard `PaginatedResponse<DesignResponse>` envelope
(`pageIndex`, `pageSize`, `totalCount`, `totalPages`, `data`).

### 3. Design detail

```json
{
  "id": "…",
  "title": "…",
  "status": "Active",
  "currentRevisionId": "…",
  "revisionCount": 2,
  "revisions": [
    { "id": "…", "revisionNumber": 1, "spec": { "...GarmentSpec..." }, "...": "..." },
    { "id": "…", "revisionNumber": 2, "spec": { "...GarmentSpec..." }, "...": "..." }
  ]
}
```

### 4. Update design

`PATCH` with any subset:

```json
{ "title": "Emerald gown v2", "description": "Updated notes", "status": "Draft" }
```

- Omitted fields are unchanged.
- `description: ""` clears the description.
- `status` accepts `Draft`, `Active`, `Archived`.

### 5. Archive design

`DELETE /api/v1/designs/{designId}` sets `status = Archived` and returns the design.
Archived designs cannot receive new revisions or generate AI documents until they are
restored with `PATCH { "status": "Active" }`.

### 6. Add revision

```json
{
  "spec": { "...GarmentSpec..." },
  "notes": "Slimmer lapel",
  "instruction": "make the lapel narrower",
  "engineUsed": "cad-delta",
  "frontPngUrl": "/api/v1/ai/media/outputs/front_2.png",
  "frontEditorialFlatUrl": "/api/v1/ai/media/outputs/flat_2.png"
}
```

- `spec` is required. It accepts camelCase or snake_case keys, or the whole
  `image-to-sketch` response (its nested `spec` object is extracted).
- The revision number is assigned by the server (max + 1).
- The new revision becomes `currentRevisionId`; an archived design is reactivated.
- Revision `spec` is stored as canonical snake_case JSON in a `jsonb` column and
  parsed back to `GarmentSpec` for responses.

### 9. Generate tech pack

```
POST /api/v1/designs/{designId}/revisions/{revisionId}/tech-pack
```

Optional body:

```json
{ "editorialFlatUrl": "/api/v1/ai/media/outputs/flat.png" }
```

- If `editorialFlatUrl` is omitted, the revision's `frontEditorialFlatUrl` is used.
- Calls Phase 1 `POST /api/v1/ai/tech-pack` (`GenerateTechPackAsync`).
- Persists the full camelized/rewritten response in `ResponseJson` and extracts
  `styleId`, `status`, `htmlUrl`, `pdfUrl`, `svgUrl`, `imageUrl`.
- Response `201 TechPackResponse`:

```json
{
  "id": "…",
  "designId": "…",
  "designRevisionId": "…",
  "styleId": "NSJ-BLA-L-4F9A",
  "status": "ok",
  "htmlUrl": "/api/v1/ai/media/outputs/tech_pack_latest.html",
  "pdfUrl": "/api/v1/ai/media/outputs/tech_pack_latest.pdf",
  "svgUrl": "/api/v1/ai/media/outputs/sketch_latest.svg",
  "imageUrl": "/api/v1/ai/media/outputs/sketch_latest.png",
  "response": { "...full upstream payload..." },
  "createdAtUtc": "…"
}
```

### 11. Generate fabric estimate

```
POST /api/v1/designs/{designId}/revisions/{revisionId}/fabric-estimate
```

Calls Phase 1 `fabric-estimate` with the stored spec and persists both the metrics
and the full response:

```json
{
  "id": "…",
  "designId": "…",
  "designRevisionId": "…",
  "netMeters": 2.04,
  "wastagePercent": 12,
  "totalMeters": 2.28,
  "estimatedWeightG": 449,
  "fabricWidthCm": 150,
  "fabricGsm": 220,
  "response": { "...upstream payload..." },
  "createdAtUtc": "…"
}
```

## Errors

Phase 2 errors reuse the existing envelope plus new codes:

| Situation | Status | `code` |
|---|---|---|
| Design not found / not owned | 404 | `design_not_found` |
| Revision not found / not owned | 404 | `design_revision_not_found` |
| Write to an archived design | 409 | `design_archived` |
| Validation failure | 400 | `validation_error` |
| Upstream AI failure | 502/504 | `ai_service_unavailable` / `ai_timeout` |
| Upstream AI rejection | 400/404 | `ai_bad_request` / `ai_not_found` |

## What Phase 2 deliberately does not do

- No media download/copy. Asset URLs stay in the revision as references to the
  Phase 1 media proxy. Persisting bytes to Supabase Storage remains a later concern.
- No typed `TechPack` / `Bom` / `Pom` DTOs. The raw response is kept in `jsonb` and
  the handful of fields the UI needs are extracted; typed DTOs can be added once the
  live shape is frozen.
- No read-model projection. Design queries use the write context because revisions
  are read immediately after writes; the read database still only owns
  `UserSummaries`.
- No change to the Phase 1 AI proxy routes. They remain stateless and persist nothing.

## Verification

```powershell
dotnet build NasijGradProject.slnx
dotnet test tests/NasijGradProject.Tests/NasijGradProject.Tests.csproj
```

86 tests pass, all HTTP/AI calls are mocked, and the OpenAPI document now exposes 12
additional designer-only routes.
