-- Candidate data migration. Review and back up before applying to an authorized DB.
-- Do NOT run the older 20261009 seed: it used factor 1 for t.
-- Atomic, idempotent, no UPDATE to material masters, tender rows or historical quantities.
BEGIN;
LOCK TABLE public.unit_category, public.unit_master IN SHARE ROW EXCLUSIVE MODE;
DO $migration$
DECLARE
    kg public.unit_master%ROWTYPE;
    tonne public.unit_master%ROWTYPE;
    category_enabled boolean;
BEGIN
    IF (SELECT count(*) FROM public.unit_master WHERE lower(btrim(unit_name)) = 'kg') <> 1 THEN
        RAISE EXCEPTION 'Expected exactly one kg master';
    END IF;
    SELECT * INTO STRICT kg FROM public.unit_master WHERE lower(btrim(unit_name)) = 'kg';
    IF NOT kg.is_active OR NOT kg.is_base_unit OR kg.to_base_factor IS DISTINCT FROM 1::numeric THEN
        RAISE EXCEPTION 'kg must be active base with factor 1';
    END IF;
    SELECT is_active INTO STRICT category_enabled FROM public.unit_category WHERE unit_category_id = kg.unit_category_id;
    IF category_enabled IS DISTINCT FROM true THEN RAISE EXCEPTION 'kg category inactive'; END IF;
    IF EXISTS (SELECT 1 FROM public.unit_master WHERE unit_category_id = kg.unit_category_id
               AND lower(btrim(unit_name)) NOT IN ('kg','t')) THEN
        RAISE EXCEPTION 'Other mass unit present: review category rather than changing conversion globally';
    END IF;
    IF EXISTS (SELECT 1 FROM public.unit_master WHERE lower(btrim(unit_name)) IN ('噸','公噸','tonne','ｔ','Ｔ')) THEN
        RAISE EXCEPTION 'Existing tonne alias: review explicit configuration';
    END IF;
    IF (SELECT count(*) FROM public.unit_master WHERE lower(btrim(unit_name)) = 't') > 1 THEN
        RAISE EXCEPTION 'Multiple t units';
    END IF;
    SELECT * INTO tonne FROM public.unit_master WHERE lower(btrim(unit_name)) = 't';
    IF FOUND THEN
        IF tonne.unit_category_id <> kg.unit_category_id OR NOT tonne.is_active OR tonne.is_base_unit
            OR tonne.to_base_factor IS DISTINCT FROM 1000::numeric THEN
            RAISE EXCEPTION 'Existing t conflicts with metric tonne; manual review required';
        END IF;
    ELSE
        INSERT INTO public.unit_master(unit_name,unit_category_id,to_base_factor,is_base_unit,is_active,sort_order)
        VALUES ('t',kg.unit_category_id,1000,false,true,kg.sort_order+1);
    END IF;
    UPDATE public.unit_category SET allow_conversion = true WHERE unit_category_id = kg.unit_category_id;
END
$migration$;
COMMIT;
