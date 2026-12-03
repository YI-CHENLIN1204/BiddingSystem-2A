"""Deterministic partial RC takeoff scenarios; no DB and no estimator.
All dimensions are explicit hypothetical schedules, NOT engineered or certified designs.
"""
import csv,hashlib,itertools,json,sys
from pathlib import Path
from decimal import Decimal as D, ROUND_HALF_UP
ROOT=Path(__file__).parent
S=json.loads((ROOT/'sources.json').read_text())
def dec(v):return D(str(v))
def ceil(n,d):return (n+d-1)//d
def rounded(v,p):return v.quantize(D(p),rounding=ROUND_HALF_UP)
def emit(path,rows):
    with path.open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n');w.writeheader();w.writerows(rows)
def generate(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=False)
    projects=[];components=[];lines=[];truth=[]
    for use,nx,ny,span,level,variant in itertools.product(('住宅','廠房'),(2,3),(2,3),(5000,6000),(0,1,2),('A','B')):
        floors=(3,5,7)[level] if use=='住宅' else (1,2,3)[level]
        h=3300 if use=='住宅' else 3900
        c,b,depth,t,beam_bars,column_bars,sp=(450,300,500,150,6,8,200) if variant=='A' else (550,350,600,180,8,12,150)
        L=nx*span+c;W=ny*span+c;clear=span-c
        ncol=(nx+1)*(ny+1);bx=nx*(ny+1);by=ny*(nx+1)
        pid=f'RC-{len(projects)+1:03d}'
        projects.append(dict(project_id=pid,use=use,structure='RC',city=S['region'],price_reference_month='2026-01',design_variant=variant,nx=nx,ny=ny,span_mm=span,floors=floors,basements=0,story_height_mm=h,column_mm=c,beam_width_mm=b,beam_depth_mm=depth,slab_mm=t,beam_bars=beam_bars,column_bars=column_bars,slab_spacing_mm=sp,slab_layers=2,cover_to_center_mm=45,tie_spacing_mm=150,stock_mm=12000,slab_lap_mm=600,tie_hook_each_mm=130,total_floor_area_m2=str(D(L*W*floors)/D(10**6)),origin='SYNTHETIC',scope='PARTIAL_SUPERSTRUCTURE',design_validated=False))
        cs=[]
        def add(kind,part,qty,unit,formula,params,grade=''):
            cid=f'{pid}-{kind}-{part}'
            assert qty>0
            cs.append(dict(project_id=pid,component_id=cid,kind=kind,part=part,grade=grade,quantity=str(qty),unit=unit,formula=formula,parameters=json.dumps(params,sort_keys=True,separators=(',',':')),quantity_basis='ExplicitHypotheticalGeometry',measurement_basis='net_geometric_scope'))
        v=D(10**9);a=D(10**6)
        for part,n,x,y,z in [('slab',floors,L,W,t),('beam_x',floors*bx,clear,b,depth-t),('beam_y',floors*by,clear,b,depth-t),('column',floors*ncol,c,c,h-t)]:
            add('concrete',part,D(n*x*y*z)/v,'m3','count*length*width*depth/1e9',dict(n=n,x=x,y=y,z=z))
        # Contact surface partition: slab soffit excludes beam/column plan; column side excludes beam ends.
        add('formwork','slab',D(floors*(L*W-ncol*c*c-(bx+by)*clear*b+2*(L+W)*t))/a,'m2','floors*(gross soffit-column footprints-beam footprints+slab edge)/1e6',dict(floors=floors,L=L,W=W,ncol=ncol,c=c,beams=bx+by,clear=clear,b=b,t=t))
        for part,n in [('beam_x',bx),('beam_y',by)]:
            add('formwork',part,D(floors*n*clear*(b+2*(depth-t)))/a,'m2','floors*count*clear*(bottom+2*drop)/1e6',dict(floors=floors,n=n,clear=clear,b=b,drop=depth-t))
        add('formwork','column',D(floors*(ncol*4*c*(h-t)-2*(bx+by)*b*(depth-t)))/a,'m2','floors*(column sides-beam end contact)/1e6',dict(floors=floors,ncol=ncol,c=c,height=h-t,beams=bx+by,b=b,drop=depth-t))
        def bars(part,n,length,grade,details):
            mass=dec(S['mass_document']['kg_per_m'][grade])
            add('rebar',part,D(n*length)/1000*mass,'kg','count*cut_length_mm/1000*nominal_kg_per_m',dict(count=n,length_mm=length,kg_per_m=str(mass),**details),grade)
        cover=45;stock=12000;lap=600
        for part,length,width in [('slab_x',L,W),('slab_y',W,L)]:
            run=length-2*cover;pieces=max(1,ceil(run-lap,stock-lap));n=floors*2*(ceil(width-2*cover,sp)+1)
            bars(part,n,run+(pieces-1)*lap,'D13',dict(run_mm=run,stock_mm=stock,assumed_lap_mm=lap,pieces_per_run=pieces,spacing_mm=sp,layers=2))
        for part,n in [('beam_x',bx),('beam_y',by)]:
            bars(part,floors*n*beam_bars,clear,'D19',dict(bars_per_member=beam_bars,member_count=floors*n,ends='straight clear segment; anchorage excluded'))
            bars(part+'_ties',floors*n*(ceil(clear,150)+1),2*((b-2*cover)+(depth-2*cover))+260,'D13',dict(spacing_mm=150,assumed_hooks_mm=260,member_count=floors*n))
        bars('column',floors*ncol*column_bars,h,'D19',dict(bars_per_member=column_bars,member_count=floors*ncol,ends='straight story segment; anchorage and column laps excluded'))
        bars('column_ties',floors*ncol*(ceil(h-t,150)+1),4*(c-2*cover)+260,'D13',dict(spacing_mm=150,assumed_hooks_mm=260,member_count=floors*ncol))
        components+=cs
        totals={'concrete_m3':D(0),'rebar_kg':D(0),'formwork_m2':D(0),'selected_direct_amount':D(0)}
        for x in cs:
            kind=x['kind'];grade=x['grade'];key='rebar_'+grade if kind=='rebar' else kind
            price=S['rates'][key];qty=rounded(dec(x['quantity']),'.001')
            totals[{'concrete':'concrete_m3','rebar':'rebar_kg','formwork':'formwork_m2'}[kind]]+=qty
            modes=[('material_charge',price['material'],True),('installation_and_auxiliary',price['ancillary'],False)] if kind!='formwork' else [('combined_formwork_reference',price['total'],False)]
            for scope,rate,physical in modes:
                amount=rounded(qty*dec(rate),'.01')
                lines.append(dict(project_id=pid,line_id=x['component_id']+'-'+scope,component_id=x['component_id'],item=kind,part=x['part'],spec='f_c_280kgf_cm2' if kind=='concrete' else ('SD280 D13' if grade=='D13' else 'SD420 D19') if kind=='rebar' else '甲種模板 civil proxy',scope=scope,unit=x['unit'],quantity=str(qty),unit_price_ntd=rate,amount_ntd=str(amount),count_in_core_material_quantity=physical,price_basis=key,price_region=S['region'],price_document_date=S['document_date'],price_status='PUBLIC_BUDGET_PROXY',origin='SYNTHETIC'))
                totals['selected_direct_amount']+=amount
        truth.append(dict(project_id=pid,**{k:str(v) for k,v in totals.items()}))
    for name,data in [('projects.csv',projects),('components.csv',components),('boq.csv',lines),('truth.csv',truth)]:emit(out/name,data)
    (out/'sources.json').write_bytes((ROOT/'sources.json').read_bytes())
    manifest={'origin':'SYNTHETIC','classification':'PARTIAL_RC_TAKEOFF_PUBLIC_PRICE_PROXY','engineering_validated':False,'history_eligible':False,'projects':len(projects),'components':len(components),'boq_lines':len(lines),'sha256':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(out.iterdir())}}
    (out/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(manifest,ensure_ascii=False))
if __name__=='__main__':generate(sys.argv[1])
