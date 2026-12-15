#!/usr/bin/env bash
# Local smoke run for the NASIJ customer design journey.
# Needs a real API process on BASE and the dev seeder accounts. Prints status codes only.
# Tokens and request bodies are never printed.
set -u

BASE="${BASE:-http://127.0.0.1:5099}"
API="http://127.0.0.1:5099/api/v1"
BASE="$API"
TMP="$(mktemp -d)"
PASSWORD="${DEV_SEED_PASSWORD:-Smoke-Pass-1234!}"
FAIL=0

cleanup() { rm -rf "$TMP"; }
trap cleanup EXIT

check() {
  local name="$1" expected="$2" actual="$3"
  if [ "$actual" = "$expected" ]; then
    echo "OK   $name -> $actual"
  else
    echo "FAIL $name expected $expected got $actual"
    FAIL=1
  fi
}

json() {
  node -e 'let d="";process.stdin.on("data",c=>d+=c).on("end",()=>{try{const j=JSON.parse(d);let v=j;for(const k of (process.argv[1]||"").split(".").filter(Boolean)){v=v==null?undefined:v[k];}console.log(v==null?"":(typeof v==="object"?JSON.stringify(v):String(v)));}catch(e){console.log("");}})' "$1" < "$2"
}

api() {
  local method="$1" path="$2" token="$3" data="${4:-}"
  shift 4 2>/dev/null || true
  local args=(-s -o "$TMP/body" -w '%{http_code}' -X "$method" "$BASE$path")
  [ -n "$token" ] && args+=(-H "Authorization: Bearer $token")
  [ -n "$data" ] && args+=(-H "Content-Type: application/json" --data-binary "@$data")
  args+=("$@")
  curl "${args[@]}"
}

login() {
  local email="$1" file="$TMP/login.json"
  printf '{"email":"%s","password":"%s"}' "$email" "$PASSWORD" > "$file"
  local code
  code=$(api POST "/auth/login" "" "$file")
  check "login $email" 200 "$code" >&2
  json accessToken "$TMP/body"
}

# --- 1. tokens ---
CUSTOMER_TOKEN=$(login "smoke.customer@nasij.local")
DESIGNER_TOKEN=$(login "smoke.designer@nasij.local")
DESIGNER_ID=$(json userId "$TMP/body")
OTHER_TOKEN=$(login "smoke.other@nasij.local")
[ -z "$CUSTOMER_TOKEN" ] || [ -z "$DESIGNER_TOKEN" ] || [ -z "$OTHER_TOKEN" ] && { echo "Missing token; stop."; exit 1; }

# --- 2. discovery ---
check "search designers (customer)" 200 "$(api GET "/designers?limit=20" "$CUSTOMER_TOKEN" "")"
check "search designers (designer, stricter main rule)" 403 "$(api GET "/designers?limit=20" "$DESIGNER_TOKEN" "")"
check "design-options" 200 "$(api GET "/designers/$DESIGNER_ID/design-options" "$CUSTOMER_TOKEN" "")"

# --- 3. measurements ---
check "get measurements before save" 404 "$(api GET "/me/measurements" "$CUSTOMER_TOKEN" "")"
printf '{"method":"guided","unit":"cm","garment":"blazer","chest":98,"waist":82,"shoulder":46,"arm":62,"hips":100,"height":175}' > "$TMP/measurements.json"
check "save measurements" 200 "$(api PUT "/me/measurements" "$CUSTOMER_TOKEN" "$TMP/measurements.json")"
check "get measurements" 200 "$(api GET "/me/measurements" "$CUSTOMER_TOKEN" "")"
check "delete measurements" 204 "$(api DELETE "/me/measurements" "$CUSTOMER_TOKEN" "")"
check "get measurements after delete" 404 "$(api GET "/me/measurements" "$CUSTOMER_TOKEN" "")"

# --- 4. draft + example JSON ---
printf '{"currentStep":"designer"}' > "$TMP/create-draft.json"
check "start draft" 201 "$(api POST "/design-drafts" "$CUSTOMER_TOKEN" "$TMP/create-draft.json")"
DRAFT_ID=$(json draftId "$TMP/body")

node -e '
const fs=require("fs");
const designerId=process.argv[1];
const d=JSON.parse(fs.readFileSync(process.argv[2],"utf8"));
const body={"currentStep":"confirm","brief":{
 "designerId":designerId,"startingMethod":"directPiece","garment":"blazer","style":"classic",
 "color":{"state":"selected","key":"olive"},"fit":{"state":"selected","key":"regular"},
 "specificMaterial":{"state":"selected","key":"linen"},
 "details":{"pocket":{"state":"selected","key":"flap"}},
 "extras":{"initials":{"state":"selected","text":"MH","placement":"left"}},
 "sizing":{"method":"globalSize","globalSize":"m"},
 "deadlinePreference":"flexible","budget":{"state":"amount","piasters":150000},
 "notes":"Room for layering"}};
fs.writeFileSync(process.argv[3],JSON.stringify(body));
' "$DESIGNER_ID" "$TMP/create-draft.json" "$TMP/example.json"

check "replace draft with example JSON (If-Match 1)" 200 "$(api PUT "/design-drafts/$DRAFT_ID" "$CUSTOMER_TOKEN" "$TMP/example.json" -H 'If-Match: "1"')"
check "stale If-Match" 412 "$(api PUT "/design-drafts/$DRAFT_ID" "$CUSTOMER_TOKEN" "$TMP/example.json" -H 'If-Match: "1"')"
check "missing If-Match" 428 "$(api PUT "/design-drafts/$DRAFT_ID" "$CUSTOMER_TOKEN" "$TMP/example.json")"

# PUT idempotency: same key + same payload replays; same key + different payload is 409.
node -e '
const fs=require("fs");const d=JSON.parse(fs.readFileSync(process.argv[1],"utf8"));
d.brief.notes="First keyed write";fs.writeFileSync(process.argv[2],JSON.stringify(d));
d.brief.notes="Second keyed write";fs.writeFileSync(process.argv[3],JSON.stringify(d));
' "$TMP/example.json" "$TMP/put-key-a.json" "$TMP/put-key-b.json"
check "keyed PUT first" 200 "$(api PUT "/design-drafts/$DRAFT_ID" "$CUSTOMER_TOKEN" "$TMP/put-key-a.json" -H 'If-Match: "2"' -H 'Idempotency-Key: put-key-1')"
check "keyed PUT replay with stale If-Match" 200 "$(api PUT "/design-drafts/$DRAFT_ID" "$CUSTOMER_TOKEN" "$TMP/put-key-a.json" -H 'If-Match: "2"' -H 'Idempotency-Key: put-key-1')"
check "keyed PUT same key different payload" 409 "$(api PUT "/design-drafts/$DRAFT_ID" "$CUSTOMER_TOKEN" "$TMP/put-key-b.json" -H 'If-Match: "2"' -H 'Idempotency-Key: put-key-1')"
check "restore example JSON (If-Match 3)" 200 "$(api PUT "/design-drafts/$DRAFT_ID" "$CUSTOMER_TOKEN" "$TMP/example.json" -H 'If-Match: "3"')"

# --- 5. attachments + rate limit ---
printf '\x89PNG\r\n\x1a\n00000000' > "$TMP/png.bin"
PNG_FOR_CURL=$(cygpath -m "$TMP/png.bin")
upload() {
  local token="$1"
  curl -s -o "$TMP/body" -w '%{http_code}' -X POST "$BASE/attachments" \
    -H "Authorization: Bearer $token" \
    -F "file=@$PNG_FOR_CURL;type=image/png;filename=photo.png" -F "purpose=inspiration"
}
check "upload attachment 1" 201 "$(upload "$CUSTOMER_TOKEN")"
ATT1=$(json id "$TMP/body")
check "other customer reads attachment 1" 404 "$(api GET "/attachments/$ATT1" "$OTHER_TOKEN" "")"
check "delete attachment 1" 204 "$(api DELETE "/attachments/$ATT1" "$CUSTOMER_TOKEN" "")"
check "upload attachment 2" 201 "$(upload "$CUSTOMER_TOKEN")"
ATT2=$(json id "$TMP/body")
check "upload attachment 3" 201 "$(upload "$CUSTOMER_TOKEN")"
check "upload attachment 4 (rate limit)" 429 "$(upload "$CUSTOMER_TOKEN")"
RATE_CODE=$(json code "$TMP/body")
check "429 error code" "too_many_requests" "$RATE_CODE"

# --- 6. submit, replay, rules ---
check "submit without Idempotency-Key" 400 "$(api POST "/design-drafts/$DRAFT_ID/submit" "$CUSTOMER_TOKEN" "" -H 'X-Empty: 1')"
check "submit with Idempotency-Key" 201 "$(api POST "/design-drafts/$DRAFT_ID/submit" "$CUSTOMER_TOKEN" "" -H 'Idempotency-Key: submit-key-1')"
REQUEST_ID=$(json requestId "$TMP/body")
check "replay submit with same key" 201 "$(api POST "/design-drafts/$DRAFT_ID/submit" "$CUSTOMER_TOKEN" "" -H 'Idempotency-Key: submit-key-1')"
REPLAY_ID=$(json requestId "$TMP/body")
if [ "$REQUEST_ID" = "$REPLAY_ID" ] && [ -n "$REQUEST_ID" ]; then echo "OK   replay returns the same requestId"; else echo "FAIL replay requestId differs"; FAIL=1; fi
check "submit again with a different key" 409 "$(api POST "/design-drafts/$DRAFT_ID/submit" "$CUSTOMER_TOKEN" "" -H 'Idempotency-Key: submit-key-2')"
check "submit conflict code" "draft_already_submitted" "$(json code "$TMP/body")"

# --- 7. tracking ---
check "list requests" 200 "$(api GET "/design-requests" "$CUSTOMER_TOKEN" "")"
check "read request" 200 "$(api GET "/design-requests/$REQUEST_ID" "$CUSTOMER_TOKEN" "")"
check "request status submitted" "submitted" "$(json status "$TMP/body")"
check "list request events" 200 "$(api GET "/design-requests/$REQUEST_ID/events" "$CUSTOMER_TOKEN" "")"

# --- 8. designer transitions ---
printf '{"transition":"inReview"}' > "$TMP/inreview.json"
printf '{"transition":"needsClarification"}' > "$TMP/clarify.json"
check "designer list requests" 200 "$(api GET "/designer/design-requests" "$DESIGNER_TOKEN" "")"
check "designer read request" 200 "$(api GET "/designer/design-requests/$REQUEST_ID" "$DESIGNER_TOKEN" "")"
check "designer record inReview" 201 "$(api POST "/designer/design-requests/$REQUEST_ID/events" "$DESIGNER_TOKEN" "$TMP/inreview.json")"
check "designer record needsClarification" 201 "$(api POST "/designer/design-requests/$REQUEST_ID/events" "$DESIGNER_TOKEN" "$TMP/clarify.json")"

# --- 9. customer cancel + illegal transition ---
check "customer cancel from needsClarification" 200 "$(api POST "/design-requests/$REQUEST_ID/cancel" "$CUSTOMER_TOKEN" "")"
check "cancelled status" "cancelled" "$(json status "$TMP/body")"
check "illegal designer transition after cancel" 409 "$(api POST "/designer/design-requests/$REQUEST_ID/events" "$DESIGNER_TOKEN" "$TMP/inreview.json")"
check "illegal transition code" "invalid_status_transition" "$(json code "$TMP/body")"
check "illegal customer cancel twice" 409 "$(api POST "/design-requests/$REQUEST_ID/cancel" "$CUSTOMER_TOKEN" "")"

# --- 10. wrong role + cross-owner ---
check "designer on customer list (403)" 403 "$(api GET "/design-requests" "$DESIGNER_TOKEN" "")"
check "customer on designer list (403)" 403 "$(api GET "/designer/design-requests" "$CUSTOMER_TOKEN" "")"
check "other customer reads request (404)" 404 "$(api GET "/design-requests/$REQUEST_ID" "$OTHER_TOKEN" "")"
check "other customer reads events (404)" 404 "$(api GET "/design-requests/$REQUEST_ID/events" "$OTHER_TOKEN" "")"
check "other customer reads draft (404)" 404 "$(api GET "/design-drafts/$DRAFT_ID" "$OTHER_TOKEN" "")"
check "other customer reads attachment (404)" 404 "$(api GET "/attachments/$ATT2" "$OTHER_TOKEN" "")"

echo "----"
if [ "$FAIL" -eq 0 ]; then echo "SMOKE RESULT: PASS"; else echo "SMOKE RESULT: FAIL"; fi
exit "$FAIL"
