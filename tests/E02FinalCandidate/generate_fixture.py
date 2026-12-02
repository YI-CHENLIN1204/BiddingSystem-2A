# R28 fresh prespecified stress sample; R26 geometry family, new IDs and rate noise.
# No real data; no threshold fitting.
import csv, hashlib, random, sys
from pathlib import Path
from fractions import Fraction as F
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=False)
rng=random.Random(2026120302);projects=[];boq=[];truth=[]
for use in ('residential','factory'):
    for index in range(120):
        pair=f'{use}-{index+601:03d}'
        nx=rng.randint(2,6);ny=rng.randint(2,5);sx=rng.choice([4500,5500,6500,7500,8500]);sy=rng.choice([4500,5500,6500,7500,8500]);floors=rng.randint(3,12) if use=='residential' else rng.randint(1,3)
        area=F(nx*sx*ny*sy*floors,10**6);site=F(nx*sx*ny*sy,10**6)*rng.choice([F(3,2),F(2),F(5,2),F(3)])
        city=rng.choice(['A','B','C']);date=f'{2018+index//20:04d}-{1+(index%20)//2:02d}-01';h=rng.choice([3000,3300,3600]) if use=='residential' else rng.choice([4200,4800,5400]); year=2018+index//20
        # Fixed synthetic price trend, distinct rates by scope and material shock in 2021+.
        rates=[round(2500*1.04**(year-2018)*(1.12 if year>=2021 else 1),2),round(600*1.03**(year-2018),2),round(30*1.06**(year-2018)*(1.12 if year>=2021 else 1),2),round(8*1.03**(year-2018),2)]
        rates=[round(r*rng.uniform(.92,1.08),2) for r in rates]
        for variant in ('A','B'):
            pid=f'{pair}-{variant}';slab,bw,bd,cw,bars_c,bars_b,spacing=(rng.choice([130,150,170]),rng.choice([250,300,350]),rng.choice([400,450,500]),rng.choice([400,450,500]),rng.choice([6,8,10]),rng.choice([4,6]),rng.choice([180,200,220])) if variant=='A' else (rng.choice([180,200,220]),rng.choice([350,400,450]),rng.choice([550,600,650]),rng.choice([550,600,650]),rng.choice([10,12,14]),rng.choice([6,8]),rng.choice([130,150,170]))
            projects.append(dict(project_id=pid,pair_id=pair,project_type=use,structure='RC',city=city,total_floor_area=str(float(area)),site_area=str(float(site)),ground_floors=floors,basement_floors=0,start_date=date,scenario=variant,split='controlled_only',origin='SYNTHETIC'))
            L=nx*sx;W=ny*sy
            shapes=[('slab',floors,L,W,slab),('beam_x',floors*nx*(ny+1),sx-cw,bw,bd-slab),('beam_y',floors*ny*(nx+1),sy-cw,bw,bd-slab),('column',floors*(nx+1)*(ny+1),cw,cw,h-slab)]
            schedules=[('slab_x',floors*(W//spacing+1),L,995),('slab_y',floors*(L//spacing+1),W,995),('beam_x',floors*nx*(ny+1)*bars_b,sx-cw,1580),('beam_y',floors*ny*(nx+1)*bars_b,sy-cw,1580),('column',floors*(nx+1)*(ny+1)*bars_c,h-slab,2230)]
            cv=sum((F(count*x*y*z,10**9) for _,count,x,y,z in shapes),F(0))
            rw=sum((F(count*length*mass,10**6) for _,count,length,mass in schedules),F(0))
            total=F(0)
            for (kind,qty,unit,scope),rate in zip([('concrete_supply',cv,'m3','material'),('concrete_labor',cv,'m3','labor'),('rebar_supply',rw,'kg','material'),('rebar_labor',rw,'kg','labor')],rates):
                amount=qty*F(str(rate));total+=amount
                boq.append(dict(project_id=pid,item=kind,scope=scope,unit=unit,quantity=str(float(qty)),unit_price=rate,amount=str(float(amount))))
            truth.append(dict(project_id=pid,concrete_m3=str(float(cv)),rebar_kg=str(float(rw)),selected_scope_amount=str(float(total))))
hist_ids={p['project_id'] for p in projects if int(p['start_date'][:4])<=2021 and p['scenario']==('A' if int(p['pair_id'].split('-')[1])%2 else 'B')}
assert len(hist_ids)==160
for name,rows in [('projects.csv',projects),('boq.csv',boq),('truth.csv',truth),('history_boq.csv',[b for b in boq if b['project_id'] in hist_ids])]:
    with (out/name).open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n');w.writeheader();w.writerows(rows)
    print(name,hashlib.sha256((out/name).read_bytes()).hexdigest())
print('Fresh seeded fixture generated; fresh R26-family geometry and project rate noise, synthetic only')
