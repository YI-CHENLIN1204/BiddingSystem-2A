# R26 frozen candidates. Only A/C execute C#; D/Dstep are independent Python baselines.
import csv,json,math,random,statistics,sys
from pathlib import Path
from datetime import date,timedelta
from collections import defaultdict
d=Path(sys.argv[1])
def read(n):
    with (d/n).open(encoding="utf-8") as f:return list(csv.DictReader(f))
p={x["project_id"]:x for x in read("projects.csv")}
truth={x["project_id"]:[float(x[k]) for k in ("concrete_m3","rebar_kg","selected_scope_amount")] for x in read("truth.csv")}
train=[x for x in p.values() if date.fromisoformat(x["start_date"]).year<=2021 and x["scenario"]==("A" if int(x["pair_id"].split("-")[1])%2 else "B")]
test=[x for x in p.values() if date.fromisoformat(x["start_date"]).year>=2022]
assert len(train)==len(test)==160 and not {x["pair_id"] for x in train}&{x["pair_id"] for x in test}
obs=json.loads(Path(sys.argv[2]).read_text()); m={(o["Id"],o["Scope"],o["Method"]):o for o in obs}
assert len(obs)==len(m)==960 and set(m)=={(x["project_id"],k,v) for x in test for k in range(3) for v in ("A","C")}
def q(xs,f,step=False):
    a=sorted(xs)
    if step:return a[max(0,math.ceil(len(a)*f)-1)]
    i=(len(a)-1)*f;j=int(i);return a[j]+(a[min(j+1,len(a)-1)]-a[j])*(i-j)
rows=[]
for x in test:
    pid=x["project_id"]; ar=float(x["total_floor_area"])
    elig=[z for z in train if z["project_type"]==x["project_type"] and z["structure"]==x["structure"] and date.fromisoformat(z["start_date"])+timedelta(days=31)<date.fromisoformat(x["start_date"])]
    assert len(elig)==80
    for k in range(3):
        y=truth[pid][k]; assert y>0
        a,c=[m[(pid,k,v)] for v in ("A","C")]
        assert all(math.isclose(o["Truth"],y,rel_tol=1e-10) and o["Mid"] is not None for o in (a,c))
        den=[truth[z["project_id"]][k]/float(z["total_floor_area"]) for z in elig]
        rows.append(dict(id=pid,pair=x["pair_id"],use=x["project_type"],year=int(x["start_date"][:4]),scope=k,truth=y,A=[a["Lo"],a["Mid"],a["Hi"]],C=[c["Lo"],c["Mid"],c["Hi"]],D=[q(den,f)*ar for f in (.15,.5,.85)],Dstep=[round(q(den,f,True)*ar,2) for f in (.15,.5,.85)]))
def metrics(rs,v):
    e=[r[v][1]-r["truth"] for r in rs]
    return dict(n=len(rs),estimated=len(rs),coverage=100,mape=statistics.mean(abs(a)/r["truth"]*100 for a,r in zip(e,rs)),mae=statistics.mean(map(abs,e)),rmse=math.sqrt(statistics.mean(a*a for a in e)),interval=100*statistics.mean(r[v][0]<=r["truth"]<=r[v][2] for r in rs),bias=statistics.mean(a/r["truth"]*100 for a,r in zip(e,rs)))
def diff(rs,v,ref):
    g=defaultdict(list)
    for r in rs:g[r["pair"]].append(100*(abs(r[v][1]/r["truth"]-1)-abs(r[ref][1]/r["truth"]-1)))
    ds=[statistics.mean(z) for z in g.values()];rng=random.Random(2026120208);b=[statistics.mean(rng.choices(ds,k=len(ds))) for _ in range(5000)]
    return dict(delta=statistics.mean(ds),ci=[q(b,.025),q(b,.975)],groups=len(ds))
summary=[]
for k in range(3):
    for label in ("all","residential","factory","2022","2023"):
        rs=[r for r in rows if r["scope"]==k and (label=="all" or r["use"]==label or str(r["year"])==label)]
        result=dict(scope=k,label=label,**{v:metrics(rs,v) for v in ("A","C","D","Dstep")})
        if label=="all":
            result["paired"]={v+"-"+ref:diff(rs,v,ref) for v,ref in (("C","A"),("Dstep","A"),("C","D"),("Dstep","D"),("A","D"))}
        summary.append(result);print("R26 "+json.dumps(result))
Path("e02-r26-summary.json").write_text(json.dumps(dict(summary=summary,rows=rows),indent=2))
print("R26 COMPLETE; new synthetic stress distribution; no real-world claim or candidate retuning")
