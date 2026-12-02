-- Research candidate only; apply before new binaries, backup and review schema.
BEGIN;
ALTER TABLE public.final_bid_item ADD COLUMN IF NOT EXISTS source_evidence_json text;
ALTER TABLE public.analysis_bid_item ADD COLUMN IF NOT EXISTS source_evidence_json text;
DO $$
BEGIN
 IF (SELECT count(*) FROM information_schema.columns WHERE table_schema='public'
     AND table_name IN ('final_bid_item','analysis_bid_item') AND column_name='source_evidence_json'
     AND data_type='text' AND is_nullable='YES') <> 2 THEN
   RAISE EXCEPTION 'source_evidence_json must be nullable text on both tables';
 END IF;
END $$;
COMMIT;
-- Roll back app first, retain evidence columns/data. Existing rows remain NULL (unknown).
