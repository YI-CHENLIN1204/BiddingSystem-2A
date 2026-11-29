CREATE TABLE unit_master (unit_id integer PRIMARY KEY, unit_name text NOT NULL, is_active boolean NOT NULL, to_base_factor numeric);
CREATE TABLE material_master (material_id integer PRIMARY KEY, material_name text NOT NULL, is_active boolean NOT NULL, unit_id integer NOT NULL REFERENCES unit_master);
INSERT INTO unit_master VALUES (1,'m3',true,1),(2,'kg',true,1);
INSERT INTO material_master VALUES (1,'混凝土',true,1),(2,'鋼筋',true,2),(3,'結構鋼骨',true,2);
CREATE ROLE candidate_reader LOGIN PASSWORD 'ci-read-only-placeholder';
GRANT CONNECT ON DATABASE candidate_test TO candidate_reader;
GRANT USAGE ON SCHEMA public TO candidate_reader;
GRANT SELECT ON material_master,unit_master TO candidate_reader;
