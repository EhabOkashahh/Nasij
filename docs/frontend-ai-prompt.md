# Frontend migration prompt (copy into your frontend AI agent)

You are working on the existing NASIJ frontend. It currently calls the FastAPI AI
service directly. A .NET proxy is now live, and **all AI traffic must go through the
.NET API**. This is a transport-only refactor: keep the UI, components, and state
management working exactly as they do now.

## Hard rules

- Remove every direct call to the FastAPI host from the frontend. Search for
  `onrender.com`, `/api/tool1/`, `/api/tool2/`, `/api/tool3/`, `/api/spec/`, `/api/render`,
  `/api/fabric/`, `/api/export-cad-svg`, `/api/size-chart`, `/api/fabric-presets`,
  and `/outputs/` and migrate each one.
- Keep the existing login/auth flow. Send `Authorization: Bearer <token>` on every
  AI tool request. The tools require the **Designer** role.
- **Generated photos/SVGs are public.** Keep using plain `<img src="...">`; do not add
  blob fetching or tokens to media URLs.
- Requests and responses are **camelCase**. If a component currently reads snake_case
  keys from FastAPI responses, update it to the camelCase names.
- Automated tests must mock HTTP. Never call the live AI service from tests.

## Environment

- Production API base: `https://nasij.runasp.net`
- Local API base: `http://localhost:5086`
- Store the base in one config/env value (for example `API_BASE_URL`). No endpoint
  hardcoded per component.

## Endpoint migration map

| Old (FastAPI, direct) | New (.NET) | Auth |
|---|---|---|
| `POST /api/tool1/image-to-sketch` | `POST /api/v1/ai/image-to-sketch` | Designer |
| `POST /api/tool2/sketch-to-sketch` | `POST /api/v1/ai/sketch-to-sketch` | Designer |
| `POST /api/spec/recalculate-size` | `POST /api/v1/ai/recalculate-size` | Designer |
| `POST /api/render` | `POST /api/v1/ai/render` | Designer |
| `POST /api/tech-pack/generate` | `POST /api/v1/ai/tech-pack` | Designer |
| `POST /api/fabric/estimate` | `POST /api/v1/ai/fabric-estimate` | Designer |
| `POST /api/tool1/render-bottom` | `POST /api/v1/ai/render-bottom` | Designer |
| `POST /api/tool1/mashup-to-sketch` | `POST /api/v1/ai/mashup-to-sketch` | Designer |
| `POST /api/export-cad-svg` | `POST /api/v1/ai/export-cad-svg` | Designer |
| `POST /api/tool2/editorial-flat` | `POST /api/v1/ai/editorial-flat` | Designer |
| `POST /api/tool2/upload-artwork` | `POST /api/v1/ai/upload-artwork` | Designer |
| `POST /api/tool2/update-artwork-position` | `POST /api/v1/ai/update-artwork-position` | Designer |
| `POST /api/tool3/generate-pattern` | `POST /api/v1/ai/generate-pattern` | Designer |
| `GET /api/size-chart` | `GET /api/v1/ai/size-chart` | Designer |
| `GET /api/fabric-presets` | `GET /api/v1/ai/fabric-presets` | Designer |
| `GET /outputs/{file}` | `GET /api/v1/ai/media/outputs/{file}` | **Public** |

## Request contracts

### Multipart routes
Do **not** set `Content-Type` manually; let the browser/HTTP client add the boundary.

- `image-to-sketch`: `image` (required), `backImage?`, `detailImage?`, `notes?`,
  `prompt?`, `outputStyle?` (`colored` \| `line_art`), `style?`, `mode?`,
  `aspectRatio?`, `removeBackground?` (accepted, but the server pins it to `false`).
- `sketch-to-sketch`: `spec` (JSON string — either the garment spec or a whole
  `image-to-sketch` response), `instruction`, optional `file`, `backFile`,
  `currentFrontPng`, `currentBackPng`, `refImage`, `sourceFrontUrl`, `sourceBackUrl`,
  `autoRender` (default `true`), `views` (`front_and_back` \| `front` \| `back`) and
  `overlay` (rough-sketch file, multipart only). Direct upload mode does not need
  `spec`/`instruction`.
- `render-bottom`: `bottomSpecJson` (JSON string of the bottom spec), optional `image`,
  `notes`.
- `mashup-to-sketch`: `images` repeated 1–4 times, optional `designBrief`.
- `upload-artwork`: `image` (required; png/jpg/webp/svg), `name?`, `zone?`,
  `technique?`, `widthCm?`, `heightCm?`, `offsetFromNeckCm?`, `colorCount?`, `removeBg?`.

Artwork rules: `zone` ∈ `left_chest`, `right_chest`, `center_chest`, `full_back`,
`nape_neck`, `left_sleeve`, `right_sleeve`, `hem_label`;
`technique` ∈ `screen_print`, `embroidery`, `dtg_digital`, `heat_transfer`,
`woven_patch`, `puff_print`; `widthCm` 2–42; `heightCm` 2–50;
`offsetFromNeckCm` 2–65; `colorCount` 1–12.

### JSON routes
- `recalculate-size`: `{ spec, globalSize, sizeSystem? }`
- `render`: the bare garment spec object.
- `fabric-estimate`: the bare garment spec object.
- `tech-pack`: `{ spec, editorialFlatUrl? }` (a bare spec is also accepted).
- `editorial-flat`: `{ spec, instruction?, baseImageUrl? }` (a bare spec is also accepted).
- `update-artwork-position`: `{ spec, artworkId, xPct, yPct, widthCm?, heightCm?, offsetFromNeckCm? }`
- `export-cad-svg`: `{ frontImageUrl?, backImageUrl?, imageUrl?, combinedImageUrl?,
  view: "front" | "back" | "combined", outputStyle?, jobId? }`.
  The URL for the requested `view` is required. Send `Authorization: Bearer <token>`:
  the route is Designer-only. The response body is the raw SVG (`image/svg+xml`), not
  JSON, so read it with `response.text()` or `response.blob()`. Read the filename from
  `Content-Disposition`; CORS exposes it and `X-CAD-Cache` to the browser.
  `frontImageUrl`/`backImageUrl` accept the proxy URL, the upstream `/outputs/...` path,
  or an absolute URL on this API host.

## Media URLs

AI responses contain relative media paths such as:

```
/api/v1/ai/media/outputs/flat_a1b2.png
```

Resolve them against `API_BASE_URL` before binding to `src`:

```ts
export const resolveMediaUrl = (url?: string | null): string | undefined => {
  if (!url) return undefined;
  if (/^https?:\/\//i.test(url) || url.startsWith('data:') || url.startsWith('blob:')) {
    return url;
  }
  return `${API_BASE_URL}${url.startsWith('/') ? '' : '/'}${url}`;
};
```

Then `<img [src]="resolveMediaUrl(result.editorialFlatUrl)">` just works. Media is
public, so no Authorization header, blob conversion, or object-URL cleanup is needed.

When sending a media URL back to the API (for example `editorialFlatUrl` into
`tech-pack`), pass the value you received; the backend normalises both proxy and
upstream forms.

## Errors

The API returns:

```ts
interface ApiError {
  statusCode: number;
  code: string;              // e.g. ai_bad_request, ai_not_found, ai_timeout
  errorMessage: string;      // localized message
  detail?: string;           // upstream English detail for AI errors
  errors?: { field: string; errors: string[] }[]; // validation failures
}
```

Handle at least:

- `400 ai_validation_failed` / `ai_bad_request` — show `detail` and map `errors[]` to
  the matching form fields.
- `401` — existing re-login flow.
- `403` — explain that AI tools are available to Designers only.
- `404 ai_not_found` — missing artwork / missing asset.
- `429` — throttling message and retry/backoff.
- `502 ai_service_unavailable` / `504 ai_timeout` — retry message; generation calls can
  take up to 300 seconds on a cold start, so configure the HTTP timeout to at least
  300 s for AI calls.
- Upload limits: 10 MB per image, 32 MB per single-image request, 48 MB for
  `mashup-to-sketch`.

## Deliverables

1. Update the API base URL configuration and remove all FastAPI hosts.
2. Add/update typed models and one API service (or one function per endpoint) so
   components no longer build URLs themselves.
3. Keep existing function signatures where possible; only change the transport.
4. Add `resolveMediaUrl` and use it wherever AI media is displayed.
5. Update error handling and timeouts as above.
6. Mock-based tests for: successful multipart request, successful JSON request,
   validation error, 401/403, and media URL resolution.

## Acceptance checklist

- `grep` for `onrender.com`, `/api/tool1`, `/api/tool2`, `/api/spec`, `/api/render`,
  `/api/fabric`, `/api/export-cad-svg`, `/api/size-chart`, `/api/fabric-presets`,
  `/outputs/` returns no production code matches.
- Every AI call targets `API_BASE_URL + /api/v1/ai/...`.
- Generated images render through plain `<img>` without a token.
- No live AI request is made by the test suite.
