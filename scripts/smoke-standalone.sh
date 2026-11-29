#!/usr/bin/env bash
set -euo pipefail
cd "$1"
export Standalone__Enabled=true Standalone__Port=19973 ASPNETCORE_ENVIRONMENT=Production
export ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=1;Database=placeholder;Username=placeholder;Password=placeholder'
dotnet 崴正.dll > /tmp/2a-standalone-smoke.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; cat /tmp/2a-standalone-smoke.log' EXIT
base=http://127.0.0.1:19973
for i in $(seq 1 40); do
  if curl -fsS "$base/health/live" >/dev/null 2>&1; then break; fi
  sleep 1
done
curl -fsS "$base/health/live" | grep -q '"status":"live"'
curl -fsS "$base/" > /tmp/2a-index.html
cmp /tmp/2a-index.html wwwroot/index.html
curl -fsS "$base/analysis-cases/123" | cmp - wwwroot/index.html
asset="$(find wwwroot/assets -type f -name '*.js' -print -quit)"
test -n "$asset"
curl -fsS "$base/${asset#wwwroot/}" | cmp - "$asset"
for path in /api /api/not-a-real-route /API/not-a-real-route /swagger/index.html /swagger /assets/missing.js /health/missing; do
  test "$(curl -sS -o /tmp/2a-missing -w '%{http_code}' "$base$path")" = 404
  if cmp -s /tmp/2a-missing wwwroot/index.html; then exit 1; fi
done
test "$(curl -sS -X POST -o /dev/null -w '%{http_code}' "$base/api/not-a-real-route")" = 404
ss -ltn 'sport = :19973' | grep -q '127.0.0.1:19973'
if ss -ltn 'sport = :19973' | grep -Eq '0\.0\.0\.0:19973|\*:19973|\[::\]:19973'; then exit 1; fi
echo "STANDALONE SMOKE PASS: homepage, deep route, asset, API/Swagger 404, loopback"
