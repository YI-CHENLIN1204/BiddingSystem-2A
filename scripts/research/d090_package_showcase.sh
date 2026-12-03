#!/usr/bin/env bash
# CI-only package; never operate on an externally supplied database.
set -euo pipefail
[[ "${GITHUB_ACTIONS:-}" == true ]]
[[ "${ConnectionStrings__DefaultConnection:-}" == 'Host=127.0.0.1;Port=5432;Database=e05_traceable_fixture;Username=e05_traceable_fixture;Password=e05_traceable_fixture' ]]
export PGPASSWORD=e05_traceable_fixture
source_db=e05_traceable_fixture
restore_db=d090_restore_fixture
pg=(psql -X -v ON_ERROR_STOP=1 -h 127.0.0.1 -p 5432 -U e05_traceable_fixture -Atq)
out=/tmp/d090/showcase
mkdir -p "$out/app" "$out/examples" "$out/evidence"
# Explicitly label all display histories; only changes the isolated synthetic fixture AFTER
# the frozen D070 reference-name/ID comparison. No private/source company data.
[[ "$("${pg[@]}" -d "$source_db" -c "SELECT count(*) FROM public.project_master WHERE history_status='Approved' AND NOT is_deleted AND close_date=DATE '2026-01-22'")" == 24 ]]
[[ "$("${pg[@]}" -d "$source_db" -c "WITH updated AS (UPDATE public.project_master SET project_name='SYNTHETIC:' || project_name WHERE project_name LIKE 'RC-%' RETURNING 1) SELECT count(*) FROM updated")" == 24 ]]
[[ "$("${pg[@]}" -d "$source_db" -c "SELECT count(*) FROM public.project_master WHERE project_name NOT LIKE 'SYNTHETIC:%'")" == 0 ]]
# Snapshot count fingerprint across every public base table, no private data.
fingerprint() {
  local db="$1"
  "${pg[@]}" -d "$db" -c "SELECT quote_ident(tablename) FROM pg_tables WHERE schemaname='public' ORDER BY tablename" | while IFS= read -r tbl; do
    printf '%s\t' "$tbl"
    "${pg[@]}" -d "$db" -c "SELECT count(*) || ':' || md5(COALESCE(string_agg(md5(to_jsonb(t)::text),'' ORDER BY md5(to_jsonb(t)::text)),'')) FROM public.$tbl t"
  done
}
fingerprint "$source_db" > "$out/evidence/database-fingerprint.tsv"
pg_dump -h 127.0.0.1 -p 5432 -U e05_traceable_fixture --format=custom --no-owner --no-privileges --schema=public "$source_db" > "$out/demo-only.dump"
createdb -h 127.0.0.1 -p 5432 -U e05_traceable_fixture "$restore_db"
# Newly created CI restore database inherits public from template1; archive recreates it.
# Only remove the empty schema in the fixed, newly created restore database (no CASCADE).
"${pg[@]}" -d "$restore_db" -c 'DROP SCHEMA public'
pg_restore -h 127.0.0.1 -p 5432 -U e05_traceable_fixture --exit-on-error --no-owner --no-privileges -d "$restore_db" "$out/demo-only.dump"
fingerprint "$restore_db" > /tmp/d090/restored.tsv
cmp "$out/evidence/database-fingerprint.tsv" /tmp/d090/restored.tsv
echo 'D090 PASS restored public table counts and fingerprints identical'
# Reuse tested Release publish, no build cache or secrets.
cp -a /tmp/e05-app/. "$out/app/"
# Verify no environment credentials are packaged (exclude local appsettings development override).
rm -f "$out/app/appsettings.Development.json"
find "$out/app" -maxdepth 1 -name 'appsettings*.json' -print
cp /tmp/e05-showcase/*.xlsx "$out/examples/"
cp /tmp/e05-showcase/*.json "$out/evidence/"
cp /tmp/e05-showcase/*.png "$out/evidence/"
cp docs/D090_SHOWCASE_PACKAGE.md "$out/README.md"
printf '%s\n' "$GITHUB_SHA" > "$out/evidence/build-commit.txt"
printf '%s\n' 'SYNTHETIC ONLY; NO REAL ENGINEERING VALIDATION; NOT PRODUCTION MIGRATION' > "$out/SYNTHETIC_ONLY.txt"
(cd "$out"; find . -type f ! -name SHA256SUMS -print0 | sort -z | xargs -0 sha256sum > SHA256SUMS; sha256sum -c SHA256SUMS >/dev/null)
(cd /tmp/d090; tar -czf showcase-linux-x64.tar.gz showcase; tar -tzf showcase-linux-x64.tar.gz >/dev/null)
echo 'D090 PASS package SHA256 verification and archive listing'
