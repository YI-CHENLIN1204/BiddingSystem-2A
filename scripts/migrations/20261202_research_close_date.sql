-- Research candidate ONLY. Apply in isolated environment first.
-- Existing rows remain NULL; no guessed backfill, no destructive rollback.
BEGIN;
ALTER TABLE public.project_master ADD COLUMN IF NOT EXISTS close_date date;
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public'
        AND table_name='project_master' AND column_name='close_date' AND data_type='date') THEN
        RAISE EXCEPTION 'close_date must be date';
    END IF;
END $$;
COMMIT;
-- Rollback application first; retain the nullable column and any verified dates.
