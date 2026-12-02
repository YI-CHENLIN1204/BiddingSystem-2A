# Prespecified all-eligible same-use/structure density baseline; never tunes current service.
import csv, json, math, random, statistics, sys
from pathlib import Path
from datetime import date, timedelta
from collections import defaultdict
d=Path(sys.argv[1])
def read(name):
    with (d/name).open(encoding="utf-8") as f: return list(csv.DictReader(f))
p={x["project_id"]:x for x in read("projects.csv")}
truth={x["project_id"]:[float(x[k]) for k in ("concrete_m3","rebar_kg","selected_scope_amount")] for x in read("truth.csv")}
train=[x for x in p.values() if date.fromisoformat(x["start_date"]).year<=2021 and x["scenario"]==("A" if int(x["pair_id"].split("-")[1])%2 else "B")]
test=[x for x in p.values() if date.fromisoformat(x["start_date"]).year>=2022]
assert len(train)==len(test)==160
assert not set(x["pair_id"] for x in train)&set(x["pair_id"] for x in test)
obs=json.loads(Path(sys.argv[2]).read_text())
assert len(obs)==480 and len({(x["Id"],x["Scope"]) for x in obs})==480
assert {x["Id"] for x in obs}=={x["project_id"] for x in test}
def quantile(xs,q):
    a=sorted(xs); i=(len(a)-1)*q; lo=int(i)
    return a[lo]+(a[min(lo+1,len(a)-1)]-a[lo])*(i-lo)
def stats(rows,key):
    ok=[r for r in rows if r[key] is not None]
    errs=[r[key]-r["truth"] for r in ok]
    return dict(n=len(rows),estimated=len(ok),coverage=100*len(ok)/len(rows),mape=statistics.mean(abs(e)/r["truth"]*100 for e,r in zip(errs,ok)) if ok else None,mae=statistics.mean(map(abs,errs)) if ok else None,rmse=math.sqrt(statistics.mean(e*e for e in errs)) if ok else None,mdape=statistics.median(abs(e)/r["truth"]*100 for e,r in zip(errs,ok)) if ok else None,interval_coverage=100*sum(r[key+"_lo"]<=r["truth"]<=r[key+"_hi"] for r in ok)/len(ok) if ok else None)
rows=[]
for o in obs:
    x=p[o["Id"]]; k=o["Scope"]; y=truth[o["Id"]][k]
    assert math.isclose(y,float(o["Truth"]),rel_tol=1e-10)
    # C# fixture models closure=start+30 days; approved UTC at next day 00:00;
    # Taiwan midnight cutoff means approval must precede the target calendar date.
    eligible=[z for z in train if z["project_type"]==x["project_type"] and z["structure"]==x["structure"] and z["pair_id"]!=x["pair_id"] and date.fromisoformat(z["start_date"])+timedelta(days=31)<date.fromisoformat(x["start_date"])]
    dens=[truth[z["project_id"]][k]/float(z["total_floor_area"]) for z in eligible]
    area=float(x["total_floor_area"])
    lo,mid,hi=([quantile(dens,q)*area for q in (.15,.5,.85)] if len(dens)>=5 else [None]*3)
    rows.append(dict(id=o["Id"],pair=x["pair_id"],use=x["project_type"],scope=k,truth=y,current=o["Mid"],current_lo=o["Lo"],current_hi=o["Hi"],baseline=mid,baseline_lo=lo,baseline_hi=hi,baseline_refs=len(dens),current_refs=o["References"]))
summary=[]
for k in range(3):
    for use in ("all","residential","factory"):
        a=[r for r in rows if r["scope"]==k and (use=="all" or r["use"]==use)]
        common=[r for r in a if r["current"] is not None and r["baseline"] is not None]
        pair=defaultdict(list)
        for r in common: pair[r["pair"]].append(100*(abs(r["current"]/r["truth"]-1)-abs(r["baseline"]/r["truth"]-1)))
        # paired differences at engineering-group level (not 160 independent scenarios)
        ds=[statistics.mean(v) for v in pair.values()]
        rng=random.Random(2026120206)
        boots=sorted(statistics.mean(rng.choices(ds,k=len(ds))) for _ in range(5000)) if ds else []
        result=dict(scope=k,use=use,current=stats(a,"current"),baseline=stats(a,"baseline"),common_current=stats(common,"current") if common else None,common_baseline=stats(common,"baseline") if common else None,common_n=len(common),groups=len(ds),delta_mape=statistics.mean(ds) if ds else None,delta_ci=[quantile(boots,.025),quantile(boots,.975)] if ds else None)
        summary.append(result)
        print("R24 "+json.dumps(result,ensure_ascii=False))
Path("e02-r24-summary.json").write_text(json.dumps(dict(summary=summary,rows=rows),indent=2))
print("R24 comparison completed; synthetic only; current-minus-baseline positive means baseline lower error")
