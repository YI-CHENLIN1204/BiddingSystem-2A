#!/usr/bin/env bash
# D158: stage the pinned final candidate only. No production cutover or migration.
set -euo pipefail
set +x
rev=5d7e61ddf642c4f305c2cfd1cc071da5113fc16b
oldtag=a73d6ff
tag=${rev:0:7}
stage=2a-final-stage
base=http://127.0.0.1:9973
stagebase=http://127.0.0.1:19973
for s in backend frontend; do
  test "$(docker inspect -f '{{index .Config.Labels "com.docker.compose.project"}}' "2a-split-$s-1")" = 2a-split
done
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:$oldtag"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:$oldtag"
test -z "$(docker ps -a --filter label=com.docker.compose.project=$stage -q)"
export ConnectionStrings__DefaultConnection="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^ConnectionStrings__DefaultConnection=//p')"
export TWO_A_PUBLIC_HOST="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' 2a-split-backend-1 | sed -n 's/^Standalone__PublicHost=//p')"
test -n "$ConnectionStrings__DefaultConnection"
test -n "$TWO_A_PUBLIC_HOST"
export TWO_A_API_TAG="$tag" TWO_A_WEB_TAG="$tag" TWO_A_BIND=127.0.0.1 TWO_A_PORT=19973
dir=$(mktemp -d "$HOME/2a-split/final.XXXXXX")
curl -fsSL "https://codeload.github.com/YI-CHENLIN1204/BiddingSystem-2A/tar.gz/$rev" -o "$dir/source.tar.gz"
tar -xzf "$dir/source.tar.gz" --strip-components=1 -C "$dir"
rm "$dir/source.tar.gz"
compose="$dir/deploy/docker/compose.yaml"
probe() {
  curl -fsS --max-time 60 "$1/api/projects" | python3 -c 'import json,sys; r=json.load(sys.stdin); assert isinstance(r["items"],list); print(len(r["items"]))'
  curl -fsS --max-time 60 "$1/api/major-category-price/readiness" | python3 -c 'import json,sys; r=json.load(sys.stdin); print(r["availableProjectCount"],r["minimumSampleCount"],r["status"])'
}
before=$(probe "$base")
echo "BASELINE: $before"
cleanup() {
  rc=$?
  trap - EXIT
  docker compose -p "$stage" -f "$compose" down || rc=1
  exit "$rc"
}
trap cleanup EXIT
docker compose -p "$stage" -f "$compose" up -d --build
bash "$dir/scripts/smoke-docker-split.sh" "$stagebase" "$TWO_A_PUBLIC_HOST"
cid=$(docker compose -p "$stage" -f "$compose" ps -q backend)
docker inspect "$cid" | python3 -c 'import json,sys; c=json.load(sys.stdin)[0]; h=c["HostConfig"]; assert c["State"]["Running"]; assert not h["PublishAllPorts"]; assert not any((h["PortBindings"] or {}).values())'
after=$(probe "$stagebase")
echo "CANDIDATE: $after"
test "$before" = "$after"
test "$(probe "$base")" = "$before"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-backend-1)" = "2a-api:$oldtag"
test "$(docker inspect -f '{{.Config.Image}}' 2a-split-frontend-1)" = "2a-web:$oldtag"
docker compose -p "$stage" -f "$compose" down
trap - EXIT
echo "D158 STAGE PASS $rev"
printf 'RELEASE_DIRECTORY=%s\n' "$dir"
echo "Production unchanged; no migration, seed, or business data write requested."
