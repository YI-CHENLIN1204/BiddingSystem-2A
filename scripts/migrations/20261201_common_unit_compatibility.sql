-- Compatibility data only for currently deployed 020a40c: keep one base per physical dimension.
-- Explicit aliases are non-base entries in the same category, with validated SI factors.
-- No mm/mm2: legacy normalization drops interior spaces; deploy whitespace guard first.
-- Counts/time/billing units are independent; never infer material equivalence.
BEGIN;
SET LOCAL lock_timeout='5s';
LOCK TABLE public.unit_category, public.unit_master IN SHARE ROW EXCLUSIVE MODE;
DO $compat$
DECLARE
    entry record;
    base_row public.unit_master%ROWTYPE;
    old_row public.unit_master%ROWTYPE;
    label text;
    cat integer;
BEGIN
    FOR entry IN SELECT * FROM (VALUES
('kg','公斤',1::numeric),
('kg','千克',1::numeric),
('kg','㎏',1::numeric),
('kg','ｋｇ',1::numeric),
('kg','kilogram',1::numeric),
('kg','噸',1000::numeric),
('kg','公噸',1000::numeric),
('kg','tonne',1000::numeric),
('kg','ｔ',1000::numeric),
('kg','g',0.001::numeric),
('kg','公克',0.001::numeric),
('kg','克',0.001::numeric),
('kg','gram',0.001::numeric),
('kg','ｇ',0.001::numeric),
('m','公尺',1::numeric),
('m','米',1::numeric),
('m','ｍ',1::numeric),
('m','meter',1::numeric),
('m','metre',1::numeric),
('m','公分',0.01::numeric),
('m','厘米',0.01::numeric),
('m','㎝',0.01::numeric),
('m','ｃｍ',0.01::numeric),
('m','km',1000::numeric),
('m','公里',1000::numeric),
('m','千米',1000::numeric),
('m','㎞',1000::numeric),
('m2','m²',1::numeric),
('m2','㎡',1::numeric),
('m2','平方公尺',1::numeric),
('m2','平方米',1::numeric),
('m2','ｍ２',1::numeric),
('m2','cm2',0.0001::numeric),
('m2','cm²',0.0001::numeric),
('m2','㎠',0.0001::numeric),
('m2','平方公分',0.0001::numeric),
('m2','平方厘米',0.0001::numeric),
('m2','ha',10000::numeric),
('m2','公頃',10000::numeric),
('m3','m³',1::numeric),
('m3','㎥',1::numeric),
('m3','立方公尺',1::numeric),
('m3','立方米',1::numeric),
('m3','ｍ３',1::numeric),
('m3','公升',0.001::numeric),
('m3','升',0.001::numeric),
('m3','ℓ',0.001::numeric),
('m3','ｌ',0.001::numeric),
('m3','liter',0.001::numeric),
('m3','litre',0.001::numeric),
('m3','ml',0.000001::numeric),
('m3','毫升',0.000001::numeric),
('m3','㎖',0.000001::numeric),
('m3','cm3',0.000001::numeric),
('m3','cm³',0.000001::numeric),
('m3','㎤',0.000001::numeric),
('m3','立方公分',0.000001::numeric),
('m3','立方厘米',0.000001::numeric),
('m3','cc',0.000001::numeric),
('m3','㏄',0.000001::numeric)
    ) v(base,name,factor) LOOP
        SELECT * INTO STRICT base_row FROM public.unit_master WHERE unit_name=entry.base;
        IF NOT base_row.is_active OR NOT base_row.is_base_unit OR base_row.to_base_factor IS DISTINCT FROM 1::numeric OR
            NOT EXISTS (SELECT 1 FROM public.unit_category WHERE unit_category_id=base_row.unit_category_id AND is_active AND allow_conversion)
        THEN RAISE EXCEPTION 'Unsafe base: %',entry.base; END IF;
        IF (SELECT count(*) FROM public.unit_master WHERE lower(replace(btrim(unit_name),' ',''))=lower(entry.name))>1 THEN
            RAISE EXCEPTION 'Duplicate normalized unit: %',entry.name;
        END IF;
        SELECT * INTO old_row FROM public.unit_master WHERE lower(replace(btrim(unit_name),' ',''))=lower(entry.name);
        IF FOUND THEN
            IF old_row.unit_category_id<>base_row.unit_category_id OR NOT old_row.is_active OR old_row.is_base_unit
                OR old_row.to_base_factor IS DISTINCT FROM entry.factor THEN
                RAISE EXCEPTION 'Conflicting unit: %',entry.name;
            END IF;
        ELSE
            INSERT INTO public.unit_master(unit_name,unit_category_id,to_base_factor,is_base_unit,is_active,sort_order)
            VALUES(entry.name,base_row.unit_category_id,entry.factor,false,true,100);
        END IF;
    END LOOP;
    FOREACH label IN ARRAY ARRAY['人','日','天','小時','分鐘','年','車','袋','桶','捲','卷','盒','雙','對','本','冊','份','瓶','工日','人日','人時','車次','台班','工時','機時','週','卷材','樹','輛次'] LOOP
        SELECT * INTO old_row FROM public.unit_master WHERE lower(replace(btrim(unit_name),' ',''))=lower(label);
        IF FOUND THEN
            IF NOT old_row.is_active OR NOT old_row.is_base_unit OR old_row.to_base_factor IS DISTINCT FROM 1::numeric
                OR NOT EXISTS(SELECT 1 FROM public.unit_category WHERE unit_category_id=old_row.unit_category_id AND is_active AND NOT allow_conversion)
                OR EXISTS(SELECT 1 FROM public.unit_master WHERE unit_category_id=old_row.unit_category_id AND unit_id<>old_row.unit_id)
            THEN RAISE EXCEPTION 'Conflicting independent unit: %',label; END IF;
        ELSE
            INSERT INTO public.unit_category(category_name,allow_conversion,is_active,sort_order)
            VALUES('獨立計量（'||label||'）',false,true,1000) RETURNING unit_category_id INTO cat;
            INSERT INTO public.unit_master(unit_name,unit_category_id,to_base_factor,is_base_unit,is_active,sort_order)
            VALUES(label,cat,1,true,true,1);
        END IF;
    END LOOP;
    IF EXISTS (SELECT 1 FROM public.unit_master GROUP BY lower(replace(btrim(unit_name),' ','')) HAVING count(*)>1)
    THEN RAISE EXCEPTION 'Normalized unit conflict'; END IF;
END
$compat$;
COMMIT;
