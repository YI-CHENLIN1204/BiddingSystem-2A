#!/usr/bin/env bash
# D126: local-only candidate API comparison; never cut over production.
set -euo pipefail
set +x
umask 077
rev=046e0754a421804759b9194bf4e176f6c6dd95a9
stage=2a-d126-review-stage
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:a73d6ff"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:a73d6ff"
test -z "$(docker ps -a --filter label=com.docker.compose.project=$stage -q)"
export ConnectionStrings__DefaultConnection="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^ConnectionStrings__DefaultConnection=//p')"
export TWO_A_PUBLIC_HOST="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^Standalone__PublicHost=//p')"
test -n "$ConnectionStrings__DefaultConnection"
test -n "$TWO_A_PUBLIC_HOST"
# Do not overwrite an existing startup option. Npgsql sends Options to PostgreSQL.
if printf '%s' "$ConnectionStrings__DefaultConnection" | grep -Eiq '(^|;)[[:space:]]*options[[:space:]]*='; then
    echo "Existing connection Options require inspection; aborting."; exit 2
fi
export ConnectionStrings__DefaultConnection="${ConnectionStrings__DefaultConnection%;};Options=-c default_transaction_read_only=on"
export TWO_A_API_TAG=d126-046e075 TWO_A_WEB_TAG=d126-046e075 TWO_A_BIND=127.0.0.1 TWO_A_PORT=19973
dir=$(mktemp -d)
compose="$dir/deploy/docker/compose.yaml"
started=0
cleanup() {
    status=$?
    trap - EXIT
    set +e
    if [ "$started" = 1 ]; then
        docker compose -p "$stage" -f "$compose" down || status=1
    fi
    unset ConnectionStrings__DefaultConnection
    rm -rf "$dir"
    exit "$status"
}
trap cleanup EXIT
endpoint='/api/Estimation/mapping-items?projectId=337&status=All&page=1&pageSize=200'
get() { curl -fsS --max-time 120 -H 'X-2A-Request: 1' "$1$endpoint" -o "$2"; }
get http://127.0.0.1:9973 "$dir/before.json"
python3 - "$dir/before.json" <<'PY'
import json,sys
d=json.load(open(sys.argv[1]))
assert d['totalCount']==161 and len(d['items'])==161
assert all(r['projectId']==337 and r['projectName'].startswith('TEST') and r['mappingStatus']=='Pending' and r['materialId'] is None and not r['isIgnored'] for r in d['items'])
print('Original synthetic draft: 161 Pending, 0 mapped')
PY
curl -fsSL "https://codeload.github.com/YI-CHENLIN1204/BiddingSystem-2A/tar.gz/$rev" -o "$dir/source.tar.gz"
tar -xzf "$dir/source.tar.gz" --strip-components=1 -C "$dir"
rm "$dir/source.tar.gz"
started=1
docker compose -p "$stage" -f "$compose" up -d --build
for i in $(seq 1 60); do
    if curl -fsS --max-time 5 http://127.0.0.1:19973/health/live >/dev/null 2>&1; then break; fi
    sleep 2
done
curl -fsS --max-time 10 http://127.0.0.1:19973/health/live >/dev/null
get http://127.0.0.1:19973 "$dir/candidate.json"
get http://127.0.0.1:9973 "$dir/after.json"
python3 - "$dir/before.json" "$dir/candidate.json" "$dir/after.json" <<'PY'
import json,sys
def read(p):
    d=json.load(open(p))
    assert d['totalCount']==161 and len(d['items'])==161
    rows={r['finalBidItemId']:r for r in d['items']}
    assert len(rows)==161
    return rows
old,new,after=map(read,sys.argv[1:])
assert old.keys()==new.keys()==after.keys()
fields=('projectId','mappingStatus','materialId','isIgnored','matchedKeyword','mappingIssueCode','qty','unit','unitPrice','amount','majorCategoryOverride','contributesStructuralPrice','contributesQuantityHistory','quantityHistoryCategory','reviewCandidateMaterialId','updatedAt')
for k in old:
    for f in fields:
        assert old[k][f]==new[k][f]==after[k][f], ('changed field',f)
    assert not new[k]['contributesQuantityHistory']
    assert 'coreIdentityReview' in new[k]
expected={}
for k,r in new.items():
    name=r['itemName']; spec=r['spec'] or ''
    if name.startswith('竹節鋼筋材料 ') and spec=='SD420 D19/D22': expected[k]=2
    if name.startswith('預拌混凝土 ') and spec.lower()=='3500psi': expected[k]=1
actual={k:r['coreIdentityReview']['materialId'] for k,r in new.items() if r['coreIdentityReview'] is not None}
print('D126 API:',json.dumps({'Rows':len(new),'Expected':len(expected),'Candidates':len(actual),'Correct':sum(actual.get(k)==v for k,v in expected.items()),'Unexpected':len(actual.keys()-expected.keys()),'Pending':sum(r['mappingStatus']=='Pending' for r in new.values()),'QuantityHistoryCandidates':sum(r['contributesQuantityHistory'] for r in new.values()),'BaselineFieldsUnchanged':True}))
assert len(expected)==20 and actual==expected
assert all(new[k]['coreIdentityReview']['scope']=='MATERIAL_SCOPE_UNCONFIRMED' for k in actual)
print('D126 API REVIEW PASS')
PY
docker compose -p "$stage" -f "$compose" down
started=0
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:a73d6ff"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:a73d6ff"
echo "D126 COMPLETE; production unchanged; no cutover"
