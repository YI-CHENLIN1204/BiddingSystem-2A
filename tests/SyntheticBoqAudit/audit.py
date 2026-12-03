"""Rebuild fixed synthetic cohorts; audit ALL generated detail rows, without DB/model calls.
Audit arithmetic, not engineering validity. Never import generated outputs into history.
"""
import csv, hashlib, json, pathlib, collections, statistics, subprocess, sys, runpy
from decimal import Decimal as D, ROUND_HALF_UP
from fractions import Fraction
root=pathlib.Path.cwd()
out=pathlib.Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=False)
res=root/'audit-residential/tools/graduation-synthetic'
fac=root/'audit-factory/tools/graduation-synthetic'
def digest(b):return hashlib.sha256(b).hexdigest()
def read(p):
    with p.open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def gen(path,args):
    subprocess.run([sys.executable,str(path),*args],check=True)
def hash_status(p,expected):
    data=p.read_bytes()
    if digest(data)==expected:return 'Exact'
    if digest(data.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n'))==expected:return 'CRLFEquivalent'
    if digest(data.replace(b'\r\n',b'\n'))==expected:return 'LFEquivalent'
    return 'Mismatch'
def q(x):return x.quantize(D('.01'),rounding=ROUND_HALF_UP)
def summarize(rows,projects,hist,kind):
    byid={p['synthetic_project_id']:p for p in projects}
    hx={x['synthetic_transaction_id']:x for x in hist}
    assert len(hx)==len(hist)==len(rows)
    groups=collections.defaultdict(list); errors=collections.Counter(); countunits={'樘','組','式','座','處','點','只'}
    per=collections.defaultdict(list)
    for r in rows:
        qty,price,amount=map(D,(r['quantity'],r['unit_price'],r['amount']))
        p=byid[r['synthetic_project_id']];h=hx[r['synthetic_transaction_id']]
        assert r['data_origin']==h['data_origin']==p['data_origin']=='SYNTHETIC'
        assert r['split']==h['split']==p['split'] and h['synthetic_project_id']==r['synthetic_project_id']
        assert (h['actual_quantity'],h['unit_price'],h['unit'],h['material_code'])==(r['quantity'],r['unit_price'],r['unit'],r['material_code'])
        assert qty>0 and price>0
        diff=abs(q(qty*price)-amount)
        if diff:errors['cent_rounding_difference']+=1
        if diff>D('.01'):errors['more_than_one_cent']+=1
        if r['unit'] in countunits:
            errors['count_unit_lines']+=1
            if qty!=qty.to_integral_value():errors['fractional_count_lines']+=1
        if r['split']=='train' and r['unit'] in countunits and qty!=qty.to_integral_value():errors['train_fractional_count_lines']+=1
        if h['synthetic_label']=='injected_anomaly':
            errors['injected_lines']+=1
            if r['split']=='train':errors['train_injected_lines']+=1
        per[r['material_code']].append((r,qty,price))
        groups[(r['synthetic_project_id'],r['material_code'])].append(r)
    # A group flag has consistent lineage, not a verified engineering error.
    for rs in groups.values():
        assert len({hx[r['synthetic_transaction_id']]['synthetic_label'] for r in rs})==1
    for code,rs in sorted(per.items()):
        items=[x[0] for x in rs];qtys=[x[1] for x in rs];prices=[x[2] for x in rs];unit=items[0]['unit']
        assert len({x['unit'] for x in items})==1
        entry={'cohort':kind,'code':code,'example_item':items[0]['item_name'],'unit':unit,
          'category':items[0]['major_category'],'lines':len(rs),'projects':len({x['synthetic_project_id'] for x in items}),
          'train_lines':sum(x['split']=='train' for x in items),
          'fractional_count_lines':sum(unit in countunits and x!=x.to_integral_value() for x in qtys),
          'quantity_min':str(min(qtys)),'quantity_median':str(statistics.median(qtys)),'quantity_max':str(max(qtys)),
          'rate_min':str(min(prices)),'rate_median':str(statistics.median(prices)),'rate_max':str(max(prices)),
          'quantity_basis':('core_area_coefficient' if code in ('SYN-CONCRETE','SYN-REBAR','SYN-STEEL') else 'unit_coefficient_and_template_order') if kind=='residential' else 'scenario_formula_or_fixed_count',
          'rate_basis':'generic_unit_band' if kind=='residential' else ('item_specific_hypothetical' if code.startswith('FAC-') or code in ('SYN-CONCRETE','SYN-REBAR','SYN-STEEL') else 'generic_unit_seed'),
          'engineering_status':'NotExternallyCalibrated'}
        report.append(entry)
    return {'projects':len(projects),'lines':len(rows),'train_projects':sum(p['split']=='train' for p in projects),
      'train_lines':sum(r['split']=='train' for r in rows),'material_codes':len(per),'counts':dict(errors),
      'groups':len(groups),'group_labels':dict(collections.Counter(hx[rs[0]['synthetic_transaction_id']]['synthetic_label'] for rs in groups.values())),
      'train_structure':dict(collections.Counter(p['structure_type'] for p in projects if p['split']=='train'))}
report=[]
# Frozen source commands known from previous seed records, do not modify existing files.
gen(res/'generate_full_project_dataset.py',['--count','300','--seed','20261119','--include-src','--include-extremes','--output',str(out/'res')])
rp,rh,rb=[read(out/'res'/f) for f in ('projects.csv','historical_transactions.csv','project_boq_rows.csv')]
result={'residential':summarize(rb,rp,rh,'residential')}
assert result['residential']['projects']==300 and result['residential']['lines']==143700
assert result['residential']['train_projects']==210 and result['residential']['train_lines']==101166
result['residential']['manifest_match']=hash_status(out/'res/manifest.json','aca3e4274589ad66a7011a9f1163e4fb9ccc9c5d6715a88c4194f179a5e7c3b8')
gen(fac/'generate_factory_dataset.py',['--output',str(out/'fac')])
fp,fh,fb=[read(out/'fac'/f) for f in ('projects.csv','historical_transactions.csv','project_boq_rows.csv')]
result['factory']=summarize(fb,fp,fh,'factory')
assert result['factory']['projects']==180 and result['factory']['lines']==23980
assert result['factory']['train_projects']==126 and result['factory']['train_lines']==16786
expected=json.loads((root/'audit-factory/docs/FACTORY_DATASET_2026-11-22.json').read_text())['generator_manifest']
result['factory']['file_hash_status']={name:hash_status(out/'fac'/name,sha) for name,sha in expected['files_sha256'].items()}
# Independently sum per project/material and compare applicability source.
sums=collections.defaultdict(D)
for r in fb:sums[(r['synthetic_project_id'],r['material_code'])]+=D(r['quantity'])
for row in read(out/'fac/project_material_applicability.csv'):
    key=(row['synthetic_project_id'],row['material_code'])
    if row['status']=='ApplicablePresent':assert sums[key]==D(row['expected_quantity'])
    else:assert key not in sums and row['expected_quantity']==''
assert result['factory']['counts'].get('fractional_count_lines',0)==0
# Independent arithmetic check of the R28 generator using the exact geometry at calculation time.
# Trace collects all latent dimensions without changing the seed or generator. Decimal math
# uses metres instead of the generator's integer-mm Fraction formula.
source=root/'tests/E02FinalCandidate/generate_fixture.py';line=next(i for i,x in enumerate(source.read_text().splitlines(),1) if x.strip().startswith('cv=sum('))
captured={}
def trace(frame,event,arg):
    if frame.f_code.co_filename==str(source) and frame.f_code.co_name=='<module>' and event=='line' and frame.f_lineno==line:
        x=frame.f_locals
        captured[x['pid']]=(list(x['shapes']),list(x['schedules']),list(x['rates']))
    return trace
old=sys.argv;sys.argv=[str(source),str(out/'r28')]
try:
    sys.settrace(trace);runpy.run_path(str(source),run_name='__main__')
finally:
    sys.settrace(None);sys.argv=old
assert len(captured)==480
truth={r['project_id']:r for r in read(out/'r28/truth.csv')}
boq=collections.defaultdict(list)
for row in read(out/'r28/boq.csv'):boq[row['project_id']].append(row)
m=D(1000)
def near(a,b):return abs(a-b)<=max(D('0.00000001'),abs(b)*D('0.000000000001'))
component_rows=[]
for pid,(shapes,schedules,rates) in captured.items():
    cv=D(0);rw=D(0)
    for name,n,x,y,z in shapes:
        volume=D(n)*(D(x)/m)*(D(y)/m)*(D(z)/m);cv+=volume
        component_rows.append({'project_id':pid,'component':name,'count':n,'length_mm':x,'width_or_mass':y,'depth_mm':z,'value':str(volume),'unit':'m3'})
    for name,n,length,mass in schedules:
        weight=D(n)*(D(length)/m)*(D(mass)/m);rw+=weight
        component_rows.append({'project_id':pid,'component':name,'count':n,'length_mm':length,'width_or_mass':mass,'depth_mm':'','value':str(weight),'unit':'kg'})
    t=truth[pid]
    assert near(D(t['concrete_m3']),cv) and near(D(t['rebar_kg']),rw)
    assert len(boq[pid])==4
    amount=D(0)
    for item,qty,unit,scope,rate in zip(('concrete_supply','concrete_labor','rebar_supply','rebar_labor'),(cv,cv,rw,rw),('m3','m3','kg','kg'),('material','labor','material','labor'),rates):
        r=next(x for x in boq[pid] if x['item']==item)
        assert r['scope']==scope and r['unit']==unit and near(D(r['quantity']),qty)
        assert D(r['unit_price'])==D(str(rate)) and near(D(r['amount']),qty*D(str(rate)))
        amount+=qty*D(str(rate))
    assert near(D(t['selected_scope_amount']),amount)
expected28={'projects.csv':'978e0f39362ba4326e8656a3d223f3b7130df9f3c2748f5853bd42f64a37125d','boq.csv':'494685949c2f7b3c7c2482ba2385278e8f3c06500a17dae655baa2a9bd62808f','truth.csv':'ed7579a7b8a5d0bceb085186e68a994a3cdd809fd9d201c65d981a5693fc2602','history_boq.csv':'c98c08852ff40761ac8c8f7b456f68486f5f62a3243a4684c393f2bec4ce2062'}
result['r28']={'projects':len(captured),'boq_lines':sum(map(len,boq.values())),'component_calculations':len(component_rows),'all_arithmetic_and_scope_verified':True,'file_hash_status':{name:hash_status(out/'r28'/name,sha) for name,sha in expected28.items()}}
assert set(result['r28']['file_hash_status'].values())=={'Exact'}
# Store only synthetic audit detail and aggregate evidence, no business workbooks.
for path,data in [(out/'item-audit.csv',report),(out/'r28-component-audit.csv',component_rows)]:
    with path.open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(data[0]));w.writeheader();w.writerows(data)
(out/'summary.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('SYNTHETIC AUDIT '+json.dumps(result,ensure_ascii=False))
