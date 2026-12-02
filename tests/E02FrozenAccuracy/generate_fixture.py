# Reproduce original R10 synthetic project/BOQ/truth CSV bytes, no real data.
import csv, hashlib, random, sys
from pathlib import Path
from fractions import Fraction as F
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=False)
rng=random.Random(20261202);projects=[];boq=[];truth=[]
for use in ('residential','factory'):
    for index in range(60):
        pair=f'{use}-{index+1:03d}'
        nx=rng.randint(2,5);ny=rng.randint(2,4);sx=rng.choice([5000,6000,7000]);sy=rng.choice([5000,6000,7000]);floors=rng.randint(2,10) if use=='residential' else rng.randint(1,4)
        area=F(nx*sx*ny*sy*floors,10**6);site=F(nx*sx*ny*sy,10**6)*2
        city=rng.choice(['A','B','C']);date=f'{2018+index//10:04d}-{1+index%10:02d}-01';h=3300 if use=='residential' else 4200
        for variant in ('A','B'):
            pid=f'{pair}-{variant}';slab,bw,bd,cw,bars_c,bars_b,spacing=(150,300,450,450,8,4,200) if variant=='A' else (200,350,600,600,12,6,150)
            projects.append(dict(project_id=pid,pair_id=pair,project_type=use,structure='RC',city=city,total_floor_area=str(float(area)),site_area=str(float(site)),ground_floors=floors,basement_floors=0,start_date=date,scenario=variant,split='controlled_only',origin='SYNTHETIC'))
            L=nx*sx;W=ny*sy
            shapes=[('slab',floors,L,W,slab),('beam_x',floors*nx*(ny+1),sx-cw,bw,bd-slab),('beam_y',floors*ny*(nx+1),sy-cw,bw,bd-slab),('column',floors*(nx+1)*(ny+1),cw,cw,h-slab)]
            schedules=[('slab_x',floors*(W//spacing+1),L,995),('slab_y',floors*(L//spacing+1),W,995),('beam_x',floors*nx*(ny+1)*bars_b,sx-cw,1580),('beam_y',floors*ny*(nx+1)*bars_b,sy-cw,1580),('column',floors*(nx+1)*(ny+1)*bars_c,h-slab,2230)]
            cv=sum((F(count*x*y*z,10**9) for _,count,x,y,z in shapes),F(0))
            rw=sum((F(count*length*mass,10**6) for _,count,length,mass in schedules),F(0))
            total=F(0)
            for kind,qty,unit,scope,rate in [('concrete_supply',cv,'m3','material',2500),('concrete_labor',cv,'m3','labor',600),('rebar_supply',rw,'kg','material',30),('rebar_labor',rw,'kg','labor',8)]:
                amount=qty*rate;total+=amount
                boq.append(dict(project_id=pid,item=kind,scope=scope,unit=unit,quantity=str(float(qty)),unit_price=rate,amount=str(float(amount))))
            truth.append(dict(project_id=pid,concrete_m3=str(float(cv)),rebar_kg=str(float(rw)),selected_scope_amount=str(float(total))))
for name,rows,expected in [('projects.csv',projects,'3a04ddad5e82e10847f80c17b22fd33b630e751773561e9a5c0051bb09740bca'),('boq.csv',boq,'19dd0d7baad4d5f95be6fb3c55ae1c164db16f021405801a8d815199431b11fa'),('truth.csv',truth,'fa4909d396b19d94cdecfa697860abbc0f82f4d82492f4a361f1c948d1bfa21a')]:
    with (out/name).open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n');w.writeheader();w.writerows(rows)
    assert hashlib.sha256((out/name).read_bytes()).hexdigest()==expected,name
print('R10 frozen CSV hashes PASS: 3/3')
