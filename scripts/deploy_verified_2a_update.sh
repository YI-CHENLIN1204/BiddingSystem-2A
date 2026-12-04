#!/usr/bin/env bash
# Upgrade only the existing 2A split deployment. No database migration and no port 9974 changes.
set -euo pipefail
set +x
rev=a73d6fffdce993fb15e085b4cc528b479e7dab96
tag=${rev:0:7}
old="$HOME/2a-split/docker.TB9gyL"
oldtag=020a40c
stage_project=2a-release-stage
test -f "$old/deploy/docker/compose.yaml"
test -s "$HOME/2a-split/backups/2a-before-upgrade-20261204-014854.dump"
printf '%s  %s\n' '2a1d729e096681837051bb1a6e1ec27598c03ce0de65f1af6a384bd12fbcb371' "$HOME/2a-split/backups/2a-before-upgrade-20261204-014854.dump" | sha256sum -c -
for service in backend frontend; do
    test "$(docker inspect -f '{{index .Config.Labels "com.docker.compose.project"}}' "2a-split-$service-1")" = 2a-split
done
docker image inspect "2a-api:$oldtag" "2a-web:$oldtag" >/dev/null
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:$oldtag"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:$oldtag"
test -z "$(docker ps -a --filter label=com.docker.compose.project=$stage_project -q)"
export ConnectionStrings__DefaultConnection="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^ConnectionStrings__DefaultConnection=//p')"
export TWO_A_PUBLIC_HOST="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^Standalone__PublicHost=//p')"
test -n "$ConnectionStrings__DefaultConnection"
test -n "$TWO_A_PUBLIC_HOST"
export TWO_A_API_TAG="$tag" TWO_A_WEB_TAG="$tag" TWO_A_BIND=127.0.0.1 TWO_A_PORT=19973
dir=$(mktemp -d "$HOME/2a-split/update.XXXXXX")
curl -fsSL "https://codeload.github.com/YI-CHENLIN1204/BiddingSystem-2A/tar.gz/$rev" -o "$dir/source.tar.gz"
tar -xzf "$dir/source.tar.gz" --strip-components=1 -C "$dir"
rm "$dir/source.tar.gz"
compose="$dir/deploy/docker/compose.yaml"
cutover=0
ok=0
staged=0
probe_db() {
    curl -fsS --max-time 60 "$1/api/projects" | python3 -c 'import json,sys; r=json.load(sys.stdin); assert isinstance(r.get("items"),list); print("PROJECT COUNT:",len(r["items"]))'
    curl -fsS --max-time 30 "$1/api/analysis-cases/policy" | python3 -c 'import json,sys; r=json.load(sys.stdin); assert "quantityEstimation" in r and "priceEstimation" in r; print("ANALYSIS POLICY PASS")'
}
probe_db http://127.0.0.1:9973
cleanup() {
    status=$?
    trap - EXIT
    set +e
    if [ "$cutover" = 1 ] && [ "$ok" = 0 ]; then
        echo "Cutover failed; restoring old 2A images."
        TWO_A_API_TAG="$oldtag" TWO_A_WEB_TAG="$oldtag" TWO_A_BIND=0.0.0.0 TWO_A_PORT=9973 docker compose -p 2a-split -f "$old/deploy/docker/compose.yaml" up -d --no-build
        if [ $? -eq 0 ]; then echo "Rollback containers requested; verify original endpoint."; else echo "ROLLBACK FAILED: use old release directory."; fi
    fi
    if [ "$staged" = 1 ]; then
        TWO_A_BIND=127.0.0.1 TWO_A_PORT=19973 docker compose -p "$stage_project" -f "$compose" down || echo "Stage cleanup requires inspection."
    fi
    exit "$status"
}
trap cleanup EXIT
echo "Staging pinned release $rev on loopback."
staged=1
docker compose -p "$stage_project" -f "$compose" up -d --build
bash "$dir/scripts/smoke-docker-split.sh" http://127.0.0.1:19973 "$TWO_A_PUBLIC_HOST"
probe_db http://127.0.0.1:19973
cid=$(docker compose -p "$stage_project" -f "$compose" ps -q backend)
docker inspect "$cid" | python3 -c 'import json,sys; c=json.load(sys.stdin)[0]; h=c["HostConfig"]; n=c["NetworkSettings"]; assert c["State"]["Running"]; assert h["NetworkMode"] not in ("host","none"); assert not h["PublishAllPorts"]; assert not any((h["PortBindings"] or {}).values()); assert not any((n["Ports"] or {}).values())'
docker compose -p "$stage_project" -f "$compose" exec -T backend sh -ec 'test ! -e /app/wwwroot/index.html'
echo "STAGING PASS"
docker compose -p "$stage_project" -f "$compose" down
staged=0
export TWO_A_BIND=0.0.0.0 TWO_A_PORT=9973
cutover=1
docker compose -p 2a-split -f "$compose" up -d --no-build
bash "$dir/scripts/smoke-docker-split.sh" http://127.0.0.1:9973 "$TWO_A_PUBLIC_HOST"
probe_db http://127.0.0.1:9973
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:$tag"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:$tag"
ok=1
echo "2A UPGRADE PASS $rev"
printf 'RELEASE_DIRECTORY=%s\n' "$dir"
echo "No migration or database write operation requested by this script. Port 9974 untouched."
