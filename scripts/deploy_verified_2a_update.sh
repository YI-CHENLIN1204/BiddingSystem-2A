#!/usr/bin/env bash
# Upgrade only the existing 2A split deployment. No database migration and no port 9974 changes.
set -euo pipefail
set +x
rev=b16729babcdf5ead900ebe92fa17ffcebacfc241
tag=${rev:0:7}
old="$HOME/2a-split/docker.TB9gyL"
oldtag=020a40c
stage_project=2a-unit-stage
test -f "$old/deploy/docker/compose.yaml"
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
cleanup() {
    status=$?
    trap - EXIT
    set +e
    if [ "$cutover" = 1 ] && [ "$ok" = 0 ]; then
        echo "Cutover failed; restoring old 2A images."
        TWO_A_API_TAG="$oldtag" TWO_A_WEB_TAG="$oldtag" TWO_A_BIND=0.0.0.0 TWO_A_PORT=9973 docker compose -p 2a-split -f "$old/deploy/docker/compose.yaml" up -d --no-build
        if [ $? -eq 0 ]; then echo "Rollback containers requested; verify original endpoint."; else echo "ROLLBACK FAILED: use old release directory."; fi
    fi
    TWO_A_BIND=127.0.0.1 TWO_A_PORT=19973 docker compose -p "$stage_project" -f "$compose" down || echo "Stage cleanup requires inspection."
    exit "$status"
}
trap cleanup EXIT
echo "Staging pinned release $rev on loopback."
docker compose -p "$stage_project" -f "$compose" up -d --build
bash "$dir/scripts/smoke-docker-split.sh" http://127.0.0.1:19973 "$TWO_A_PUBLIC_HOST"
curl -fsS --max-time 30 http://127.0.0.1:19973/api/projects >/dev/null
cid=$(docker compose -p "$stage_project" -f "$compose" ps -q backend)
docker inspect "$cid" | python3 -c 'import json,sys; c=json.load(sys.stdin)[0]; h=c["HostConfig"]; n=c["NetworkSettings"]; assert c["State"]["Running"]; assert h["NetworkMode"] not in ("host","none"); assert not h["PublishAllPorts"]; assert not any((h["PortBindings"] or {}).values()); assert not any((n["Ports"] or {}).values())'
docker compose -p "$stage_project" -f "$compose" exec -T backend sh -ec 'test ! -e /app/wwwroot/index.html'
echo "STAGING PASS"
export TWO_A_BIND=0.0.0.0 TWO_A_PORT=9973
cutover=1
docker compose -p 2a-split -f "$compose" up -d --no-build
bash "$dir/scripts/smoke-docker-split.sh" http://127.0.0.1:9973 "$TWO_A_PUBLIC_HOST"
curl -fsS --max-time 30 http://127.0.0.1:9973/api/projects >/dev/null
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:$tag"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:$tag"
ok=1
echo "2A UPGRADE PASS $rev"
printf 'RELEASE_DIRECTORY=%s\n' "$dir"
echo "Database untouched. Port 9974 untouched."
