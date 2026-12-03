"""D063 evidence inventory from regenerated source cohorts; no DB. No verified price invented."""
import csv,json,sys,subprocess,hashlib,collections
from pathlib import Path
from decimal import Decimal as D
root=Path.cwd();dest=Path(sys.argv[1]);dest.mkdir(parents=True,exist_ok=False)
def read(p,sep=','):
    with p.open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f,delimiter=sep))
def write(p,data):
    with p.open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(data[0]),lineterminator='\n');w.writeheader();w.writerows(data)
def run(path,*args):subprocess.run([sys.executable,str(path),*map(str,args)],check=True)
base=root/'tests/BoqEvidenceRegister'
rules={x['code']:x for x in read(base/'rules.psv','|')}
catalog=json.loads((root/'audit-factory/tools/graduation-synthetic/factory_material_catalog.json').read_text())
assert set(rules)=={x['material_code'] for x in catalog} and len(rules)==104
run(root/'audit-residential/tools/graduation-synthetic/generate_full_project_dataset.py','--count',300,'--seed',20261119,'--include-src','--include-extremes','--output',dest/'res')
run(root/'audit-factory/tools/graduation-synthetic/generate_factory_dataset.py','--output',dest/'fac')
run(root/'tests/TraceableRcBoq/generate.py',dest/'rc')
assert hashlib.sha256((dest/'rc/projects.csv').read_bytes()).hexdigest()=='913cc80c402a571c14ebf7634e12792b5d360c3b83b569ff72427dbc4cd06af5'
inventory=[]
for cohort in ('res','fac'):
    data=read(dest/cohort/'project_boq_rows.csv')
    groups=collections.Counter(x['material_code'] for x in data);train=collections.Counter(x['material_code'] for x in data if x['split']=='train')
    assert len(groups)==(100 if cohort=='res' else 67)
    for item in catalog:
        k=item['material_code']
        if cohort=='res' and not groups[k]:continue
        rule=rules[k];status=rule['prototype_status']
        # status applies only to proposed replacement geometry; old rows never promoted.
        if cohort=='fac' and not groups[k]:status='not_observed'
        inventory.append(dict(cohort=cohort,code=k,name=item['material_name'],unit=item['unit'],category=item['major_category'],observed_lines=groups[k],train_lines=train[k],old_evidence_status='WORKFLOW_ONLY' if groups[k] else 'NOT_OBSERVED',new_quantity_status=status,quantity_input_and_rule=rule['quantity_input_and_rule'],spec_and_pricing_inputs=rule['spec_and_pricing_inputs'],overlap_guard=rule['overlap_guard'],new_price_status='D062_PUBLIC_CIVIL_PROXY' if status=='partial' else 'UNMATCHED_PRICE',eligible_for_history=False,engineering_validated=False))
assert len(inventory)==204 and sum(int(x['observed_lines'])>0 for x in inventory)==167
write(dest/'evidence-register.csv',inventory)
# New pilot scope on frozen D062 geometry. Each row is a physical schedule, not a priced contract.
schedules=[];summary=[];projects=read(dest/'rc/projects.csv')
for p in projects:
    pid=p['project_id'];use=p['use'];nx=int(p['nx']);ny=int(p['ny']);f=int(p['floors']);span=D(p['span_mm'])/1000;c=D(p['column_mm'])/1000;h=D(p['story_height_mm'])/1000
    L=nx*span+c;W=ny*span+c;siteL=L+6;siteW=W+6
    gate=D(4 if use=='住宅' else 5)
    # Four planned boundary sides, gate included in selected 01564 length scope, split for tracing only.
    def add(code,element,unit,qty,spec,formula):
        assert qty>0
        schedules.append(dict(project_id=pid,element_id=pid+'-'+element,code=code,unit=unit,quantity=str(qty),spec=spec,calculation=formula,price_ntd='',amount_ntd='',price_status='UNMATCHED_PRICE',scope='HYPOTHETICAL_QUANTITY_ONLY',history_eligible=False))
    add('SYN-WORK-001','fence-north','m',siteL,'全阻隔式固定圍籬示意','siteL=buildingL+6m')
    add('SYN-WORK-001','fence-south','m',siteL-gate,'全阻隔式固定圍籬示意','siteL-gate_width')
    add('SYN-WORK-001','gate-south','m',gate,'同圍籬計價範圍大門','specified gate width')
    for side in ('east','west'):add('SYN-WORK-001','fence-'+side,'m',siteW,'全阻隔式固定圍籬示意','siteW=buildingW+6m')
    # one opening allocation per external bay; ground south bay(s) reserved for entrance/rolling door.
    for floor in range(1,f+1):
        for side,n in [('north',nx),('south',nx),('east',ny),('west',ny)]:
            for i in range(n):
                reserved=floor==1 and side=='south' and (i==0 or (use=='廠房' and i==n-1))
                ident=f'opening-{floor}-{side}-{i}'
                if reserved:
                    if use=='廠房':add('FAC-ROLLING-DOOR',ident,'樘',D(1),'3000x3000mm電動捲門示意','one specified ground bay')
                    # residential entry intentionally excluded: no verified spec, not zero.
                else:add('SYN-WORK-060',ident,'樘',D(1),'1200x1200mm固定玻璃窗示意；框料/玻璃性能待定','one specified exterior bay')
    for corner in ('NE','NW','SE','SW'):
        add('SYN-WORK-072','pipe-'+corner,'m',h*f,'四角垂直雨水立管示意；管徑待定；不含落水頭及地下段','story_height*floors')
    subset=[x for x in schedules if x['project_id']==pid]
    for code in sorted({x['code'] for x in subset}):
        group=[x for x in subset if x['code']==code]
        summary.append(dict(project_id=pid,code=code,unit=group[0]['unit'],quantity=str(sum(D(x['quantity']) for x in group)),source_elements=len(group),price_ntd='',amount_ntd='',price_status='UNMATCHED_PRICE',history_eligible=False))
write(dest/'pilot-elements.csv',schedules);write(dest/'pilot-quantity.csv',summary)
counts=collections.Counter(x['new_quantity_status'] for x in inventory if int(x['observed_lines'])>0)
report=dict(catalog_codes=104,cohort_records=len(inventory),observed_cohort_records=167,unobserved_factory_records=37,old_observed_lines=sum(int(x['observed_lines']) for x in inventory),observed_status_counts=dict(counts),pilot_projects=len(projects),pilot_elements=len(schedules),pilot_quantity_rows=len(summary),priced_pilot_rows=0,history_eligible=False,sha256={n:hashlib.sha256((dest/n).read_bytes()).hexdigest() for n in ['evidence-register.csv','pilot-elements.csv','pilot-quantity.csv']})
(dest/'summary.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('D063 REGISTER '+json.dumps(report,ensure_ascii=False))
