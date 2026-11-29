#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
out="$(realpath -m "$1")"
if [[ -e "$out" ]]; then echo "Use a new output directory" >&2; exit 1; fi
mkdir -p "$out"
cd "$root/frontend"
npm ci
VITE_API_BASE_URL=/api npm run build
cd "$root"
dotnet publish "崴正/崴正.csproj" -c Release -o "$out" /p:UseAppHost=false
mkdir -p "$out/wwwroot"
cp -a frontend/dist/. "$out/wwwroot/"
test -s "$out/wwwroot/index.html"
test -s "$out/崴正.dll"
git rev-parse HEAD > "$out/RELEASE_COMMIT"
