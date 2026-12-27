"""Explicit development edge checks, excluded from scored panel."""
from charge import classify
cases=[
('鋼筋材料','工資另計','material','material_quantity_review'),
('混凝土材料費','非甲供','unknown','charge_review'),
('鋼筋加工','材料另計','unknown','charge_review'),
('鋼筋材料費','含續接器','unknown','charge_review'),
('鋼筋工程','純工料計價','unknown','charge_review'),
('混凝土材料','不含工資','material','material_quantity_review'),
('鋼筋加工','不含材料費','labor','exclude_candidate'),
('鋼筋材料','本列僅工資，材料另列','labor','exclude_candidate'),
('鋼筋材料費','本列僅工資','unknown','charge_review'),
('鋼筋加工','不含連工帶料','unknown','charge_review'),
('鋼筋材料費','不得計入','unknown','charge_review'),
('鋼筋材料及加工','', 'bundle','bundle_quantity_review'),
]
for name,note,charge,action in cases:
    unit='KG' if '鋼筋' in name else 'M3'
    d=classify(name,'',note,unit,10)
    assert (d.charge,d.quantity)==(charge,action),(name,note,d)
print('developer edge checks:',len(cases),'PASS')
