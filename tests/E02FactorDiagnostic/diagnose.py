"""E02-R25: reuse frozen R24 artifact; no C# rerun or parameter search."""
import csv, hashlib, json, math, statistics, sys
from collections import defaultdict
from datetime import date, timedelta
from pathlib import Path
root=Path(sys.argv[1])
def locate(name):
    matches=list(root.rglob(name))
    assert len(matches)==1,(name,matches)
    return matches[0]
hashes={"projects.csv":"afa92bb6a5aae2369af4389d47acb3a5df38dee8e339e4c2764a48478d5afac4","boq.csv":"ba1fe9422aa92a59ae402189dfda3b2fa79946eba0bcf6b50d120c5435b3bb7c","truth.csv":"e7b053ce707309aa2117dd6d347a269692e79fd2a8245d6777b98871f07ecdad"}
for name,expected in hashes.items():
    assert hashlib.sha256(locate(name).read_bytes()).hexdigest()==expected,name
def csvrows(name):
    with locate(name).open(encoding="utf-8") as f:return list(csv.DictReader(f))
p={x["project_id"]:x for x in csvrows("projects.csv")}
truth={x["project_id"]:[float(x[k]) for k in ("concrete_m3","rebar_kg","selected_scope_amount")] for x in csvrows("truth.csv")}
train=[x for x in p.values() if date.fromisoformat(x["start_date"]).year<=2021 and x["scenario"]==("A" if int(x["pair_id"].split("-")[1])%2 else "B")]
obs=json.loads(locate("e02-r24-current.json").read_text())
previous=json.loads(locate("e02-r24-summary.json").read_text())["rows"]
prior={(r["id"],r["scope"]):r for r in previous}
assert len(train)==160 and len(obs)==len(prior)==480
assert len({(r["Id"],r["Scope"]) for r in obs})==480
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
rows=[];bad=[];maxdiff=0;cache={}
for o in obs:
    t=p[o["Id"]];k=o["Scope"];r=prior[(o["Id"],k)]
    assert o["Mid"] is not None and o["References"]==8 and r["baseline"] is not None
    assert math.isclose(o["Truth"],r["truth"],rel_tol=1e-10)
    if t["pair_id"] not in cache:
        eligible=[(z,*score(t,z),i) for i,z in enumerate(train) if z["project_type"]==t["project_type"] and z["structure"]==t["structure"] and day(z)+timedelta(days=31)<day(t) and z["pair_id"]!=t["pair_id"]]
        eligible.sort(key=lambda z:(-z[1],-z[2],z[3]))
        cache[t["pair_id"]]=eligible
    eligible=cache[t["pair_id"]]
    assert len(eligible)==r["baseline_refs"]==80
    vals=[(truth[z["project_id"]][k]/area(z),w) for z,sc,w,i in eligible]
    a=predict(vals[:8],area(t),"weighted")
    actual=[o["Lo"],o["Mid"],o["Hi"]]
    delta=max(abs(x-y) for x,y in zip(a,actual));maxdiff=max(maxdiff,delta)
    if delta>.021:bad.append((o["Id"],k,a,actual))
    rows.append(dict(id=o["Id"],pair=t["pair_id"],use=t["project_type"],scope=k,truth=o["Truth"],A=actual,B=predict(vals[:8],area(t),"linear"),C=predict(vals,area(t),"weighted"),D=[r["baseline_lo"],r["baseline"],r["baseline_hi"]],Bstep=predict(vals[:8],area(t),"step"),Dstep=predict(vals,area(t),"step")))
print("R25 REPRO "+json.dumps(dict(n=len(rows),mismatches=len(bad),max_abs_diff=maxdiff,examples=bad[:3])))
assert not bad,"A reconstruction differs from R24; stop causal attribution"
def stats(rs,key):
    es=[r[key][1]-r["truth"] for r in rs]
    return dict(n=len(rs),mape=statistics.mean(abs(e)/r["truth"]*100 for e,r in zip(es,rs)),mae=statistics.mean(map(abs,es)),rmse=math.sqrt(statistics.mean(e*e for e in es)),interval=100*statistics.mean(r[key][0]<=r["truth"]<=r[key][2] for r in rs))
summary=[]
for k in range(3):
    for use in ("all","residential","factory"):
        rs=[r for r in rows if r["scope"]==k and (use=="all" or r["use"]==use)]
        result=dict(scope=k,use=use,**{key:stats(rs,key) for key in ("A","B","C","D","Bstep","Dstep")})
        m=lambda key:result[key]["mape"]
        result["selection_weighted"]=m("C")-m("A")
        result["selection_equal_step"]=m("Dstep")-m("Bstep")
        result["weights_top8"]=m("Bstep")-m("A")
        result["weights_all"]=m("Dstep")-m("C")
        result["quantile_top8"]=m("B")-m("Bstep")
        result["quantile_all"]=m("D")-m("Dstep")
        summary.append(result)
        print("R25 "+json.dumps(result))
Path("e02-r25-diagnostic.json").write_text(json.dumps(dict(summary=summary,rows=rows),indent=2))
print("R25 COMPLETE; previously observed synthetic cohort; no tuning or generalization claim")
