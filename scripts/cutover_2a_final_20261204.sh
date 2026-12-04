#!/usr/bin/env bash
# D159: switch only 2A after successful stage; reuse staged images, rollback on failed checks.
set -euo pipefail
set +x
dir="${1:?provide successful stage release directory}"
rev=5d7e61ddf642c4f305c2cfd1cc071da5113fc16b
oldtag=a73d6ff
tag=${rev:0:7}
base=http://127.0.0.1:9973
compose="$dir/deploy/docker/compose.yaml"
test -f "$compose"
test -f "$dir/scripts/smoke-docker-split.sh"
for s in backend frontend; do
  test "$(docker inspect -f '{{index .Config.Labels "com.docker.compose.project"}}' "2a-split-$s-1")" = 2a-split
done
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:$oldtag"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:$oldtag"
docker image inspect "2a-api:$oldtag" "2a-web:$oldtag" "2a-api:$tag" "2a-web:$tag" >/dev/null
oldcompose="$(docker inspect -f '{{index .Config.Labels "com.docker.compose.project.config_files"}}' 2a-split-backend-1)"
test -f "$oldcompose"
test "$oldcompose" = "$(docker inspect -f '{{index .Config.Labels "com.docker.compose.project.config_files"}}' 2a-split-frontend-1)"
test -z "$(docker ps -a --filter label=com.docker.compose.project=2a-final-stage -q)"
export ConnectionStrings__DefaultConnection="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^ConnectionStrings__DefaultConnection=//p')"
export TWO_A_PUBLIC_HOST="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^Standalone__PublicHost=//p')"
test -n "$ConnectionStrings__DefaultConnection"
test -n "$TWO_A_PUBLIC_HOST"
export TWO_A_BIND=0.0.0.0 TWO_A_PORT=9973 TWO_A_API_TAG="$tag" TWO_A_WEB_TAG="$tag"
probe() {
 curl -fsS --max-time 60 "$base/api/projects" | python3 -c 'import json,sys; r=json.load(sys.stdin); print(len(r["items"]))'
 curl -fsS --max-time 60 "$base/api/major-category-price/readiness" | python3 -c 'import json,sys; r=json.load(sys.stdin); print(r["availableProjectCount"],r["minimumSampleCount"],r["status"])'
}
before=$(probe)
printf 'BASELINE: %s\n' "$before"
rollback() {
 rc=$?
 trap - EXIT
 set +e
 echo "Cutover check failed; restoring previous 2A images."
 TWO_A_API_TAG="$oldtag" TWO_A_WEB_TAG="$oldtag" docker compose -p 2a-split -f "$oldcompose" up -d --no-build --pull never
 if [ "$?" = 0 ] && bash "$dir/scripts/smoke-docker-split.sh" "$base" "$TWO_A_PUBLIC_HOST" && [ "$(probe)" = "$before" ]; then
   echo "ROLLBACK SMOKE PASS"
 else
   echo "ROLLBACK NOT VERIFIED; inspect 2a-split containers."
 fi
 exit "$rc"
}
trap rollback EXIT
docker compose -p 2a-split -f "$compose" up -d --no-build --pull never
bash "$dir/scripts/smoke-docker-split.sh" "$base" "$TWO_A_PUBLIC_HOST"
after=$(probe)
printf 'CANDIDATE: %s\n' "$after"
test "$before" = "$after"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:$tag"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:$tag"
docker inspect 2a-split-backend-1 | python3 -c 'import json,sys; c=json.load(sys.stdin)[0]; h=c["HostConfig"]; assert c["State"]["Running"]; assert not h["PublishAllPorts"]; assert not any((h["PortBindings"] or {}).values())'
trap - EXIT
echo "D159 CUTOVER PASS $rev"
printf 'PREVIOUS_COMPOSE=%s\n' "$oldcompose"
echo "No migration, seed or business data write requested; port 9974 untouched."
