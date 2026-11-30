#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 2 || ! "$1" =~ ^(frontend|api)$ ]]; then
    echo 'Usage: publish-split.sh frontend|api OUTPUT_DIRECTORY' >&2
    exit 2
fi

root="$(cd "$(dirname "$0")/.." && pwd)"
out="$(realpath -m "$2")"
# mkdir without -p prevents reuse or accidental mixing of release directories.
mkdir "$out"

case "$1" in
    frontend)
        cd "$root/frontend"
        npm ci
        VITE_API_BASE_URL=/api npm run build -- --outDir "$out"
        test -s "$out/index.html"
        ;;
    api)
        cd "$root"
        dotnet publish "崴正/崴正.csproj" -c Release -o "$out" /p:UseAppHost=false
        test -s "$out/崴正.dll"
        test ! -e "$out/wwwroot"
        ;;
esac

git -C "$root" rev-parse HEAD > "$out/RELEASE_COMMIT"
