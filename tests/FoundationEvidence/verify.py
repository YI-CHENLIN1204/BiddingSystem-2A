"""Independent closed form totals, identities and guards. No generator import."""
import csv,json,sys,hashlib,collections
from pathlib import Path
from decimal import Decimal as D,ROUND_HALF_UP
core,pilot,out=map(Path,sys.argv[1:4])
def read(p):
    with p.open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def roundq(v):return v.quantize(D('.001'),rounding=ROUND_HALF_UP)
def cash(v):return v.quantize(D('.01'),rounding=ROUND_HALF_UP)
src=json.loads((Path(__file__).parent/'sources.json').read_text());report=json.loads((out/'summary.json').read_text())
for n,h in report['sha256'].items():assert hashlib.sha256((out/n).read_bytes()).hexdigest()==h
for k,v in src['rates'].items():assert sum(map(D,v['auxiliary_breakdown']))==D(v['auxiliary']) and D(v['material'])+D(v['auxiliary'])==D(v['total'])
cs=read(out/'components.csv');boq=read(out/'boq.csv');tot={x['project_id']:x for x in read(out/'selected-totals.csv')}
assert len({x['component_id'] for x in cs})==len(cs)
by=collections.defaultdict(list);cb={x['component_id']:x for x in cs}
for x in boq:by[x['project_id']].append(x)
for p in read(core/'projects.csv'):
    pid=p['project_id'];nx=int(p['nx']);ny=int(p['ny']);f=int(p['floors']);n=(nx+1)*(ny+1);s,c,h,b=[D(p[k])/1000 for k in ('span_mm','column_mm','story_height_mm','beam_depth_mm')]
    a,t=(D('1.8'),D('.5')) if p['design_variant']=='A' else (D('2.2'),D('.6'))
    e=(a+D('.8'))**2*(t+D('.7'))*n
    bl=(a+D('.2'))**2*D('.1')*n;ft=a*a*t*n;ped=c*c*D('.6')*n
    panels=2*(nx+ny)*f
    if p['use']=='廠房':opening=2*D(9)+(panels-2)*D('1.44')
    else:opening=D('2.52')+(panels-1)*D('1.44')
    wall=panels*(s-c)*(h-b)-opening
    expect={'EXCAVATION_NET':e,'BLINDING_175':bl,'FOOTING_280':ft,'PEDESTAL_280':ped,'BACKFILL_NET':e-bl-ft-ped,'FOUNDATION_FORM_CONTACT':n*(4*a*t+4*c*D('.6')),'EXTERIOR_INFILL_NET':wall,'EXTERIOR_WATERPROOF_NET':wall}
    rows=by[pid];assert len(rows)==11
    money=D(0);seen=set()
    for code,v in expect.items():
        rs=[x for x in rows if x['code']==code];priced=code in ('BLINDING_175','FOOTING_280','PEDESTAL_280')
        assert len(rs)==(2 if priced else 1)
        ids=rs[0]['component_ids'].split(';');assert len(ids)==len(set(ids)) and not seen.intersection(ids);seen.update(ids)
        assert sum(D(cb[i]['quantity']) for i in ids)==v and all(cb[i]['project_id']==pid and cb[i]['code']==code for i in ids)
        assert all(D(x['quantity'])==roundq(v) and x['component_ids']==rs[0]['component_ids'] and x['history_eligible']=='False' for x in rs)
        assert D(tot[pid][code])==roundq(v)
        if priced:
            key='blinding' if code=='BLINDING_175' else 'foundation'
            for x in rs:
                assert D(x['unit_price_ntd'])==D(src['rates'][key][x['scope']])
                assert D(x['amount_ntd'])==cash(roundq(v)*D(x['unit_price_ntd']))
                assert (x['count_in_core_material_quantity']=='True')==(x['scope']=='material')
                money+=D(x['amount_ntd'])
        else:assert rs[0]['unit_price_ntd']==rs[0]['amount_ntd']=='' and rs[0]['count_in_core_material_quantity']=='False'
    assert seen=={x['component_id'] for x in cs if x['project_id']==pid}
    assert D(tot[pid]['selected_foundation_concrete_amount'])==money and tot[pid]['full_contract_total']==''
assert len(tot)==96 and len(boq)==1056 and report['priced_rows']==576 and report['unpriced_rows']==480
assert len(read(out/'excluded-scope.csv'))==864
assert all(x['unit_price_ntd']==x['amount_ntd']=='' for x in boq if x['price_status']=='UNMATCHED_PRICE')
print('PASS D064 independent closed-form takeoff, every component and line, price and missing-scope guard',len(cs),len(boq))
