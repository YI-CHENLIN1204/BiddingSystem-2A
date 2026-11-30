#!/usr/bin/env bash
set -euo pipefail
cd "$1"
export Standalone__Enabled=true Standalone__Port=19973 ASPNETCORE_ENVIRONMENT=Production
export ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=1;Database=placeholder;Username=placeholder;Password=placeholder'
# CI-only verifier for a newly generated random credential; never use a fixed production password.
export Standalone__Operator=ci-operator
password="$(openssl rand -hex 24)"
export Standalone__PasswordSalt="$(openssl rand -hex 16)"
export Standalone__PasswordHash="$(openssl kdf -keylen 32 -kdfopt digest:SHA256 -kdfopt "pass:$password" -kdfopt "hexsalt:$Standalone__PasswordSalt" -kdfopt iter:210000 PBKDF2 | tr -d ':\n')"
auth=(-u "$Standalone__Operator:$password")
dotnet 崴正.dll > /tmp/2a-standalone-smoke.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; cat /tmp/2a-standalone-smoke.log' EXIT
base=http://127.0.0.1:19973
for i in $(seq 1 40); do
  if curl -fsS "$base/health/live" >/dev/null 2>&1; then break; fi
  sleep 1
done
curl -fsS "$base/health/live" | grep -q '"status":"live"'
for path in / /api/audit-logs /api/projects /api/Estimation/mapping-items; do
  test "$(curl -sS -o /dev/null -w '%{http_code}' "$base$path")" = 401
  test "$(curl -sS -u "$Standalone__Operator:incorrect-password-0000" -o /dev/null -w '%{http_code}' "$base$path")" = 401
done
test "$(curl "${auth[@]}" -sS -H 'Host: attacker.invalid' -o /dev/null -w '%{http_code}' "$base/")" = 403
test "$(curl "${auth[@]}" -sS -H 'Origin: https://attacker.invalid' -o /dev/null -w '%{http_code}' "$base/api/projects")" = 403
test "$(curl "${auth[@]}" -sS -X POST -o /dev/null -w '%{http_code}' "$base/api/projects/1/publish-history")" = 403
echo "STANDALONE ACCESS CHECKS PASS"
curl "${auth[@]}" -fsS "$base/" > /tmp/2a-index.html
cmp /tmp/2a-index.html wwwroot/index.html
curl "${auth[@]}" -fsS "$base/analysis-cases/123" | cmp - wwwroot/index.html
asset="$(find wwwroot/assets -type f -name '*.js' -print -quit)"
test -n "$asset"
curl "${auth[@]}" -fsS "$base/${asset#wwwroot/}" | cmp - "$asset"
for path in /api /api/not-a-real-route /API/not-a-real-route /swagger/index.html /swagger /assets/missing.js /health/missing; do
  test "$(curl "${auth[@]}" -sS -o /tmp/2a-missing -w '%{http_code}' "$base$path")" = 404
  if cmp -s /tmp/2a-missing wwwroot/index.html; then exit 1; fi
done
test "$(curl "${auth[@]}" -H "X-2A-Request: 1" -sS -X POST -o /dev/null -w '%{http_code}' "$base/api/not-a-real-route")" = 404
ss -ltn 'sport = :19973' | grep -q '127.0.0.1:19973'
if ss -ltn 'sport = :19973' | grep -Eq '0\.0\.0\.0:19973|\*:19973|\[::\]:19973'; then exit 1; fi
echo "STANDALONE SMOKE PASS: homepage, deep route, asset, API/Swagger 404, loopback"


# Verify the distinct anonymous mode without connecting to any real database.
kill "$pid"; wait "$pid" || true
export Standalone__PublicDemo=true
unset Standalone__Operator Standalone__PasswordSalt Standalone__PasswordHash
if dotnet 崴正.dll > /tmp/2a-demo-invalid.log 2>&1; then
  echo "Public demo unexpectedly accepted a non-demo DB"; exit 1
fi
grep -q 'Public demo requires the isolated local' /tmp/2a-demo-invalid.log
export ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=1;Database=2a_demo;Username=2a_demo_reader;Password=placeholder'
dotnet 崴正.dll > /tmp/2a-demo-smoke.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; cat /tmp/2a-demo-smoke.log' EXIT
for i in $(seq 1 40); do
  if curl -fsS "$base/health/live" >/dev/null 2>&1; then break; fi
  sleep 1
done
curl -fsS "$base/health/live" | grep -q '"status":"live"'
curl -fsS "$base/" | cmp - wwwroot/index.html
curl -fsS "$base/projects" | cmp - wwwroot/index.html
curl -fsS "$base/${asset#wwwroot/}" | cmp - "$asset"
for method in POST PUT DELETE PATCH; do
  test "$(curl -sS -X "$method" -o /dev/null -w '%{http_code}' "$base/api/projects/1")" = 403
done
test "$(curl -sS -H 'Origin: https://attacker.invalid' -o /dev/null -w '%{http_code}' "$base/")" = 403
test "$(curl -sS -o /dev/null -w '%{http_code}' "$base/api/not-a-real-route")" = 404
ss -ltn 'sport = :19973' | grep -q '0.0.0.0:19973'
echo "PUBLIC DEMO SMOKE PASS: anonymous frontend, external bind, DB guard, writes blocked"

# Anonymous interactive demo, loopback only, no real DB calls.
kill "$pid"; wait "$pid" || true
export Standalone__PublicDemo=false Standalone__InteractiveDemo=true
export ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=1;Database=placeholder;Username=placeholder;Password=placeholder'
dotnet 崴正.dll > /tmp/2a-interactive-smoke.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; cat /tmp/2a-interactive-smoke.log' EXIT
for i in $(seq 1 40); do
  if curl -fsS "$base/health/live" >/dev/null 2>&1; then break; fi
  sleep 1
done
curl -fsS "$base/health/live" | grep -q '"status":"live"'
curl -fsS "$base/" | cmp - wwwroot/index.html
curl -fsS "$base/projects" | cmp - wwwroot/index.html
test "$(curl -sS -H 'Host: attacker.invalid' -o /dev/null -w '%{http_code}' "$base/")" = 403
test "$(curl -sS -H 'Origin: https://attacker.invalid' -o /dev/null -w '%{http_code}' "$base/")" = 403
for method in POST PUT DELETE PATCH; do
  test "$(curl -sS -X "$method" -o /dev/null -w '%{http_code}' "$base/api/not-a-real-route")" = 403
  test "$(curl -sS -X "$method" -H 'X-2A-Request: 1' -o /dev/null -w '%{http_code}' "$base/api/not-a-real-route")" = 404
done
ss -ltn 'sport = :19973' | grep -q '127.0.0.1:19973'
if ss -ltn 'sport = :19973' | grep -Eq '0\.0\.0\.0:19973|\*:19973|\[::\]:19973'; then exit 1; fi
echo "INTERACTIVE DEMO SMOKE PASS: anonymous frontend, loopback, mutation routing"

# Public interactive opt-in; placeholder connection only, never mutate an actual DB.
kill "$pid"; wait "$pid" || true
export Standalone__PublicInteractive=true Standalone__PublicHost=demo.example
if dotnet 崴正.dll > /tmp/2a-public-interactive-invalid.log 2>&1; then
  echo "Public interactive unexpectedly accepted missing acknowledgement"; exit 1
fi
grep -q 'Public interactive requires' /tmp/2a-public-interactive-invalid.log
export Standalone__AcceptAnonymousWrites=true
dotnet 崴正.dll > /tmp/2a-public-interactive-smoke.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; cat /tmp/2a-public-interactive-smoke.log' EXIT
for i in $(seq 1 40); do
  if curl -fsS "$base/health/live" >/dev/null 2>&1; then break; fi
  sleep 1
done
curl -fsS -H 'Host: demo.example:19973' "$base/" | cmp - wwwroot/index.html
curl -fsS -H 'Host: demo.example:19973' "$base/estimation" | cmp - wwwroot/index.html
curl -fsS -H 'Host: demo.example:19973' "$base/analysis-cases?tab=estimate" | cmp - wwwroot/index.html
test "$(curl -sS -H 'Host: attacker.invalid' -o /dev/null -w '%{http_code}' "$base/")" = 403
test "$(curl -sS -H 'Host: demo.example:19973' -H 'Origin: https://attacker.invalid' -o /dev/null -w '%{http_code}' "$base/")" = 403
for method in POST PUT DELETE PATCH; do
  test "$(curl -sS -H 'Host: demo.example:19973' -X "$method" -o /dev/null -w '%{http_code}' "$base/api/not-a-real-route")" = 403
  test "$(curl -sS -H 'Host: demo.example:19973' -H 'Origin: http://demo.example:19973' -H 'X-2A-Request: 1' -X "$method" -o /dev/null -w '%{http_code}' "$base/api/not-a-real-route")" = 404
done
test "$(curl -sS -H 'Host: demo.example:19973' -o /dev/null -w '%{http_code}' "$base/api/oned")" = 403
ss -ltn 'sport = :19973' | grep -q '0.0.0.0:19973'
echo "PUBLIC INTERACTIVE SMOKE PASS: external bind, explicit acknowledgement, host/origin and mutation routing"

# Regression: local status is metadata only; external integration remains blocked.
curl -fsS -H 'Host: demo.example:19973' "$base/api/one-d/status" | grep -q '"configured":false'
test "$(curl -sS -H 'Host: demo.example:19973' -o /dev/null -w '%{http_code}' "$base/api/one-d/projects/1/result")" = 403
test "$(curl -sS -H 'Host: demo.example:19973' -X POST -H 'X-2A-Request: 1' -o /dev/null -w '%{http_code}' "$base/api/one-d/status")" = 403
echo "PUBLIC INTERACTIVE LOCAL STATUS REGRESSION PASS"
