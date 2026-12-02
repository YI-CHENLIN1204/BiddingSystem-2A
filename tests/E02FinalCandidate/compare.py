# R28 fixed A/C CSharp services, D/Dstep and price-only E/E0 research prototypes.
# All price forecasts consume eligible historical line rates only.
import csv,json,math,random,statistics,sys
from pathlib import Path
from datetime import date,timedelta
from collections import defaultdict
d=Path(sys.argv[1])
def read(n):
    with (d/n).open(encoding="utf-8") as f:return list(csv.DictReader(f))
p={x["project_id"]:x for x in read("projects.csv")}
train=[x for x in p.values() if date.fromisoformat(x["start_date"]).year<=2021 and x["scenario"]==("A" if int(x["pair_id"].split("-")[1])%2 else "B")]
test=[x for x in p.values() if date.fromisoformat(x["start_date"]).year>=2022]
assert len(train)==len(test)==160 and not {x["pair_id"] for x in train}&{x["pair_id"] for x in test}
history=defaultdict(list)
for row in read("history_boq.csv"):
    history[row["project_id"]].append(row)
assert set(history)=={x["project_id"] for x in train}
assert all(len(b)==4 and len({r["item"] for r in b})==4 and all(float(r["unit_price"])>0 for r in b) for b in history.values())
def day(x):return date.fromisoformat(x["start_date"])
def area(x):return float(x["total_floor_area"])
def score(t,z):
    a=30*max(0,1-abs(area(z)-area(t))/area(t))
    s=10*max(0,1-abs(float(z["site_area"])-float(t["site_area"]))/float(t["site_area"]))
    f=max(0,15-1.5*abs(int(z["ground_floors"])-int(t["ground_floors"]))-2.25*abs(int(z["basement_floors"])-int(t["basement_floors"])))
    c=10 if t["city"]==z["city"] else 0
    close=day(z)+timedelta(days=30)
    y=10*max(0,1-abs(day(t).year-close.year)/20)
    sc=round(25+a+s+f+y+c,2)
    w=sc/100 * .5**((day(t)-close).days/365.2425/3)
    return sc,w
def weighted(vals,q,weighted=True):
    ordered=sorted(vals,key=lambda x:x[0])
    threshold=sum(w if weighted else 1 for _,w in ordered)*q
    s=0
    for v,w in ordered:
        s+=w if weighted else 1
        if s>=threshold:return v
    return ordered[-1][0]
def linear(vals,q):
    a=sorted(v for v,_ in vals);i=(len(a)-1)*q;j=int(i)
    return a[j]+(a[min(j+1,len(a)-1)]-a[j])*(i-j)

def predict(vals,ar,method):
    return [round((linear(vals,q) if method=="linear" else weighted(vals,q,method=="weighted"))*ar,2) for q in (.15,.5,.85)]
def forecasts(eligible,target_year):
    rates=defaultdict(list)
    for z in eligible:
        yr=day(z).year
        assert yr<target_year
        for b in history[z["project_id"]]:rates[(b["item"],yr)].append(float(b["unit_price"]))
    annual={k:statistics.median(v) for k,v in rates.items()}
    forecast={}
    for item in sorted({k[0] for k in annual}):
        points=sorted((yr,math.log(v)) for (name,yr),v in annual.items() if name==item)
        assert len(points)==4 and all(len(rates[(item,yr)])>=5 for yr,_ in points)
        xm=statistics.mean(x for x,y in points);ym=statistics.mean(y for x,y in points)
        beta=sum((x-xm)*(y-ym) for x,y in points)/sum((x-xm)**2 for x,y in points)
        forecast[item]=math.exp(ym+beta*(target_year-xm))
    assert len(forecast)==4
    return annual,forecast
# No holdout labels/BOQ used while forming any Python prediction.
predictions={}
for x in test:
    pid=x["project_id"]; ar=area(x)
    elig=[z for z in train if z["project_type"]==x["project_type"] and z["structure"]==x["structure"] and day(z)+timedelta(days=31)<day(x)]
    assert len(elig)==80
    annual,forecast=forecasts(elig,day(x).year)
    vals=[[],[],[]]; adjusted=[]
    for z in elig:
        bs=history[z["project_id"]]; w=score(x,z)[1]; za=area(z)
        qty=[sum(float(b["quantity"]) for b in bs if b["scope"]=="material" and b["unit"]==unit) for unit in ("m3","kg")]
        amount=sum(float(b["amount"]) for b in bs)
        newamount=sum(float(b["amount"])*forecast[b["item"]]/annual[(b["item"],day(z).year)] for b in bs)
        for k,v in enumerate([*qty,amount]):vals[k].append((v/za,w))
        adjusted.append((newamount/za,w))
    for k in range(3):
        r=dict(D=predict(vals[k],ar,"linear"),Dstep=predict(vals[k],ar,"step"),C_reconstructed=predict(vals[k],ar,"weighted"))
        if k==2:r.update(E=predict(adjusted,ar,"weighted"),E0=predict(adjusted,ar,"linear"))
        predictions[(pid,k)]=r
assert len(predictions)==480
# Predictions fixed above; only now join holdout truth and C# observations.
truth={x["project_id"]:[float(x[k]) for k in ("concrete_m3","rebar_kg","selected_scope_amount")] for x in read("truth.csv")}
obs=json.loads(Path(sys.argv[2]).read_text());m={(o["Id"],o["Scope"],o["Method"]):o for o in obs}
assert len(obs)==len(m)==960 and set(m)=={(x["project_id"],k,v) for x in test for k in range(3) for v in ("A","C")}
rows=[]; maxdiff=0
for x in test:
    pid=x["project_id"]
    for k in range(3):
        y=truth[pid][k];assert y>0
        a,c=[m[(pid,k,v)] for v in ("A","C")]
        assert all(math.isclose(o["Truth"],y,rel_tol=1e-10) and o["Mid"] is not None for o in (a,c))
        r=predictions[(pid,k)]
        actual=[c["Lo"],c["Mid"],c["Hi"]]
        delta=max(abs(u-v) for u,v in zip(actual,r.pop("C_reconstructed")))
        maxdiff=max(maxdiff,delta);assert delta<=.021,(pid,k,delta)
        rows.append(dict(id=pid,pair=x["pair_id"],use=x["project_type"],year=day(x).year,scope=k,truth=y,A=[a["Lo"],a["Mid"],a["Hi"]],C=actual,**r))
print("R28 REPRO "+json.dumps(dict(rows=len(rows),max_abs_diff=maxdiff,training_boq_rows=sum(map(len,history.values())))))
def metrics(rs,v):
    e=[r[v][1]-r["truth"] for r in rs]
    return dict(n=len(rs),coverage=100,mape=statistics.mean(abs(a)/r["truth"]*100 for a,r in zip(e,rs)),mae=statistics.mean(map(abs,e)),rmse=math.sqrt(statistics.mean(a*a for a in e)),interval=100*statistics.mean(r[v][0]<=r["truth"]<=r[v][2] for r in rs),bias=statistics.mean(a/r["truth"]*100 for a,r in zip(e,rs)))
def diff(rs,v,ref):
    g=defaultdict(list)
    for r in rs:g[r["pair"]].append(100*(abs(r[v][1]/r["truth"]-1)-abs(r[ref][1]/r["truth"]-1)))
    ds=[statistics.mean(z) for z in g.values()];rng=random.Random(2026120303);b=sorted(statistics.mean(rng.choices(ds,k=len(ds))) for _ in range(5000))
    return dict(delta=statistics.mean(ds),ci=[b[124],b[4874]],groups=len(ds))
summary=[]
for k in range(3):
    methods=("A","C","D","Dstep") if k!=2 else ("A","C","D","Dstep","E","E0")
    for label in ("all","residential","factory","2022","2023"):
        rs=[r for r in rows if r["scope"]==k and (label=="all" or r["use"]==label or str(r["year"])==label)]
        result=dict(scope=k,label=label,**{v:metrics(rs,v) for v in methods})
        if label=="all":
            contrasts=[("C","A"),("C","D"),("Dstep","D")]
            if k==2:contrasts += [("E","A"),("E","C"),("E","D"),("E","E0"),("E0","D")]
            result["paired"]={v+"-"+ref:diff(rs,v,ref) for v,ref in contrasts}
        summary.append(result);print("R28 "+json.dumps(result))
Path("e02-r28-summary.json").write_text(json.dumps(dict(summary=summary,rows=rows),indent=2))
print("R28 COMPLETE; fixed candidate validation; synthetic only, no actual product modification")
