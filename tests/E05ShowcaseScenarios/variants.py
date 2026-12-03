"""Controlled display perturbations of the frozen RC-001 workbook; not independent engineering cases."""
import json,sys,zipfile,xml.etree.ElementTree as ET
from pathlib import Path
from decimal import Decimal as D, ROUND_HALF_UP
root=Path(sys.argv[1]); all_data=json.loads(Path(sys.argv[2]).read_text())
rows=[x for x in all_data['boq'] if x['project_id']=='RC-001']
assert len(rows)==28 and sum(x['count_in_core_material_quantity']=='True' for x in rows)==12
ns={'s':'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
def q(v,n='0.01'):return v.quantize(D(n),rounding=ROUND_HALF_UP)
expected={}
for kind in ['quantity-only','price-only']:
    quantities={'concrete':D(0),'rebar':D(0)}; amount=D(0)
    with zipfile.ZipFile(root/'RC-001.xlsx') as src,zipfile.ZipFile(root/(kind+'.xlsx'),'w',compression=zipfile.ZIP_DEFLATED) as dst:
        for info in src.infolist():
            data=src.read(info.filename)
            if info.filename=='xl/worksheets/sheet1.xml':
                tree=ET.fromstring(data)
                for i,x in enumerate(rows,2):
                    vals={}
                    for col in 'EFG':
                        cell=tree.find(f".//s:c[@r='{col}{i}']/s:v",ns)
                        assert cell is not None
                        vals[col]=cell
                    qty,rate,total=map(lambda col:D(vals[col].text),'EFG')
                    assert qty==D(x['quantity']) and rate==D(x['unit_price_ntd']) and total==D(x['amount_ntd'])
                    physical=x['count_in_core_material_quantity']=='True'
                    if kind=='quantity-only' and physical:
                        qty*=D('1.5')
                        # Preserve the explicit contractual line amount; recompute the rate to 8 decimal places.
                        rate=q(total/qty,'0.00000001')
                    if kind=='price-only':
                        rate*=D('1.5')
                        total=q(qty*rate)
                    for col,value in zip('EFG',(qty,rate,total)):vals[col].text=format(value,'f')
                    if physical:quantities[x['item']]+=qty
                    amount+=total
                data=ET.tostring(tree,encoding='utf-8',xml_declaration=True)
            dst.writestr(info,data)
    expected[kind]={'concrete':float(quantities['concrete']),'steel':float(quantities['rebar']),'price':float(amount)}
(root/'variants.json').write_text(json.dumps(expected))
print('E05 R02 controlled perturbations',expected)
