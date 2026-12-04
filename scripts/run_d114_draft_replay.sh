#!/usr/bin/env bash
set -euo pipefail
set +x
rev=cda0b36193888701731244b72823a04bdd10d733
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:a73d6ff"
export ConnectionStrings__DefaultConnection="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^ConnectionStrings__DefaultConnection=//p')"
test -n "$ConnectionStrings__DefaultConnection"
dir=$(mktemp -d)
trap 'unset ConnectionStrings__DefaultConnection; rm -rf "$dir"' EXIT
curl -fsSL "https://codeload.github.com/YI-CHENLIN1204/BiddingSystem-2A/tar.gz/$rev" -o "$dir/source.tar.gz"
tar -xzf "$dir/source.tar.gz" --strip-components=1 -C "$dir"
rm "$dir/source.tar.gz"
docker run --rm -e ConnectionStrings__DefaultConnection -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -v "$dir:/src" -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet run --project tests/WorkbookParserTests/WorkbookParserTests.csproj -c Release -- --d114-draft-replay 337
echo "D115 REPLAY COMPLETE"
