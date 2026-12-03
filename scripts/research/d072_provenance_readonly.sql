-- D072 aggregate-only provenance audit; no data changes, no individual names, hashes, prices or row contents returned.
-- Cohort names are public synthetic generator markers, not proof of real-world origin.
BEGIN TRANSACTION ISOLATION LEVEL REPEATABLE READ READ ONLY;
WITH p AS (
 SELECT project_id,start_date,imported_at,history_approved_at,source_file_hash,
 CASE WHEN source_file_name ILIKE '%SYNTHETIC_V2%' THEN 'SYNTHETIC_V2'
 WHEN source_file_name ILIKE '%FACTORY_20261122%' THEN 'FACTORY_20261122'
 ELSE 'OTHER_OR_UNKNOWN' END cohort
 FROM public.project_master WHERE NOT is_deleted
), b AS (
 SELECT p.cohort,count(*) AS bid_rows,
 count(*) FILTER (WHERE (p.cohort='SYNTHETIC_V2' AND b.source_file_name ILIKE '%SYNTHETIC_V2%')
 OR (p.cohort='FACTORY_20261122' AND b.source_file_name ILIKE '%FACTORY_20261122%')) AS matched_source,
 count(*) FILTER (WHERE b.sheet_name IS NULL OR b.row_number IS NULL) AS missing_row_locator
 FROM p JOIN public.final_bid_item b ON b.project_master_id=p.project_id GROUP BY p.cohort
), h AS (
 SELECT p.cohort,count(*) AS transactions,
 count(*) FILTER (WHERE NOT h.is_deleted AND h.is_outlier) AS flagged,
 count(*) FILTER (WHERE f.final_bid_item_id IS NULL OR f.project_master_id<>h.project_master_id) AS broken_fk,
 count(DISTINCT h.final_bid_item_id) AS distinct_linked_rows
 FROM p JOIN public.historical_transaction h ON h.project_master_id=p.project_id
 LEFT JOIN public.final_bid_item f ON f.final_bid_item_id=h.final_bid_item_id GROUP BY p.cohort
), s AS (
 SELECT cohort,count(*) AS projects,count(DISTINCT source_file_hash) AS distinct_hash_count,
 count(*) FILTER (WHERE imported_at IS NULL) AS missing_import,
 count(*) FILTER (WHERE (imported_at AT TIME ZONE 'Asia/Taipei')::date <= start_date) AS imported_by_start,
 count(*) FILTER (WHERE (history_approved_at AT TIME ZONE 'Asia/Taipei')::date <= start_date) AS approved_by_start
 FROM p GROUP BY cohort
)
SELECT s.*,b.bid_rows,b.matched_source,b.missing_row_locator,h.transactions,h.flagged,h.broken_fk,h.distinct_linked_rows
FROM s LEFT JOIN b USING(cohort) LEFT JOIN h USING(cohort) ORDER BY cohort;
ROLLBACK;
