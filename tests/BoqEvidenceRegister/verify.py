"""Independent check; not an engineering approval. No generator import."""
from pathlib import Path
from decimal import Decimal as D
import csv,json,sys,hashlib,collections
p=Path(sys.argv[1]);m=json.loads((p/'summary.json').read_text())
def read(n):
    with (p/n).open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
for n,h in m['sha256'].items():assert hashlib.sha256((p/n).read_bytes()).hexdigest()==h
reg=read('evidence-register.csv');elems=read('pilot-elements.csv');sums=read('pilot-quantity.csv');projects=read('rc/projects.csv')
assert len(reg)==204 and len({(x['cohort'],x['code']) for x in reg})==204
assert len([x for x in reg if int(x['observed_lines'])>0])==167
assert sum(int(x['observed_lines']) for x in reg)==167680
assert all(x['history_eligible']=='False' and x['engineering_validated']=='False' and x['quantity_input_and_rule'] and x['spec_and_pricing_inputs'] and x['overlap_guard'] for x in reg)
assert len(sums)==336 and len({(x['project_id'],x['code']) for x in sums})==336
assert len({x['element_id'] for x in elems})==len(elems)
groups=collections.defaultdict(list)
for x in elems:
    assert D(x['quantity'])>0 and x['price_ntd']==x['amount_ntd']=='' and x['history_eligible']=='False'
    if x['unit']=='樘':assert D(x['quantity'])==1
    groups[x['project_id'],x['code']].append(x)
for x in sums:
    parts=groups[x['project_id'],x['code']]
    assert len(parts)==int(x['source_elements']) and len({z['unit'] for z in parts})==1 and D(x['quantity'])==sum(D(z['quantity']) for z in parts)
    assert x['price_ntd']==x['amount_ntd']=='' and x['history_eligible']=='False'
assert set(groups)=={(x['project_id'],x['code']) for x in sums}
for x in projects:
    pid=x['project_id'];nx=int(x['nx']);ny=int(x['ny']);f=int(x['floors']);factory=x['use']=='廠房'
    expect_fence=D(2*((nx+ny)*int(x['span_mm'])+2*int(x['column_mm'])+12000))/1000
    expect_windows=f*(2*nx+2*ny)-(2 if factory else 1)
    expect_pipe=D(4*f*int(x['story_height_mm']))/1000
    vals={z['code']:D(z['quantity']) for z in sums if z['project_id']==pid}
    assert vals==dict([('SYN-WORK-001',expect_fence),('SYN-WORK-060',D(expect_windows)),('SYN-WORK-072',expect_pipe)]+([('FAC-ROLLING-DOOR',D(2))] if factory else []))
    assert len(groups[pid,'SYN-WORK-001'])==5 and len(groups[pid,'SYN-WORK-072'])==4
    # physical openings are unique; no door/window count overlap.
    openings=[z['element_id'] for k in ('SYN-WORK-060','FAC-ROLLING-DOOR') for z in groups.get((pid,k),[])]
    assert len(openings)==len(set(openings))
print('PASS D063 full inventory coverage, schedule reconciliation and blank price guard',len(reg),len(elems),len(sums))
print('RC-001 QUANTITY ONLY',json.dumps([x for x in sums if x['project_id']=='RC-001'],ensure_ascii=False))
