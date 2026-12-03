"""D064 explicit geometry, evidence gates; consume frozen D062/D063 artifacts only."""
import csv,json,sys,hashlib
from pathlib import Path
from decimal import Decimal as D,ROUND_HALF_UP
core,pilot,out=map(Path,sys.argv[1:4]);out.mkdir(parents=True,exist_ok=False)
src=json.loads((Path(__file__).parent/'sources.json').read_text())
def read(path):
    with path.open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def write(name,data):
    with (out/name).open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(data[0]),lineterminator='\n');w.writeheader();w.writerows(data)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(core/'projects.csv')=='913cc80c402a571c14ebf7634e12792b5d360c3b83b569ff72427dbc4cd06af5'
assert sha(pilot/'pilot-elements.csv')=='796b1be39d060d484fe63662e1b21a2a95c3c6ea31a93be86960102ad23238e6'
assert sha(pilot/'pilot-quantity.csv')=='a57cc7809be86c9ada9fb8a7daa84e5d2e941cb318fa6d0a3f2c4b1fc0c71c2b'
projects=read(core/'projects.csv');old=read(pilot/'pilot-quantity.csv');assert len(old)==336 and all(x['price_ntd']==x['amount_ntd']=='' for x in old)
openings={x['element_id']:x for x in read(pilot/'pilot-elements.csv') if x['code'] in ('SYN-WORK-060','FAC-ROLLING-DOOR')}
components=[];lines=[];totals=[];missing=[]
def q(v):return v.quantize(D('.001'),rounding=ROUND_HALF_UP)
def money(v):return v.quantize(D('.01'),rounding=ROUND_HALF_UP)
for p in projects:
    pid=p['project_id'];factory=p['use']=='廠房';nx=int(p['nx']);ny=int(p['ny']);f=int(p['floors'])
    span,c,h,beam=[D(p[k])/1000 for k in ('span_mm','column_mm','story_height_mm','beam_depth_mm')]
    # Explicit hypothetical isolated footing schedule; no load or soil bearing design.
    side,th=(D('1.8'),D('.5')) if p['design_variant']=='A' else (D('2.2'),D('.6'))
    blind_side=side+D('.2');blind_th=D('.1');cover=D('.6');pit_side=blind_side+D('.6')
    depth=cover+th+blind_th;assert pit_side<span
    cs=[]
    def add(code,part,unit,value,formula,params,price_key=''):
        assert value>0
        row=dict(project_id=pid,component_id=pid+'-'+part,code=code,unit=unit,quantity=str(value),formula=formula,parameters=json.dumps(params,sort_keys=True,separators=(',',':')),price_key=price_key,origin='SYNTHETIC',history_eligible=False)
        cs.append(row)
    for i in range(nx+1):
        for j in range(ny+1):
            key=f'F{i}-{j}'
            ex=pit_side**2*depth;bl=blind_side**2*blind_th;ft=side**2*th;ped=c*c*cover
            # Net in-place volume only; no bulking factor or assumption of reuse.
            add('EXCAVATION_NET',key+'-pit','m3',ex,'pit_side^2*depth',{'side':str(pit_side),'depth':str(depth)})
            add('BLINDING_175',key+'-blinding','m3',bl,'blinding_side^2*thickness',{'side':str(blind_side),'thickness':str(blind_th)},'blinding')
            add('FOOTING_280',key+'-footing','m3',ft,'footing_side^2*thickness',{'side':str(side),'thickness':str(th)},'foundation')
            add('PEDESTAL_280',key+'-pedestal','m3',ped,'column_side^2*height_below_grade',{'side':str(c),'height':str(cover)},'foundation')
            add('BACKFILL_NET',key+'-backfill','m3',ex-bl-ft-ped,'pit_volume-blinding-footing-pedestal',{'pit':str(ex),'blinding':str(bl),'footing':str(ft),'pedestal':str(ped)})
            add('FOUNDATION_FORM_CONTACT',key+'-formed-sides','m2',4*side*th+4*c*cover,'4*footing_side*thickness+4*pedestal_side*height',{'footing_side':str(side),'footing_th':str(th),'pedestal_side':str(c),'height':str(cover)})
    # Exterior infill only; one panel per clear bay, below beam. No interior partitions.
    for floor in range(1,f+1):
        for face,n in [('north',nx),('south',nx),('east',ny),('west',ny)]:
            for i in range(n):
                ident=f'opening-{floor}-{face}-{i}';op=openings.get(pid+'-'+ident)
                if op:
                    w,oh=(D(3),D(3)) if op['code']=='FAC-ROLLING-DOOR' else (D('1.2'),D('1.2'))
                else:
                    # Explicitly reserved residential entrance; no price or door quantity added.
                    assert not factory and floor==1 and face=='south' and i==0
                    w,oh=D('1.2'),D('2.1')
                width=span-c;height=h-beam;assert w<width and oh<height
                area=width*height-w*oh
                pars={'clear_width':str(width),'clear_height':str(height),'opening_width':str(w),'opening_height':str(oh),'wall_thickness':'0.15','opening_id':pid+'-'+ident}
                add('EXTERIOR_INFILL_NET','wall-'+ident,'m2',area,'clear_panel_area-opening_area',pars)
                # One distinct external coating surface, no layer cost or column/beam face assumed.
                add('EXTERIOR_WATERPROOF_NET','coat-'+ident,'m2',area,'same_net_wall_face_once',pars)
    components+=cs
    groups={}
    for x in cs:groups.setdefault((x['code'],x['unit'],x['price_key']),[]).append(x)
    priced=D(0);qty_by={}
    for (code,unit,key),rs in sorted(groups.items()):
        qty=q(sum(D(x['quantity']) for x in rs));qty_by[code]=str(qty)
        ids=';'.join(x['component_id'] for x in rs)
        if key:
            for mode in ('material','auxiliary'):
                rate=D(src['rates'][key][mode]);amount=money(qty*rate);priced+=amount
                lines.append(dict(project_id=pid,code=code,scope=mode,unit=unit,quantity=str(qty),component_ids=ids,unit_price_ntd=str(rate),amount_ntd=str(amount),price_status='PUBLIC_CIVIL_BUDGET_PROXY',count_in_core_material_quantity=mode=='material',history_eligible=False))
        else:
            lines.append(dict(project_id=pid,code=code,scope='quantity_only',unit=unit,quantity=str(qty),component_ids=ids,unit_price_ntd='',amount_ntd='',price_status='UNMATCHED_PRICE',count_in_core_material_quantity=False,history_eligible=False))
    # No full foundation or contract total. Explicit exclusions.
    for k in ('foundation_rebar','grade_beams','slab_on_grade','soil_support_dewatering','excavated_soil_transport','actual_fill_purchase','opening_lintels_anchors','roof_waterproofing','other_trades'):
        missing.append(dict(project_id=pid,scope=k,status='UNQUANTIFIED_NOT_ZERO',history_eligible=False))
    totals.append(dict(project_id=pid,**qty_by,selected_foundation_concrete_amount=str(priced),full_contract_total='',history_eligible=False))
write('components.csv',components);write('boq.csv',lines);write('selected-totals.csv',totals);write('excluded-scope.csv',missing)
report=dict(projects=len(projects),components=len(components),boq_rows=len(lines),priced_rows=sum(bool(x['unit_price_ntd']) for x in lines),unpriced_rows=sum(not x['unit_price_ntd'] for x in lines),exclusions=len(missing),old_pilot_priced_rows=0,history_eligible=False,sha256={n:sha(out/n) for n in ('components.csv','boq.csv','selected-totals.csv','excluded-scope.csv')})
(out/'summary.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('D064 '+json.dumps(report,ensure_ascii=False));print('EXAMPLE '+json.dumps(totals[0],ensure_ascii=False))
