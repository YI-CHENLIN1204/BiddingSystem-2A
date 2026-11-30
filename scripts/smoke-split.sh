#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 2 && $# != 3 ]]; then
    echo 'Usage: smoke-split.sh FRONTEND_DIRECTORY API_DIRECTORY [ISOLATED_WORKBOOK]' >&2
    exit 2
fi

root="$(cd "$(dirname "$0")/.." && pwd)"
web="$(realpath "$1")"
api="$(realpath "$2")"
tmp="$(mktemp -d)"
nginx_bin="${NGINX_BIN:-nginx}"
api_pid=
nginx_pid=
cleanup() {
    for pid in "$api_pid" "$nginx_pid"; do
        if [[ -n "$pid" ]]; then
            kill "$pid" 2>/dev/null || true
            wait "$pid" 2>/dev/null || true
        fi
    done
}
trap 'cleanup; rm -rf -- "$tmp"' EXIT
trap 'echo "Split smoke failed at line $LINENO" >&2; tail -n 65 "$tmp/api.log" "$tmp/nginx.log" >&2 2>/dev/null || true' ERR

if [[ $# == 3 ]]; then
    : "${ConnectionStrings__DefaultConnection:?isolated candidate_test connection required}"
    # Restrict writes to the database name and loopback fixture used by MappingReviewFixture.
    test "$ConnectionStrings__DefaultConnection" = 'Host=127.0.0.1;Port=5432;Database=candidate_test;Username=postgres;Password=ci-admin-placeholder'
    workbook="$(realpath "$3")"
else
    export ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=1;Database=placeholder;Username=placeholder;Password=placeholder'
fi

test -s "$web/index.html"
test -s "$api/崴正.dll"
test ! -e "$api/wwwroot"
export Standalone__Enabled=true Standalone__ApiOnly=true Standalone__Port=19973 ASPNETCORE_ENVIRONMENT=Production
export Standalone__Operator=split-smoke
password="$(openssl rand -hex 24)"
export Standalone__PasswordSalt="$(openssl rand -hex 16)"
export Standalone__PasswordHash="$(openssl kdf -keylen 32 -kdfopt digest:SHA256 -kdfopt "pass:$password" -kdfopt "hexsalt:$Standalone__PasswordSalt" -kdfopt iter:210000 PBKDF2 | tr -d ':\n')"
auth=(-u "$Standalone__Operator:$password")

start_api() {
    (cd "$api" && exec dotnet 崴正.dll) > "$tmp/api.log" 2>&1 &
    api_pid=$!
    for _ in {1..40}; do
        if curl -fsS http://127.0.0.1:19973/health/live > /dev/null 2>&1; then
            kill -0 "$api_pid"
            return
        fi
        kill -0 "$api_pid"
        sleep 1
    done
    return 1
}
mkdir "$tmp/body" "$tmp/proxy" "$tmp/fastcgi" "$tmp/uwsgi" "$tmp/scgi"
cat > "$tmp/nginx.conf" <<NGINX
worker_processes 1;
pid $tmp/nginx.pid;
error_log $tmp/nginx.log;
events {}
http {
    access_log off;
    types { text/html html; text/javascript js; text/css css; }
    client_body_temp_path $tmp/body;
    proxy_temp_path $tmp/proxy;
    fastcgi_temp_path $tmp/fastcgi;
    uwsgi_temp_path $tmp/uwsgi;
    scgi_temp_path $tmp/scgi;
    include "$tmp/site.conf";
}
NGINX
ln -s "$web" "$tmp/current"
sed "s|/srv/2a/frontend/current|\"$tmp/current\"|" "$root/deploy/split/nginx.conf" > "$tmp/site.conf"
"$nginx_bin" -t -p "$tmp" -c "$tmp/nginx.conf"
"$nginx_bin" -p "$tmp" -c "$tmp/nginx.conf" -g 'daemon off;' &
nginx_pid=$!
base=http://127.0.0.1:29973
for _ in {1..10}; do
    if curl -fsS "$base/" > /dev/null 2>&1; then break; fi
    sleep 1
done
curl -fsS "$base/" | cmp - "$web/index.html"
test "$(curl -sS -o /dev/null -w '%{http_code}' "$base/api/analysis-cases/policy")" = 502
start_api
endpoint="$base/api/analysis-cases/policy"
curl -fsS "$base/analysis-cases/123" | cmp - "$web/index.html"
asset="$(find "$web/assets" -type f -name '*.js' -print -quit)"
curl -fsS "$base/${asset#"$web/"}" | cmp - "$asset"
test "$(curl -sS -o /dev/null -w '%{http_code}' "$endpoint")" = 401
test "$(curl "${auth[@]}" -sS -o /dev/null -w '%{http_code}' -H 'Origin: https://other.example' "$endpoint")" = 403
test "$(curl "${auth[@]}" -sS -o /dev/null -w '%{http_code}' --data '' "$base/api/analysis-cases/from-upload")" = 403
curl "${auth[@]}" -fsS -H "Origin: $base" "$endpoint" | jq -e '.selfUpload.enabled == true'
for path in /api/missing /assets/missing.js /health/live /swagger/index.html /RELEASE_COMMIT; do
    test "$(curl "${auth[@]}" -sS -o /dev/null -w '%{http_code}' "$base$path")" = 404
done
test "$(curl "${auth[@]}" -sS -o /dev/null -w '%{http_code}' http://127.0.0.1:19973/analysis-cases/123)" = 404

# Restart the backend while Nginx keeps serving the same frontend release.
kill "$api_pid"
wait "$api_pid" || true
api_pid=
curl -fsS "$base/" | cmp - "$web/index.html"
start_api
curl "${auth[@]}" -fsS "$endpoint" | jq -e '.selfUpload.enabled == true'

# Replace and roll back the frontend release without restarting the API.
mkdir "$tmp/candidate"
cp "$web/index.html" "$tmp/candidate/index.html"
printf '\n<!-- split smoke candidate -->\n' >> "$tmp/candidate/index.html"
ln -s "$tmp/candidate" "$tmp/next"
mv -Tf "$tmp/next" "$tmp/current"
curl -fsS "$base/" | cmp - "$tmp/candidate/index.html"
curl "${auth[@]}" -fsS "$endpoint" | jq -e '.selfUpload.enabled == true'
ln -s "$web" "$tmp/next"
mv -Tf "$tmp/next" "$tmp/current"
curl -fsS "$base/" | cmp - "$web/index.html"
kill -0 "$api_pid"

if [[ $# == 3 ]]; then
    call() { curl "${auth[@]}" --fail-with-body -sS -H "Origin: $base" -H 'X-2A-Request: 1' "$@"; }
    metadata=(-F 'projectType=住宅' -F 'structureType=RC' -F 'city=台中市' -F 'totalFloorArea=1200' -F 'siteArea=400' -F 'floorCount=5' -F 'basementFloorCount=1')
    call -F "excelFile=@$workbook" -F 'includedSheetNames=["B"]' "${metadata[@]}" -F 'projectName=Split release fixture' -F 'projectMonth=2025-01' "$base/api/Estimation/upload-final-bid" > "$tmp/import.json"
    project="$(jq -er '.projectId' "$tmp/import.json")"
    item="$(call "$base/api/Estimation/mapping-items?projectId=$project&status=All" | jq -er '.items[0].finalBidItemId')"
    steel="$(call "$base/api/Estimation/material-options" | jq -er '.[] | select(.materialName == "鋼筋") | .materialId')"
    call -F "finalBidItemId=$item" -F "materialId=$steel" "$base/api/Estimation/update-material-mapping" |
        jq -e '.mappingStatus == "Manual"'
    call --data '' -H "Idempotency-Key: $(cat /proc/sys/kernel/random/uuid)" "$base/api/projects/$project/publish-history" |
        jq -e '.historyStatus == "Approved" and .activeHistoryCount == 1'
    call "$base/api/projects/$project" | jq -e '.historyStatus == "Approved"'
    call -F "excelFile=@$workbook" -F 'includedSheetNames=["B"]' "${metadata[@]}" -F 'caseName=Split release analysis' -F 'projectDate=2026-01-01' "$base/api/analysis-cases/from-upload" > "$tmp/case.json"
    case_id="$(jq -er '.analysisCaseId' "$tmp/case.json")"
    version="$(jq -er '.analysisBidVersionId' "$tmp/case.json")"
    analysis="$base/api/analysis-cases/$case_id/versions/$version"
    call -H 'Content-Type: application/json' -d '{}' "$analysis/quantity-analysis" | jq -e '.analysisRunId > 0 and .result.analyzedGroupCount == 1 and any(.result.items[]; .range.hasEnoughSamples and .range.medianQuantity > 0)'
    call -H 'Content-Type: application/json' -d '{"majorCategory":"結構體工程"}' "$analysis/major-price-analysis" | jq -e '.analysisRunId > 0 and .result.hasEnoughSamples and .result.medianAmount > 0'
    echo 'PASS: isolated PostgreSQL upload, manual mapping, publication and both analysis endpoints'
fi

echo 'PASS: separate Vue and API packages, Nginx routing, API access, independent backend restart'
