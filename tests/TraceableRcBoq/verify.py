"""Independent per-member enumeration and reconciliation. No generator import."""
import csv,json,sys,hashlib,collections,math
from decimal import Decimal as D,ROUND_HALF_UP
from pathlib import Path
p=Path(sys.argv[1]);m=json.loads((p/'manifest.json').read_text());src=json.loads((p/'sources.json').read_text())
for name,h in m['sha256'].items():assert hashlib.sha256((p/name).read_bytes()).hexdigest()==h
def read(n):
    with (p/n).open(encoding='utf-8',newline='') as f:return list(csv.DictReader(f))
def r(v,precision):return v.quantize(D(precision),rounding=ROUND_HALF_UP)
projects=read('projects.csv');comps=read('components.csv');boq=read('boq.csv');truth=read('truth.csv')
assert len(projects)==96 and len({x['project_id'] for x in projects})==96
assert len(comps)==1536 and len(boq)==2688
assert len({x['component_id'] for x in comps})==len(comps)
assert len({x['line_id'] for x in boq})==len(boq)
assert src['rates']['concrete']['total']=='3416.50'
assert D(src['rates']['concrete']['material'])+D(src['rates']['concrete']['ancillary'])==D(2775)+12+240+D('269.50')+50+50+20
assert D(src['rates']['rebar_D13']['material'])==D('1.05')*16433/1000
assert D(src['rates']['rebar_D19']['material'])==D('1.06')*17267/1000
for k in ('rebar_D13','rebar_D19'):
    assert D(src['rates'][k]['ancillary'])==(115+7500+1715+185)/D(1000)
    assert D(src['rates'][k]['material'])+D(src['rates'][k]['ancillary'])==D(src['rates'][k]['total'])
assert D(src['rates']['formwork']['total'])==117+D('5.55')+300+D('122.50')+D('5.45')
def groups(rows,key):
    g=collections.defaultdict(list)
    for x in rows:g[x[key]].append(x)
    return g
cg=groups(comps,'project_id');bg=groups(boq,'component_id');tg={x['project_id']:x for x in truth}
for proj in projects:
    pid=proj['project_id'];nx=int(proj['nx']);ny=int(proj['ny']);f=int(proj['floors'])
    s,c,b,d,t,h,cover,sp,tie,stock,lap,hook=[D(proj[k])/1000 for k in ('span_mm','column_mm','beam_width_mm','beam_depth_mm','slab_mm','story_height_mm','cover_to_center_mm','slab_spacing_mm','tie_spacing_mm','stock_mm','slab_lap_mm','tie_hook_each_mm')]
    L=nx*s+c;W=ny*s+c
    assert L*W*f==D(proj['total_floor_area_m2'])
    assert proj['design_validated']=='False' and proj['basements']=='0'
    expected=collections.defaultdict(D)
    # enumerate each story, column and beam: distinct members, physical intersections excluded.
    for _ in range(f):
        expected['concrete','slab']+=L*W*t
        slab_soffit=L*W
        for i in range(nx+1):
            for j in range(ny+1):
                expected['concrete','column']+=c*c*(h-t)
                slab_soffit-=c*c
                incident=int(i>0)+int(i<nx)+int(j>0)+int(j<ny)
                expected['formwork','column']+=4*c*(h-t)-incident*b*(d-t)
                expected['rebar','column']+=int(proj['column_bars'])*h*D('2.250')
                expected['rebar','column_ties']+=(math.ceil((h-t)/tie)+1)*(4*(c-2*cover)+2*hook)*D('.994')
        for axis,n,members in [('x',nx,ny+1),('y',ny,nx+1)]:
            for i in range(n):
                for j in range(members):
                    length=s-c
                    expected['concrete','beam_'+axis]+=length*b*(d-t)
                    expected['formwork','beam_'+axis]+=length*b+2*length*(d-t)
                    slab_soffit-=length*b
                    expected['rebar','beam_'+axis]+=int(proj['beam_bars'])*length*D('2.250')
                    expected['rebar','beam_'+axis+'_ties']+=(math.ceil(length/tie)+1)*(2*(b-2*cover)+2*(d-2*cover)+2*hook)*D('.994')
        expected['formwork','slab']+=slab_soffit+2*(L+W)*t
        for axis,length,width in [('x',L,W),('y',W,L)]:
            run=length-2*cover;covered=stock;pieces=1
            while covered<run:covered+=stock-lap;pieces+=1
            assert (run+(pieces-1)*lap)/pieces<=stock
            for _ in range(int(proj['slab_layers'])):
                for _ in range(math.ceil((width-2*cover)/sp)+1):
                    expected['rebar','slab_'+axis]+=(run+(pieces-1)*lap)*D('.994')
    totals=collections.defaultdict(D)
    assert len(cg[pid])==16 and set(expected)=={(x['kind'],x['part']) for x in cg[pid]}
    for x in cg[pid]:
        k=x['kind'];v=expected[k,x['part']]
        assert v==D(x['quantity']), (pid,k,x['part'],v,x['quantity'])
        qty=r(v,'.001');rows=bg[x['component_id']]
        assert len(rows)==(1 if k=='formwork' else 2)
        totals[{'concrete':'concrete_m3','rebar':'rebar_kg','formwork':'formwork_m2'}[k]]+=qty
        rates=src['rates']['rebar_'+x['grade'] if k=='rebar' else k]
        assert sum(D(z['unit_price_ntd']) for z in rows)==D(rates['total'])
        assert sum(z['count_in_core_material_quantity']=='True' for z in rows)==(0 if k=='formwork' else 1)
        for row in rows:
            assert row['project_id']==pid and D(row['quantity'])==qty and row['unit']==x['unit'] and row['origin']=='SYNTHETIC'
            assert D(row['amount_ntd'])==r(qty*D(row['unit_price_ntd']),'.01')
            assert row['price_region']=='臺南市' and row['price_document_date']=='2026-01-22'
            totals['selected_direct_amount']+=D(row['amount_ntd'])
    assert all(D(tg[pid][k])==v for k,v in totals.items())
print('PASS independent per-member calculation, full BOQ arithmetic, scope and hashes',len(projects),len(comps),len(boq))
print('EXAMPLE',json.dumps({'project':projects[0],'truth':truth[0]},ensure_ascii=False))
