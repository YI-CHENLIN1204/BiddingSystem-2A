#!/usr/bin/env bash
set -euo pipefail
base="${1:-http://127.0.0.1:19973}"
public_host="${2:-demo.example}"
for i in $(seq 1 60); do
  if curl -fsS --max-time 5 "$base/health/live" >/dev/null 2>&1; then break; fi
  sleep 1
done
curl -fsS "$base/health/live" | grep -q '"status":"live"'
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
curl -fsS "$base/" > "$tmp/index"
for path in /estimation /analysis-cases /analysis-cases/1 /projects; do
  curl -fsS "$base$path" | cmp - "$tmp/index"
done
asset=$(grep -oE '/assets/[^"]+\.js' "$tmp/index" | head -1)
test -n "$asset"
curl -fsS "$base$asset" >/dev/null
code() { curl -sS --max-time 20 -o /dev/null -w '%{http_code}' "$@"; }
for path in /api /api/not-a-real-route /API/not-a-real-route /swagger /health/missing /assets/missing.js; do
  test "$(code "$base$path")" = 404
done
test "$(code -H 'Host: attacker.invalid' "$base/")" = 403
test "$(code -H 'Origin: https://attacker.invalid' "$base/api/not-a-real-route")" = 403
test "$(code -H "Host: $public_host:9973" -H "Origin: http://$public_host:9973" -H 'X-2A-Request: 1' -X POST "$base/api/not-a-real-route")" = 404
for method in POST PUT PATCH DELETE; do
  test "$(code -X "$method" "$base/api/not-a-real-route")" = 403
done
curl -fsS "$base/api/one-d/status" | grep -q '"configured":false'
test "$(code "$base/api/one-d/projects/1/result")" = 403
echo 'Docker split routing and request guards PASS'
