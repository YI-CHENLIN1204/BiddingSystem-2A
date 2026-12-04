#!/usr/bin/env bash
set -euo pipefail
set +x
rev=80b941d79b3e8dc20af2458620d8edc65386ebd6
if [ "$#" != 1 ]; then echo "Usage: bash script /absolute/path/to/frozen-input.json"; exit 2; fi
input=$(realpath "$1")
test -f "$input"
python3 - "$input" <<'PY'
import json,sys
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
echo "D118 REPLAY COMPLETE; private output retained locally: $out"
