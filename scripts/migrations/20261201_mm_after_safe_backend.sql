-- Apply only AFTER backend with interior whitespace rejection is verified deployed.
-- Old backend removes spaces, e.g. M M2 -> mm2. Do not run with 020a40c.
BEGIN;
SET LOCAL lock_timeout='5s';
LOCK TABLE public.unit_category, public.unit_master IN SHARE ROW EXCLUSIVE MODE;
DO $mm$
DECLARE
    item record;
    base_row public.unit_master%ROWTYPE;
    old_row public.unit_master%ROWTYPE;
BEGIN
    FOR item IN SELECT * FROM (VALUES ('m','mm',0.001::numeric),('m2','mm2',0.000001::numeric),('m3','mm3',0.000000001::numeric)) v(base,name,factor) LOOP
        SELECT * INTO STRICT base_row FROM public.unit_master WHERE unit_name=item.base;
        IF NOT base_row.is_active OR NOT base_row.is_base_unit OR base_row.to_base_factor IS DISTINCT FROM 1::numeric
            OR NOT EXISTS(SELECT 1 FROM public.unit_category WHERE unit_category_id=base_row.unit_category_id AND is_active AND allow_conversion)
        THEN RAISE EXCEPTION 'Invalid base %',item.base; END IF;
        IF (SELECT count(*) FROM public.unit_master WHERE lower(btrim(unit_name))=item.name)>1 THEN RAISE EXCEPTION 'Duplicate %',item.name; END IF;
        SELECT * INTO old_row FROM public.unit_master WHERE lower(btrim(unit_name))=item.name;
        IF FOUND THEN
            IF NOT old_row.is_active OR old_row.is_base_unit OR old_row.unit_category_id<>base_row.unit_category_id OR old_row.to_base_factor IS DISTINCT FROM item.factor THEN
                RAISE EXCEPTION 'Conflicting %',item.name;
            END IF;
        ELSE
            INSERT INTO public.unit_master(unit_name,unit_category_id,to_base_factor,is_base_unit,is_active,sort_order)
            VALUES(item.name,base_row.unit_category_id,item.factor,false,true,100);
        END IF;
    END LOOP;
END
$mm$;
COMMIT;
