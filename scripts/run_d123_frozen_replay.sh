#!/usr/bin/env bash
set -euo pipefail
set +x
rev=da886ebcda85a1ad87e1381303bae28824bd5f64
if [ "$#" != 1 ]; then echo "Usage: bash script /absolute/path/to/frozen-input.json"; exit 2; fi
input=$(realpath "$1")
test -f "$input"
python3 - "$input" <<'PY'
import json,sys,hashlib
from pathlib import Path
if hashlib.sha256(Path(sys.argv[1]).read_bytes()).hexdigest() != '59d458c06502e90c0246ec3a9e298d846992d106059a2fafb2d9c8d2d61a39ab':
    raise SystemExit('Frozen input SHA256 mismatch')
print('Frozen input SHA256 PASS')
with open(sys.argv[1],encoding='utf-8-sig') as f: data=json.load(f)
rows=data.get('Rows',data.get('rows'))
if not isinstance(rows,list) or len(rows)!=10206:
    raise SystemExit('Expected the original 10206-row frozen input')
print('Frozen input row count: 10206')
PY
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:a73d6ff"
export ConnectionStrings__DefaultConnection="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^ConnectionStrings__DefaultConnection=//p')"
test -n "$ConnectionStrings__DefaultConnection"
umask 077
dir=$(mktemp -d)
out=$(mktemp -d "$HOME/2a-frozen-result.XXXXXX")
trap 'unset ConnectionStrings__DefaultConnection; rm -rf "$dir"' EXIT
curl -fsSL "https://codeload.github.com/YI-CHENLIN1204/BiddingSystem-2A/tar.gz/$rev" -o "$dir/source.tar.gz"
tar -xzf "$dir/source.tar.gz" --strip-components=1 -C "$dir"
rm "$dir/source.tar.gz"
test -r "$dir/tests/WorkbookParserTests/WorkbookParserTests.csproj"
echo "Host project path PASS"
# Default SDK container user matches the previously successful D115 runner.
# The private output directory is mode 0700; only its owner may traverse it.
docker run --rm -e ConnectionStrings__DefaultConnection -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -v "$dir:/src" -v "$input:/private/input.json:ro" -v "$out:/private/out" -w /src mcr.microsoft.com/dotnet/sdk:10.0 sh -ec '
    test -r /src/tests/WorkbookParserTests/WorkbookParserTests.csproj || { echo "Container project path FAIL"; exit 3; }
    test -r /private/input.json || { echo "Container input path FAIL"; exit 4; }
    test -w /private/out || { echo "Container output path FAIL"; exit 5; }
    echo "Container project/input/output paths PASS"
    dotnet run --project /src/tests/WorkbookParserTests/WorkbookParserTests.csproj -c Release -- --frozen-identity-replay /private/input.json /private/out/result.json
    chmod 644 /private/out/result.json
'
test -r "$out/result.json"
python3 - "$out/result.json" <<'PY'
import json,sys
with open(sys.argv[1],encoding='utf-8') as f: data=json.load(f)
s=data['Summary']; rows=data['Rows']
assert len(rows)==10206 and s['InputSha256']=='59d458c06502e90c0246ec3a9e298d846992d106059a2fafb2d9c8d2d61a39ab'
assert all(r['D122']==r['D117'] for r in rows if r['D117']['MaterialId'] is not None)
new=[r for r in rows if r['D117']['MaterialId'] is None and r['D122']['MaterialId'] is not None]
assert all(r['D122']['IdentityOnly'] and r['D122']['Code']=='QUANTITY_REVIEW_REQUIRED' for r in new)
print('D123 INCREMENTAL:',json.dumps({'NewCandidates':len(new),'Positive':sum(r['Label']=='P' for r in new),'Negative':sum(r['Label']=='N' for r in new),'Unknown':sum(r['Label']=='U' for r in new),'OutsideReview':sum(r['Label']=='OutsideReview' for r in new),'StructuralPositive':sum(r['Label']=='P' and r['Scope']=='exact_structural' for r in new),'PriorMatchesPreserved':True}))
PY
echo "D123 REPLAY COMPLETE; private output retained locally: $out"
