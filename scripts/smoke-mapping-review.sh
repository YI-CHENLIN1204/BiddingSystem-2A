#!/usr/bin/env bash
set -euo pipefail
cd "$1"
export Standalone__Enabled=true Standalone__Port=19973 ASPNETCORE_ENVIRONMENT=Production
# CI-only verifier for a newly generated random credential; never use a fixed production password.
export Standalone__Operator=ci-operator
password="$(openssl rand -hex 24)"
export Standalone__PasswordSalt="$(openssl rand -hex 16)"
export Standalone__PasswordHash="$(openssl kdf -keylen 32 -kdfopt digest:SHA256 -kdfopt "pass:$password" -kdfopt "hexsalt:$Standalone__PasswordSalt" -kdfopt iter:210000 PBKDF2 | tr -d ':\n')"
auth=(-u "$Standalone__Operator:$password")
dotnet 崴正.dll > /tmp/2a-review.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; cat /tmp/2a-review.log' EXIT
base=http://127.0.0.1:19973
for i in $(seq 1 40); do
  if curl -fsS "$base/health/live" >/dev/null 2>&1; then break; fi
  sleep 1
done
curl -fsS "$base/health/live" | jq -e '.status=="live"'
endpoint="$base/api/Estimation/mapping-items"
draft=$(docker exec "$2" psql -U postgres -d candidate_test -Atc "SELECT project_id FROM project_master WHERE project_name='synthetic review'")
approved=$(docker exec "$2" psql -U postgres -d candidate_test -Atc "SELECT project_id FROM project_master WHERE project_name='synthetic approved'")
before=$(docker exec "$2" psql -U postgres -d candidate_test -Atc "SELECT md5(string_agg(row_to_json(f)::text,',' ORDER BY final_bid_item_id)) FROM final_bid_item f")
curl "${auth[@]}" -fsS "$endpoint?projectId=$draft&status=All&pageSize=200" > /tmp/review-all.json
jq -e '.totalCount==6 and .candidateStatus=="READY" and ([.items[]|select(.itemName=="鋼筋材料費")]|length==2 and all(.candidateSuggestion.duplicateMeasurementReview==true and .candidateSuggestion.materialName=="鋼筋" and .mappingStatus=="Pending" and .materialId==null)) and ([.items[]|select(.itemName=="預拌混凝土")]|all(.candidateSuggestion.materialId==null)) and ([.items[]|select(.itemName=="外牆防水")]|all(.candidateSuggestion.families==["防水工程"])) and ([.items[]|select(.itemName=="鋼柱工程")]|all(.materialName=="鋼筋" and .candidateSuggestion.materialName=="結構鋼骨" and .mappingStatus=="Manual")) and ([.items[]|select(.isIgnored)]|all(.candidateSuggestion==null)) and ([.items[]|select(.candidateSuggestion!=null)]|all(.candidateSuggestion.canPublish==false and (.candidateSuggestion|has("previewQuantity")|not)))' /tmp/review-all.json
# Each duplicate is on a different page. Both still carry the same document-level warning.
for page in $(seq 1 6); do
  curl "${auth[@]}" -fsS "$endpoint?projectId=$draft&status=All&pageSize=1&page=$page" | jq -e 'all(.items[]; if .itemName=="鋼筋材料費" then .candidateSuggestion.duplicateMeasurementReview==true else true end)'
done
curl "${auth[@]}" -fsS "$endpoint?projectId=$approved&status=All" | jq -e '.candidateStatus=="DRAFT_ONLY" and all(.items[]; .candidateSuggestion==null)'
curl "${auth[@]}" -fsS "$endpoint?status=All" | jq -e '.candidateStatus=="SELECT_PROJECT" and all(.items[]; .candidateSuggestion==null)'
after=$(docker exec "$2" psql -U postgres -d candidate_test -Atc "SELECT md5(string_agg(row_to_json(f)::text,',' ORDER BY final_bid_item_id)) FROM final_bid_item f")
test "$before" = "$after"
docker exec "$2" psql -U postgres -d candidate_test -v ON_ERROR_STOP=1 -c "UPDATE material_master SET is_active=false WHERE material_name='鋼筋'"
curl "${auth[@]}" -fsS "$endpoint?projectId=$draft&status=All" | jq -e '.totalCount==6 and .candidateStatus=="MASTER_NOT_READY" and all(.items[]; .candidateSuggestion==null)'
for path in candidate-preview candidate-sheets candidate-workbook; do
  test "$(curl "${auth[@]}" -H "X-2A-Request: 1" -sS -o /dev/null -w '%{http_code}' -X POST "$base/api/research/$path")" = 404
done
echo "EXISTING MAPPING REVIEW CANDIDATE INTEGRATION PASS"
