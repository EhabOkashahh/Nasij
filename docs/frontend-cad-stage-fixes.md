# Frontend fixes prompt — CAD stage (dimension toggle + SVG export)

Copy everything below into your frontend agent.

---

## Task

Fix two bugs in the CAD stage screen: the **"Show CM dimension lines"** toggle and the
**"Export SVG"** button (front and back). The backend is already live. Do not change
the AI service and do not change any other screen.

### API base and auth

- API base: `https://nasij.runasp.net` (production), `http://localhost:5086` (local).
  Keep it in one config value such as `API_BASE_URL`.
- Every call below goes to the .NET API, never to `onrender.com` and never to
  `/api/tool1`, `/api/tool2`, `/api/spec`, `/api/render`.
- Requests need `Authorization: Bearer <token>` for a **Designer** user.
- All **response** keys are **camelCase**. The API converts `front_image_url` into
  `frontImageUrl`. Read camelCase keys only. Snake_case request keys are still
  accepted, but use camelCase for consistency.
- Media paths look like `/api/v1/ai/media/outputs/front.png`. Render them with
  `resolveMediaUrl()` and a plain `<img src>`. Media is public, so no token is needed
  for images.

```ts
export const resolveMediaUrl = (url?: string | null): string | undefined => {
  if (!url) return undefined;
  if (/^https?:\/\//i.test(url) || url.startsWith('data:') || url.startsWith('blob:')) return url;
  return `${API_BASE_URL}${url.startsWith('/') ? '' : '/'}${url}`;
};
```

## Bug 1 — "Show CM dimension lines" must not call the API

**Problem:** the toggle currently sends `POST /api/render`. That endpoint is the old
procedural engine. It answers with `sketch_latest.png` and no `back_image_url`, so the
real Stage 01 / Stage 02 images and the back view disappear.

**Rules:**

1. Delete every API call from the toggle handler. The toggle only flips one boolean.
2. Keep the existing front and back images. Bind them to `frontImageUrl` and
   `backImageUrl` from the Stage 01 / Stage 02 response, through `resolveMediaUrl()`.
3. Draw the dimension lines in the browser with one SVG layer on top of each image.
4. Draw nothing when the toggle is off, when the spec is missing, or when a size is
   0 or empty.

**Data:** read sizes from the spec that Stage 01 / Stage 02 already returned:
`chestCm`, `waistCm`, `hipCm`, `shoulderWidthCm`, `sleeveLengthCm`,
`garmentLengthCm`, `inseamCm`, `easeCm`. If the response also has `poms` or
`measurements`, prefer those rows.

**Component (framework-neutral; adapt to React or Angular):**

```js
const DIM_ROWS = {
  front: [
    { key: 'shoulderWidthCm', label: 'Shoulder', y: 18 },
    { key: 'chestCm',         label: 'Chest',    y: 34 },
    { key: 'waistCm',         label: 'Waist',    y: 52 },
    { key: 'garmentLengthCm', label: 'Length',   y: 84 },
  ],
  back: [
    { key: 'shoulderWidthCm', label: 'Shoulder', y: 18 },
    { key: 'chestCm',         label: 'Chest',    y: 34 },
    { key: 'waistCm',         label: 'Waist',    y: 52 },
    { key: 'garmentLengthCm', label: 'Length',   y: 84 },
  ],
};

export function drawDimensions(svgEl, spec, view) {
  const ns = 'http://www.w3.org/2000/svg';
  svgEl.replaceChildren();
  if (!spec) return;
  for (const row of DIM_ROWS[view] || DIM_ROWS.front) {
    const cm = Number(spec[row.key]);
    if (!Number.isFinite(cm) || cm <= 0) continue;

    const line = document.createElementNS(ns, 'line');
    line.setAttribute('x1', '20');
    line.setAttribute('x2', '80');
    line.setAttribute('y1', row.y);
    line.setAttribute('y2', row.y);
    line.setAttribute('stroke', '#111827');
    line.setAttribute('stroke-width', '0.4');
    svgEl.appendChild(line);

    const text = document.createElementNS(ns, 'text');
    text.setAttribute('x', '50');
    text.setAttribute('y', row.y - 1.5);
    text.setAttribute('text-anchor', 'middle');
    text.setAttribute('font-size', '3.2');
    text.setAttribute('fill', '#111827');
    text.textContent = `${row.label} ${cm} cm`;
    svgEl.appendChild(text);
  }
}
```

**Markup and style:**

```html
<div class="stage-image">
  <img [src]="resolveMediaUrl(result.frontImageUrl)" alt="Front view" />
  <svg #dimSvg class="dimension-overlay" viewBox="0 0 100 100"
       preserveAspectRatio="xMidYMid meet"></svg>
</div>
```

```css
.stage-image { position: relative; }
.dimension-overlay {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
}
.dimension-overlay.is-hidden { display: none; }
```

Call `drawDimensions(dimSvg.nativeElement, spec, 'front')` once when the spec
arrives, and again with `'back'` for the back image. The toggle only adds or removes
`is-hidden`.

**Acceptance:** the browser network tab shows **no request** while you click the
toggle. The front and back images stay the same. Lines and `cm` labels appear and
disappear with the toggle.

## Bug 2 — "Export SVG" must use `POST /api/v1/ai/export-cad-svg`

**Problem:** the button downloads `response.svg_url`. That URL is the old
`sketch_latest.svg` template. The correct endpoint returns a real CAD SVG for one
view.

**Route facts:**

- Full path: `${API_BASE_URL}/api/v1/ai/export-cad-svg`. Not `/api/export-cad-svg`.
- Method: `POST`, JSON body, `Authorization: Bearer <token>` (Designer only).
- Body: `{ frontImageUrl?, backImageUrl?, view: 'front' | 'back', jobId? }`.
  The URL for the requested `view` is required. If that view has no image, disable
  the button for that view.
- Response: the **raw SVG text**, content type `image/svg+xml`. It is **not JSON**.
- Optional headers on the response: `X-CAD-Cache` (`hit` or `miss`) and
  `Content-Disposition` with the file name.
- One call returns one file. For both views, call the endpoint twice.

**Code:**

```js
async function exportCadSvg({ apiBaseUrl, token, result, view }) {
  const resp = await fetch(`${apiBaseUrl}/api/v1/ai/export-cad-svg`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      Accept: 'image/svg+xml',
      Authorization: `Bearer ${token}`,
    },
    body: JSON.stringify({
      frontImageUrl: result.frontImageUrl || result.editorialFlatUrl,
      backImageUrl: result.backImageUrl || result.backEditorialFlatUrl,
      view, // 'front' or 'back'
    }),
  });

  if (!resp.ok) {
    const raw = await resp.text();
    let message = `Export failed (${resp.status})`;
    try {
      const err = JSON.parse(raw);
      message = err.detail || err.errorMessage || message;
    } catch {
      if (raw) message = raw.slice(0, 300);
    }
    throw new Error(message);
  }

  const svgText = await resp.text();
  const header = resp.headers.get('Content-Disposition') || '';
  const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(header);
  const filename = match ? decodeURIComponent(match[1]) : `nasij-cad-${view}.svg`;

  const blob = new Blob([svgText], { type: 'image/svg+xml;charset=utf-8' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  a.click();
  URL.revokeObjectURL(url);

  return { filename, cache: resp.headers.get('X-CAD-Cache') };
}
```

On error, show `errorMessage` or `detail` to the user. For `401`, use the existing
re-login flow. For `403`, say that AI tools are for Designers only.

**Acceptance:** the front button downloads an SVG file that contains the CAD view.
The back button downloads the back SVG. No request goes to `svg_url` or
`sketch_latest.svg`.

## Do not

- Do not call `POST /api/render` or `/api/v1/ai/render` on this screen.
- Do not use `response.svg_url` / `svgUrl` for the export button.
- Do not convert media URLs into blobs or add a token to `<img src>`.
- Do not change the login flow or other screens.
- Do not call the live AI service from automated tests. Mock `fetch`.

## Final check

Grep the CAD screen for `/api/render`, `svg_url`, `svgUrl` and `sketch_latest`. No
match may stay in the code that the two buttons run.
