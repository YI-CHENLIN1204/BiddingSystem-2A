-- Run ONLY after the canonical-alias backend is deployed and verified.
-- Remove redundant spellings, not distinct unit dimensions. Refuse referenced/changed aliases.
BEGIN;
SET LOCAL lock_timeout='5s';
LOCK TABLE public.unit_category, public.unit_master IN SHARE ROW EXCLUSIVE MODE;
DO $dedup$
DECLARE
    entry record;
    a public.unit_master%ROWTYPE;
    c public.unit_master%ROWTYPE;
BEGIN
    FOR entry IN SELECT * FROM (VALUES
('公斤','kg'),
('千克','kg'),
('㎏','kg'),
('ｋｇ','kg'),
('kilogram','kg'),
('噸','t'),
('公噸','t'),
('tonne','t'),
('ｔ','t'),
('公克','g'),
('克','g'),
('gram','g'),
('ｇ','g'),
('公尺','m'),
('米','m'),
('ｍ','m'),
('meter','m'),
('metre','m'),
('公分','cm'),
('厘米','cm'),
('㎝','cm'),
('ｃｍ','cm'),
('公里','km'),
('千米','km'),
('㎞','km'),
('m²','m2'),
('㎡','m2'),
('平方公尺','m2'),
('平方米','m2'),
('ｍ２','m2'),
('cm²','cm2'),
('㎠','cm2'),
('平方公分','cm2'),
('平方厘米','cm2'),
('公頃','ha'),
('m³','m3'),
('㎥','m3'),
('立方公尺','m3'),
('立方米','m3'),
('ｍ３','m3'),
('公升','l'),
('升','l'),
('ℓ','l'),
('ｌ','l'),
('liter','l'),
('litre','l'),
('毫升','ml'),
('㎖','ml'),
('cm³','cm3'),
('㎤','cm3'),
('立方公分','cm3'),
('立方厘米','cm3'),
('cc','cm3'),
('㏄','cm3')
    ) v(alias,canonical) LOOP
        SELECT * INTO STRICT c FROM public.unit_master WHERE unit_name=entry.canonical;
        SELECT * INTO a FROM public.unit_master WHERE unit_name=entry.alias;
        IF NOT FOUND THEN CONTINUE; END IF;
        IF NOT c.is_active OR NOT a.is_active OR a.is_base_unit OR a.unit_category_id<>c.unit_category_id
            OR a.to_base_factor IS DISTINCT FROM c.to_base_factor
            OR a.to_base_factor IS NULL OR a.to_base_factor<=0
        THEN RAISE EXCEPTION 'Alias mismatch: %',entry.alias; END IF;
        IF EXISTS(SELECT 1 FROM public.material_master WHERE unit_id=a.unit_id)
            OR EXISTS(SELECT 1 FROM public.detection_category WHERE unit_id=a.unit_id)
        THEN RAISE EXCEPTION 'Alias is referenced: %',entry.alias; END IF;
        DELETE FROM public.unit_master WHERE unit_id=a.unit_id;
    END LOOP;
END
$dedup$;
COMMIT;
