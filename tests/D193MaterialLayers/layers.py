"""D193 read-only signals. Usage: python layers.py D076.xlsx D074.zip.
These are review hints, never authorization for publishing material history.
"""
import csv
import io
import re
import sys
import unicodedata
import zipfile
from collections import Counter
from typing import NamedTuple
import openpyxl

class Signal(NamedTuple):
    family: str
    charge: str
    unit_ok: bool
    quantity: str

def norm(v):
    return re.sub(r'\s+', '', unicodedata.normalize('NFKC', str(v or '')).upper())

def inspect(name, unit, spec='', role=None):
    s = norm(name)+'|'+norm(spec)
    tags = [k for k,pattern in (
        ('steel',r'鋼筋|SD(?:280|420|490|550)W?(?![A-Z0-9])'),
        ('concrete',r'混凝土|預拌砼'),
        ('form',r'模板|模版|清水模|系統模')) if re.search(pattern,s)]
    family = tags[0] if len(tags)==1 else 'ambiguous' if tags else 'unknown'
    ok = norm(unit) in {'steel':{'T','TON','噸','公噸','KG','公斤'},
                        'concrete':{'M3','立方公尺'},'form':{'M2','平方公尺'}}.get(family,set())
    if re.search('續接|套筒|接頭|出車費|加價|添加抗裂纖維|試驗費|運費|檢測費',s):
        charge = 'other_charge'
    elif re.search('不含|不計|未含|另計|另列|分開計價|甲供|不包括|非連工帶料',s):
        charge = 'exception_review'
    elif re.search('純工資|僅含工資|只含工資',s):
        charge = 'conflict' if re.search('連工帶料|材料費',s) else 'labor_only'
    elif re.search('連工帶料|供料[及與](施工|安裝)|材料[及與](加工|綁紮)',s):
        charge = 'bundle_cue'
    elif re.search('加工|綁紮|彎紮|組立|澆置|澆築|搗築|搗實|壓送|泵送|工資|拆除',s):
        charge = 'service_cue'
    elif '材料費' in s:
        charge = 'material_cue'
    else:
        charge = 'unknown'
    if role=='service':
        status='hold_linked_service'
    elif charge in ('labor_only','other_charge'):
        status='exclude_from_core'
    elif not ok or charge in ('exception_review','conflict') or '損耗' in s:
        status='scope_or_unit_review'
    elif role=='material':
        status='verify_linked_material'
    else:
        status='verify_scope_and_quantity'
    return Signal(family,charge,ok,status)

def report(label,rows,links):
    signals=[inspect(n,u,role=links.get((sheet,str(row)))) for sheet,row,n,u in rows]
    print(label,len(signals),Counter(s.family for s in signals),
          Counter(s.charge for s in signals),Counter(s.quantity for s in signals),
          'unit incompatible or missing',sum(not s.unit_ok for s in signals))

def run(book,archive):
    wb=openpyxl.load_workbook(book,read_only=True,data_only=True)
    evidence=list(wb['重複量證據'].values)[1:]
    links={}
    for sheet,_,_,materials,service,*rest in evidence:
        for key,role in [(str(service),'service')]+[(k,'material') for k in str(materials).split('|')]:
            assert links.setdefault((sheet,key),role)==role
    print('links',len(evidence),Counter(links.values()))
    rows=[(r[1],r[2],r[3],r[4]) for title in ('料工待審','材料數量')
          for r in list(wb[title].values)[1:]]
    wb.close()
    assert len(rows)==len({r[:2] for r in rows})==117
    report('D076',rows,links)
    with zipfile.ZipFile(archive) as z:
        with z.open('02_row_evidence.csv') as f:
            other=[(r['sheet_id'],r['row'],r['name'],r['unit'])
                   for r in csv.DictReader(io.TextIOWrapper(f,encoding='utf-8-sig'))]
    assert len(other)==353
    report('D074',other,links)
    report('D074_form_text',[r for r in other if '模板' in norm(r[2])],links)

def tests():
    assert inspect('SD420或SD420W鋼筋','T').family=='steel'
    assert inspect('鋼筋加工','噸').charge=='service_cue'
    assert inspect('鋼筋加工連工帶料','噸').charge=='bundle_cue'
    assert inspect('鋼筋不含連工帶料','噸').charge=='exception_review'
    assert inspect('鋼筋純工資','kg').quantity=='exclude_from_core'
    assert inspect('鋼筋續接器','個').quantity=='exclude_from_core'
    assert inspect('混凝土','m³').unit_ok
    assert not inspect('混凝土','車').unit_ok
    assert inspect('模板','m²').unit_ok
    assert inspect('鋼筋混凝土','噸').family=='ambiguous'
    assert inspect('鋼筋','噸',role='service').quantity=='hold_linked_service'
    assert inspect('鋼筋','噸',role='material').quantity=='verify_linked_material'
    assert inspect('鋼筋','噸','未含材料').charge=='exception_review'
    assert inspect('鋼筋','噸','純工資連工帶料').charge=='conflict'
    assert inspect('混凝土加價','M3').quantity=='exclude_from_core'

if __name__=='__main__':
    tests()
    run(*sys.argv[1:])
