#!/usr/bin/env bash
set -euo pipefail
cd "$1"
export Standalone__Enabled=true Standalone__Port=19973 ASPNETCORE_ENVIRONMENT=Production
export ResearchCandidate__Enabled=true
export ResearchCandidate__Token="$(openssl rand -hex 32)"
dotnet 崴正.dll > /tmp/2a-candidate-api.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; cat /tmp/2a-candidate-api.log' EXIT
base=http://127.0.0.1:19973
url="$base/api/research/candidate-preview"
for i in $(seq 1 40); do
  if curl -fsS "$base/health/live" >/dev/null 2>&1; then break; fi
  sleep 1
done
curl -fsS "$base/health/live" | jq -e '.status=="live"'
fixture='[{"document":"synthetic","sheet":"A","row":1,"projectType":"廠房","majorCategory":"結構體工程","itemCode":"1","name":"鋼筋材料費","spec":"","note":"","unit":"T","quantity":2},{"document":"synthetic","sheet":"A","row":2,"projectType":"廠房","majorCategory":"結構體工程","itemCode":"2","name":"混凝土","spec":"不含材料","note":"","unit":"M3","quantity":3},{"document":"synthetic","sheet":"B","row":1,"projectType":"廠房","majorCategory":"結構體工程","itemCode":"3","name":"鋼柱工程","spec":"","note":"","unit":"KG","quantity":100}]'
request() { curl -sS -o /tmp/2a-api-body -w '%{http_code}' -H 'Content-Type: application/json' "$@" "$url"; }
test "$(request -d "$fixture")" = 401
test "$(request -H 'Authorization: Bearer invalid' -d "$fixture")" = 401
test "$(request -H 'X-Forwarded-For: 127.0.0.1' -d "$fixture")" = 401
auth="Authorization: Bearer $ResearchCandidate__Token"
test "$(request -H "$auth" -d "$fixture")" = 200
jq -e '.count==3 and .canPublish==false and .rows[0].candidateMaterialId==2 and .rows[0].previewQuantity==2000 and .rows[1].previewQuantity==null and .rows[2].candidateMaterialId==3 and .rows[2].previewQuantity==null and ([.rows[].canPublish]|all(.==false))' /tmp/2a-api-body
test "$(request -H "$auth" -d '[]')" = 400
test "$(request -H "$auth" -d '[null]')" = 400
test "$(request -H "$auth" -d "$(jq -c '.[0].projectType="unknown"' <<< "$fixture")")" = 400
test "$(request -H "$auth" -d "$(jq -c '. + [.[0]]' <<< "$fixture")")" = 400
test "$(request -H "$auth" -d "$(jq -c '.[1].document="other"' <<< "$fixture")")" = 400
test "$(request -H "$auth" -d "$(jq -c '.[1].projectType="住宅"' <<< "$fixture")")" = 400
duplicate="$(jq -c '.[1]= (.[0] | .sheet="B" | .unit="KG" | .quantity=2000) | .[2].row=2' <<< "$fixture")"
test "$(request -H "$auth" -d "$duplicate")" = 200
jq -e '.rows[0].previewQuantity==null and .rows[1].previewQuantity==null and .rows[0].reason=="DUPLICATE_MEASUREMENT_REVIEW" and .rows[1].reason=="DUPLICATE_MEASUREMENT_REVIEW"' /tmp/2a-api-body
for path in /api/audit-logs /api/final-bids /api/projects /api/not-found; do
  test "$(curl -sS -o /dev/null -w '%{http_code}' -H "$auth" "$base$path")" = 404
  test "$(curl -sS -o /dev/null -w '%{http_code}' -H "$auth" -X POST "$base$path")" = 404
done
# Upload real synthetic XLSX through the same parser as legacy import.
file="$3"
sheets="$base/api/research/candidate-sheets"
workbook="$base/api/research/candidate-workbook"
test "$(curl -sS -o /tmp/2a-api-body -w '%{http_code}' -F "excelFile=@$file" "$sheets")" = 401
test "$(curl -sS -o /tmp/2a-api-body -w '%{http_code}' -H "$auth" -F "excelFile=@$file" "$sheets")" = 200
jq -e '.sheets==["A","B"]' /tmp/2a-api-body
upload() { curl -sS -o /tmp/2a-api-body -w '%{http_code}' -H "$auth" -F "excelFile=@$file" -F 'projectType=住宅' "$@" "$workbook"; }
test "$(upload)" = 400
test "$(upload -F 'includedSheetNames=missing')" = 400
test "$(upload -F 'includedSheetNames=A')" = 200
jq -e '.count==2 and .canPublish==false and .rows[0].source.sheet=="A" and .rows[0].source.row==2 and .rows[0].previewQuantity==2000 and .rows[1].source.note=="不含材料" and .rows[1].previewQuantity==null' /tmp/2a-api-body
test "$(upload -F 'includedSheetNames=A' -F 'includedSheetNames=B')" = 200
jq -e '.count==3 and .rows[0].reason=="DUPLICATE_MEASUREMENT_REVIEW" and .rows[2].reason=="DUPLICATE_MEASUREMENT_REVIEW" and ([.rows[].previewQuantity]|all(.==null))' /tmp/2a-api-body
test "$(curl -sS -o /tmp/2a-api-body -w '%{http_code}' -H "$auth" -F "excelFile=@$file;filename=bad.xls" "$sheets")" = 400
echo "WORKBOOK UPLOAD PREVIEW PASS"
# Deliberately invalidate a synthetic master via CI administrator, not through the API.
docker exec "$2" psql -U postgres -d candidate_test -v ON_ERROR_STOP=1 -c "UPDATE material_master SET is_active=false WHERE material_id=2"
test "$(request -H "$auth" -d "$fixture")" = 503
jq -e '.code=="MASTER_NOT_READY"' /tmp/2a-api-body
test "$(request -d "$fixture")" = 401
echo "CANDIDATE API ISOLATED READ-ONLY SMOKE PASS"
