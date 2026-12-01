-- Run after 20261201_metric_tonne.sql. Explicit SI dimensional factors and independent
-- count units only. Existing IDs, material masters and historical amounts remain unchanged.
-- Back up unit tables and inspect referencing records before production; do not rerun old seeds.
BEGIN;
LOCK TABLE public.unit_category, public.unit_master IN SHARE ROW EXCLUSIVE MODE;
DO $migration$
DECLARE
    base_name text;
    base_row public.unit_master%ROWTYPE;
    entry record;
    existing public.unit_master%ROWTYPE;
    label text;
    category_id integer;
BEGIN
    FOR base_name IN SELECT unnest(ARRAY['m','m2','m3']) LOOP
        IF (SELECT count(*) FROM public.unit_master WHERE lower(btrim(unit_name))=base_name) <> 1 THEN
            RAISE EXCEPTION 'Missing or duplicate base unit: %',base_name;
        END IF;
        SELECT * INTO STRICT base_row FROM public.unit_master WHERE lower(btrim(unit_name))=base_name;
        IF NOT base_row.is_active OR NOT base_row.is_base_unit OR base_row.to_base_factor IS DISTINCT FROM 1::numeric
            OR NOT EXISTS(SELECT 1 FROM public.unit_category WHERE unit_category_id=base_row.unit_category_id AND is_active) THEN
            RAISE EXCEPTION 'Invalid base unit: %',base_name;
        END IF;
        IF EXISTS (SELECT 1 FROM public.unit_master WHERE unit_category_id=base_row.unit_category_id AND
            lower(btrim(unit_name)) NOT IN (SELECT v.name FROM (VALUES ('m','m'),('m','cm'),('m2','m2'),('m2','mm2'),('m2','坪'),('m3','m3'),('m3','l')) v(base,name) WHERE v.base=base_name)) THEN
            RAISE EXCEPTION 'Unexpected units in dimension category: %',base_name;
        END IF;
        FOR entry IN SELECT * FROM (VALUES ('m','cm',0.01::numeric),('m2','mm2',0.000001::numeric),
            ('m2','坪',3.3057851240::numeric),('m3','l',0.001::numeric)) v(base,name,factor) WHERE v.base=base_name LOOP
            IF (SELECT count(*) FROM public.unit_master WHERE lower(btrim(unit_name))=entry.name)>1 THEN
                RAISE EXCEPTION 'Duplicate unit: %',entry.name;
            END IF;
            SELECT * INTO existing FROM public.unit_master WHERE lower(btrim(unit_name))=entry.name;
            IF FOUND THEN
                IF existing.unit_category_id<>base_row.unit_category_id OR NOT existing.is_active OR existing.is_base_unit
                    OR existing.to_base_factor IS DISTINCT FROM entry.factor THEN
                    RAISE EXCEPTION 'Conflicting dimensional unit: %',entry.name;
                END IF;
            ELSE
                INSERT INTO public.unit_master(unit_name,unit_category_id,to_base_factor,is_base_unit,is_active,sort_order)
                VALUES(entry.name,base_row.unit_category_id,entry.factor,false,true,base_row.sort_order+1);
            END IF;
        END LOOP;
        UPDATE public.unit_category SET allow_conversion=true WHERE unit_category_id=base_row.unit_category_id;
    END LOOP;

    FOREACH label IN ARRAY ARRAY['支','台','株','套','個','片','位','部','棵','盞','塊','條','戶','具','區','字','間','輛','月','pc','口','面','張','顆','趟','包','件','孔','層','格','次','柱','付','單元','棟','邊','架','窗','批','工','箱','塔','幅'] LOOP
        IF (SELECT count(*) FROM public.unit_master WHERE lower(btrim(unit_name))=label)>1 THEN
            RAISE EXCEPTION 'Duplicate independent unit: %',label;
        END IF;
        SELECT * INTO existing FROM public.unit_master WHERE lower(btrim(unit_name))=label;
        IF FOUND THEN
            IF NOT existing.is_active OR NOT existing.is_base_unit OR existing.to_base_factor IS DISTINCT FROM 1::numeric
                OR NOT EXISTS(SELECT 1 FROM public.unit_category WHERE unit_category_id=existing.unit_category_id AND is_active AND NOT allow_conversion)
                OR EXISTS(SELECT 1 FROM public.unit_master WHERE unit_category_id=existing.unit_category_id AND unit_id<>existing.unit_id) THEN
                RAISE EXCEPTION 'Conflicting count unit: %',label;
            END IF;
        ELSE
            IF EXISTS(SELECT 1 FROM public.unit_category WHERE category_name='2A-unit:'||label) THEN
                RAISE EXCEPTION 'Unexpected existing count category: %',label;
            END IF;
            INSERT INTO public.unit_category(category_name,allow_conversion,is_active,sort_order)
            VALUES('2A-unit:'||label,false,true,1000) RETURNING unit_category_id INTO category_id;
            INSERT INTO public.unit_master(unit_name,unit_category_id,to_base_factor,is_base_unit,is_active,sort_order)
            VALUES(label,category_id,1,true,true,1);
        END IF;
    END LOOP;
END
$migration$;
COMMIT;
