# NASIJ AI Integration — Phase 1 (Proxy)

Status: **implemented, builds, 125/125 tests pass, deployed to MonsterASP**.
The frontend never calls FastAPI directly; everything goes through the .NET API:

```
Frontend → .NET API (JWT + DesignerOnly) → NASIJ FastAPI → AI model
```

Phase 1 is proxy-only: no AI result is persisted here. Phase 2 persists designer
projects and is documented in `docs/ai-integration-phase2.md`.

## Contract rules

- All **tool** routes require `Authorization: Bearer <JWT>` for a user with the
  `Designer` role. The media proxy is the single public read route: generated photos and
  SVGs can be viewed inline by anyone, but the tools themselves cannot be used without a
  Designer token. The download route is **Designer-only** (same policy as the tools).
- The frontend contract is **camelCase**; FastAPI speaks **snake_case**. The client
  converts request fields outbound and recursively camelizes JSON responses inbound.
- Both camelCase and snake_case request aliases are accepted (see the matrix below),
  so the frontend can follow the upstream docs without an adapter layer.
- JSON responses are returned as pass-through `JsonObject`s (no typed DTOs yet) until
  the live response shapes are frozen.
- Responses are never cached by the API (`Cache-Control: no-store` on every AI route).

## Endpoint matrix (Designer role only)

| # | Method | .NET route | Request contract | Forwards to |
|---|---|---|---|---|
| 1 | POST | `/api/v1/ai/image-to-sketch` | multipart | `/api/tool1/image-to-sketch` |
| 2 | POST | `/api/v1/ai/sketch-to-sketch` | multipart **or** JSON | `/api/tool2/sketch-to-sketch` |
| 3 | POST | `/api/v1/ai/recalculate-size` | JSON | `/api/spec/recalculate-size` |
| 4 | POST | `/api/v1/ai/render` | JSON `GarmentSpec` | `/api/render` |
| 5 | POST | `/api/v1/ai/tech-pack` | JSON | `/api/tool2/tech-pack` |
| 6 | POST | `/api/v1/ai/fabric-estimate` | JSON `GarmentSpec` | `/api/fabric/estimate` |
| 7 | POST | `/api/v1/ai/render-bottom` | multipart | `/api/tool1/render-bottom` |
| 8 | POST | `/api/v1/ai/mashup-to-sketch` | multipart | `/api/tool1/mashup-to-sketch` |
| 9 | POST | `/api/v1/ai/export-cad-svg` | JSON | `/api/export-cad-svg` |
| 10 | POST | `/api/v1/ai/editorial-flat` | JSON | `/api/tool2/editorial-flat` |
| 11 | POST | `/api/v1/ai/upload-artwork` | multipart | `/api/tool2/upload-artwork` |
| 12 | POST | `/api/v1/ai/update-artwork-position` | JSON | `/api/tool2/update-artwork-position` |
| 13 | GET | `/api/v1/ai/size-chart` | — | `/api/size-chart` |
| 14 | GET | `/api/v1/ai/fabric-presets` | — | `/api/fabric-presets` |
| 17 | POST | `/api/v1/ai/generate-pattern` | JSON | `/api/tool3/generate-pattern` |
| 15 | GET | `/api/v1/ai/media/{path}` | — (public read, inline) | `/{path}` (only `outputs/…`) |
| 16 | GET | `/api/v1/ai/download/{path}` | — (Designer-only, attachment) | `/{path}` (only `outputs/…`) |

### 1. `image-to-sketch` (multipart)

| Purpose | Canonical fields | Accepted aliases |
|---|---|---|
| Front image (required) | `image` | — |
| Back image | `backImage` | `back_image` |
| Detail image | `detailImage` | `detail_image` |
| Notes | `notes` | — |
| Prompt | `prompt` | — |
| Output style | `outputStyle` | `output_style` (`colored` \| `line_art`, default `colored`) |
| Style | `style` | — |
| Mode | `mode` | — |
| Aspect ratio | `aspectRatio` | `aspect_ratio` (default `3:2`) |
| Remove background | `removeBackground` | `remove_background` (pinned to `false` in the handler) |

### 2. `sketch-to-sketch` (multipart or JSON)

Two modes, chosen automatically:

- **Spec edit mode** — send the garment spec plus an edit instruction.
- **Direct upload mode** — send a rough sketch file, a current PNG, or a source URL.
  No `spec`/`instruction` required.

Multipart aliases:

| Purpose | Canonical | Aliases |
|---|---|---|
| Spec (text, required in spec mode) | `spec` | `specJson`, `spec_json`, `garmentSpec`, `garment_spec` |
| Spec (file) | `spec` | `spec_file`, `spec_json`, `response` |
| Instruction | `instruction` | `editPrompt`, `edit_prompt`, `prompt` |
| Front file | `file` | `frontFile`, `front_file` |
| Back file | `backFile` | `back_file` |
| Current front PNG | `currentFrontPng` | `current_front_png` |
| Current back PNG | `currentBackPng` | `current_back_png` |
| Reference image | `refImage` | `ref_image` |
| Rough-sketch overlay (file) | `overlay` | — (multipart only) |
| Views to edit | `views` | `front_and_back` \| `front` \| `back` (default `front_and_back`) |
| Front source URL | `sourceFrontUrl` | `source_front_url`, `frontImageUrl`, `front_image_url`, `baseImageUrl`, `base_image_url` |
| Back source URL | `sourceBackUrl` | `source_back_url`, `backImageUrl`, `back_image_url`, `baseBackImageUrl`, `base_back_image_url` |
| Auto render | `autoRender` (default `true`) | `auto_render` |

The spec value may be a bare `GarmentSpec` **or** a whole `image-to-sketch` response.
In the latter case the nested `.spec` (falling back to `garmentSpec`/`primarySpec`) is
extracted automatically. Specs may be camelCase or snake_case.

JSON mode accepts the same `spec` / `instruction` / URL / `autoRender` fields (as
objects or JSON strings). File uploads require multipart.

### 3. `recalculate-size` (JSON)

```json
{ "spec": { }, "globalSize": "XL", "sizeSystem": "ALPHA" }
```

Sent upstream as `{ "spec": …, "global_size": …, "size_system": … }`. `globalSize` and
`sizeSystem` are trimmed and upper-cased.

### 4. `render` (JSON)

A bare `GarmentSpec` at the root (not wrapped). Serialized as snake_case.

### 5. `tech-pack` (JSON)

Accepts either a bare `GarmentSpec` or an envelope:

```json
{ "spec": { }, "editorialFlatUrl": "/api/v1/ai/media/outputs/flat.png" }
```

Both are forwarded as `{ "spec": …, "editorial_flat_url": … }` to the canonical
`/api/tool2/tech-pack`. Proxy media URLs are converted back to `/outputs/…`.

### 6. `fabric-estimate` (JSON)

A bare `GarmentSpec` at the root.

### 7. `render-bottom` (multipart)

| Purpose | Canonical | Aliases |
|---|---|---|
| Bottom spec (JSON text, required) | `bottomSpecJson` | `bottom_spec_json`, `bottomSpec` |
| Optional reference image | `image` | — |
| Notes | `notes` | — |

Sent upstream as `bottom_spec_json`.

### 8. `mashup-to-sketch` (multipart)

- `images`: 1–4 files, repeated under the same field name.
- `designBrief` | `design_brief`: optional text.

Request size limit is **48 MB** (per-file validation still applies), because four
uploads can legitimately exceed the single-image cap.

### 9. `export-cad-svg` (JSON)

```json
{
  "frontImageUrl": "…",
  "backImageUrl": "…",
  "imageUrl": "…",
  "combinedImageUrl": "…",
  "view": "front",
  "outputStyle": "auto",
  "jobId": "…"
}
```

- Aliases: `front_image_url`, `front_url`, `source_front_url`, `front`;
  `back_image_url`, `back_url`, `source_back_url`, `back`; `image_url`, `image`,
  `image_base64`; `combined_image_url`, `output_style`, `job_id`.
- `view` must be `front`, `back` or `combined` (defaults to `front`).
  `combined` needs `imageUrl`, or both `frontImageUrl` and `backImageUrl`.
- `outputStyle` is `auto`, `colored` or `line_art` (defaults to `auto`).
- Image values may be a proxy path, an upstream `/outputs/...` path, an absolute URL,
  a `data:image/...;base64,...` URI or raw base64. Values up to 8 MB are accepted.
- Returns the SVG as a file download (`image/svg+xml`) and mirrors the upstream
  `X-CAD-Cache` value (`hit`/`miss`) on the response.

### 10. `editorial-flat` (JSON)

Accepts either a bare `GarmentSpec` or:

```json
{ "spec": { }, "instruction": "…", "baseImageUrl": "…" }
```

Forwarded as `{ "spec": …, "instruction": …, "base_image_url": … }`.

### 11. `upload-artwork` (multipart)

| Field | Rule |
|---|---|
| `image` | required; png/jpg/jpeg/webp/**svg** |
| `name` | ≤ 200 chars |
| `zone` (alias `zone`) | one of `left_chest`, `right_chest`, `center_chest`, `full_back`, `nape_neck`, `left_sleeve`, `right_sleeve`, `hem_label` |
| `technique` | one of `screen_print`, `embroidery`, `dtg_digital`, `heat_transfer`, `woven_patch`, `puff_print` |
| `widthCm` / `width_cm` | 2–42 |
| `heightCm` / `height_cm` | 2–50 |
| `offsetFromNeckCm` / `offset_from_neck_cm` | 2–65 |
| `colorCount` / `color_count` | 1–12 |
| `removeBg` / `remove_bg` | forwarded as submitted |

Artwork is the only route that accepts SVG files.

### 12. `update-artwork-position` (JSON)

```json
{
  "spec": { },
  "artworkId": "ART-0001",
  "xPct": 50,
  "yPct": 30,
  "widthCm": 12,
  "heightCm": 14,
  "offsetFromNeckCm": 8
}
```

`xPct`/`yPct` are 0–100; optional dimensions use the same ranges as upload.

### 17. `generate-pattern` (JSON)

Tool 03: compiles a GarmentCode parametric sewing pattern, runs Seam-Walk QA and
exports AAMA-DXF, SVG and A0/A4 PDFs.

```json
{
  "spec": { },
  "frontImageUrl": "…",
  "backImageUrl": "…",
  "sizes": ["S", "M", "L"],
  "baseSize": "M",
  "seamAllowanceCm": 1,
  "hemAllowanceCm": 2.5,
  "fabricWidthCm": 150,
  "useAi": true,
  "styleName": "Oxford shirt"
}
```

- Aliases: `front_image_url`, `back_image_url`, `base_size`, `seam_allowance_cm`,
  `hem_allowance_cm`, `fabric_width_cm`, `use_ai`, `style_name`.
- `spec` is optional and may be a bare `GarmentSpec` or the whole `image-to-sketch`
  response (the nested `.spec` is extracted). It is forwarded as snake_case.
- `sizes` accepts a JSON array or a comma-separated string (`"S,M,L"`).
- Defaults: `baseSize` `M`, `seamAllowanceCm` `1`, `hemAllowanceCm` `2.5`,
  `fabricWidthCm` `150`, `useAi` `true`. Omitted `sizes`/`styleName` are not sent.
- Image URLs are proxy media URLs; they are converted back to `/outputs/…`.
- The response is returned as-is (camelized), with every `…Url` field rewritten
  to the media proxy.
- The body is a typed contract (`GeneratePatternRequest`), so the OpenAPI document
  lists every field and its alias. Numeric fields also accept a numeric string.

### 13–14. Catalog endpoints

`GET /api/v1/ai/size-chart` and `GET /api/v1/ai/fabric-presets` are cheap static
catalogs. Their **top-level keys are data** (size labels such as `XS`/`M`/`2XL` and
preset ids such as `linen_slub`) and are preserved verbatim; only nested fields are
camelized.

### 15. Media proxy

Upstream media URLs are relative to the FastAPI host and the container disk is
ephemeral, so the proxy rewrites every string field whose key ends in `url` to:

```
/api/v1/ai/media/outputs/<file>
```

Inbound values are normalized back to `/outputs/…` before forwarding, so the frontend
can pass either the proxy URL or the upstream URL. Absolute FastAPI URLs with
`/outputs/…` paths are handled too.

Proxy rules:

- **Public read.** No JWT is required, so a plain `<img src>` / `background-image`
  works exactly like it did against FastAPI. The generation tools and catalogs remain
  `DesignerOnly`.
- Path must be under `outputs/`; `..`, `//`, `:` and control characters are rejected
  (the proxy cannot be used to read anything else from the AI host).
- Content-type allowlist: `image/png`, `image/jpeg`, `image/webp`, `image/svg+xml`,
  `text/html`, `application/pdf`.
- Maximum proxied size: 32 MB.
- Responses set `X-Content-Type-Options: nosniff` and `no-store`.
- Output file names are unguessable and ephemeral, so read access matches the current
  upstream `/outputs/…` behaviour.

## Response conventions

- JSON responses are recursively camelized. Keys containing `_` are converted
  (`garment_category` → `garmentCategory`); keys without `_` are left untouched, which
  keeps size labels (`XS`, `M`, `2XL`) and map keys safe.
- Catalog endpoints use value-only camelization to keep their top-level map keys.
- Only string values under keys ending in `url` are media-rewritten. URLs embedded
  inside SVG/HTML payload strings are returned as-is.

### 16. `download` (Designer-only, attachment)

```
GET /api/v1/ai/download/outputs/editorial_front_a1b2.png  → attachment, image/png
GET /api/v1/ai/download/outputs/editorial_front_a1b2.svg  → attachment, image/svg+xml
```

- Same source as the media proxy: the `outputs/…` path the AI returned (swap
  `/api/v1/ai/media/` for `/api/v1/ai/download/` to download instead of preview).
- **Designer-only** (`DesignerOnly` policy, JWT required) — unlike the public inline
  media proxy, downloading is an authenticated action.
- The format is determined by the path (a `.png` URL downloads PNG, a `.svg` URL
  downloads SVG). One request returns one file.
- Enforces the same `outputs/` path allowlist, 32 MB size cap, and content-type
  allowlist (`image/png`, `image/jpeg`, `image/webp`, `image/svg+xml`, `text/html`,
  `application/pdf`) as the media proxy. Paths outside `outputs/` are rejected with
  400; oversize / unsupported content types return 502.
- Returns `Content-Disposition: attachment; filename="<name>.<ext>"`,
  `X-Content-Type-Options: nosniff`, and `Cache-Control: no-store`. The filename is
  derived from the path segment and its extension is forced to match the verified
  content type (falls back to `download.<ext>`).

## Error mapping

| Upstream result | .NET status | `code` |
|---|---|---|
| 2xx | passthrough | — |
| 422 `HTTPValidationError` | 400 | `ai_validation_failed` (+ `errors[]`) |
| 400 | 400 | `ai_bad_request` (+ `detail`) |
| 404 | 404 | `ai_not_found` (+ `detail`) |
| 429 | 429 | `too_many_requests` |
| 401/403/5xx/other | 502 | `ai_service_unavailable` |
| timeout | 504 | `ai_timeout` |
| connection failure | 502 | `ai_service_unavailable` |

`ErrorResponse` now carries an optional `detail` field with the upstream English
message. The localized `errorMessage` is still supplied for the frontend.

## Configuration (env vars)

| Variable | Default |
|---|---|
| `NASIJ_AI_BASE_URL` | `https://nasijmain.onrender.com` |
| `NASIJ_AI_API_KEY` | empty (sent as `X-API-Key` only when set) |
| `NASIJ_AI_TIMEOUT_SECONDS` | `300` |
| `NASIJ_AI_MAX_IMAGE_MB` | `10` |

Wired in `src/Infrastructure/NasijGradProject.Infrastructure/DependencyInjection.cs`
and listed in `.env.example`, `docker-compose.yml`, `scripts/deploy.ps1`.
`HttpClient.Timeout` is infinite; each call is bounded by a linked
`CancellationTokenSource` using the configured timeout.

## Files

Application (`src/Core/NasijGradProject.Application`):
- `Common/Interfaces/NasijAiOptions.cs`, `INasijAiClient.cs`
- `Common/Models/Ai/` — `GarmentSpec.cs`, `GarmentSpecNested.cs`, `AiFile.cs`,
  `AiInputs.cs`, `AiJson.cs`, `AiJsonCasing.cs`, `AiMediaUrls.cs`,
  `AiBinaryResponse.cs`
- `Features/Ai/Validators/AiFileValidator.cs`
- `Features/Ai/Commands/` — `ImageToSketch`, `SketchToSketch`, `RecalculateSize`,
  `RenderSpec`, `GenerateTechPack`, `EstimateFabric`, `RenderBottom`,
  `MashupToSketch`, `ExportCadSvg`, `EditorialFlat`, `UploadArtwork`,
  `UpdateArtworkPosition`, `GeneratePattern` (Command + Handler + Validator)
- `Features/Ai/Queries/` — `GetSizeChart`, `GetFabricPresets`, `GetMedia`

Infrastructure:
- `AI/NasijAiClient.cs` — unified pipeline: send → map errors → parse →
  camelize → rewrite media URLs (binary path for `export-cad-svg` and media).

API:
- `Controllers/AiController.cs` — 13 generation routes (`sketch-to-sketch` has a
  multipart and a JSON action).
- `Controllers/AiCatalogController.cs` — size chart + fabric presets.
- `Controllers/AiMediaController.cs` — public media read proxy (tools stay Designer-only).
- `Contracts/AiForms.cs` — form contracts with alias resolution.
- `Contracts/AiJsonBody.cs` — camel/snake JSON field resolver.

Domain:
- `Exceptions/AiExceptions.cs` (`AiBadRequest`, `AiNotFound`, `AiServiceUnavailable`,
  `AiTimeout`, `AiValidation`)
- `ErrorCodes` / `ErrorMessages` additions (English + Arabic)
- `ErrorResponse.Detail`

Tests:
- `tests/NasijGradProject.Tests/Ai/NasijAiTests.cs` — mocked HTTP handler, **zero
  live AI calls**.

## Verification

```powershell
dotnet build NasijGradProject.slnx
dotnet test tests/NasijGradProject.Tests/NasijGradProject.Tests.csproj
```

86 tests pass. The OpenAPI document exposes all 15 Phase 1 routes plus the 12 Phase 2
design routes. The 14 Phase 1 tool routes and the 12 design routes return `401`
without a Designer token, while the media route is public and serves generated assets
to plain `<img src>` requests.

## Phase 2

Phase 2 is implemented. See `docs/ai-integration-phase2.md` for the persisted
`Design` / `DesignRevision` / `TechPack` / `FabricEstimate` model, the design-scoped
routes, ownership rules, and the migration.

## Open items

- Repeated upstream calls are not cached; catalog endpoints are cheap, but cold starts
  on Render can still be slow (300 s timeout configured).
- Service-to-service auth is not confirmed; the optional `X-API-Key` header is sent
  only when `NASIJ_AI_API_KEY` is set.
- Exact response shapes for the pass-through endpoints still need confirmation against
  a stable live service.
- `removeBackground` is accepted but **pinned to `false`** in the handler until upstream
  background removal is verified. Change it in
  `ImageToSketchCommandHandler.Handle` when you want it on.
- URLs embedded inside SVG/HTML payload strings are not rewritten by the proxy.
