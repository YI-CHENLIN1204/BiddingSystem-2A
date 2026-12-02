"""R27: empirical best achievable MAPE given indistinguishable paired inputs.
Not a deployable predictor; uses holdout truths only for bound computation."""
import csv,hashlib,json,math,random,statistics,sys
from collections import defaultdict
from pathlib import Path
root=Path(sys.argv[1])
def locate(n):
    p=list(root.rglob(n));assert len(p)==1,(n,p);return p[0]
hashes={"projects.csv":"5005915299c9e6d2366e4b0ced5350c3cea960e721313aecdea9275d6c76b820","boq.csv":"ffe3f8c63d37b947d2bea4835966e111cbabf7f99ba413098c4704a4f9dd7c4a","truth.csv":"3552d8e64182b5b386c4191d41e0c2cf1668203a9964d613d34034c6bfcca06b"}
for n,h in hashes.items():assert hashlib.sha256(locate(n).read_bytes()).hexdigest()==h,n
def read(n):
    with locate(n).open(encoding="utf-8") as f:return list(csv.DictReader(f))
projects={x["project_id"]:x for x in read("projects.csv")}
truth={x["project_id"]:[float(x[k]) for k in ("concrete_m3","rebar_kg","selected_scope_amount")] for x in read("truth.csv")}
test={k:x for k,x in projects.items() if int(x["start_date"][:4])>=2022}
data=json.loads(locate("e02-r26-summary.json").read_text())["rows"]
actual=json.loads(locate("e02-r26-current.json").read_text())
m={(o["Id"],o["Scope"],o["Method"]):o for o in actual}
assert len(test)==160 and len(data)==480 and len(m)==len(actual)==960
assert {(x["id"],x["scope"]) for x in data}=={(i,k) for i in test for k in range(3)}
fields=("project_type","structure","city","total_floor_area","site_area","ground_floors","basement_floors","start_date")
groups=defaultdict(list)
for r in data:
    x=test[r["id"]]; k=r["scope"];assert r["pair"]==x["pair_id"] and r["use"]==x["project_type"]
    assert math.isclose(r["truth"],truth[r["id"]][k],rel_tol=1e-12) and r["truth"]>0
    for method in ("A","C"):
        o=m[(r["id"],k,method)]
        assert [o["Lo"],o["Mid"],o["Hi"]]==r[method]
    groups[(r["pair"],k)].append(r)
assert len(groups)==240
out=[]
for (pair,k),rs in groups.items():
    assert len(rs)==2 and {test[r["id"]]["scenario"] for r in rs}=={"A","B"}
    assert len({tuple(test[r["id"]][f] for f in fields) for r in rs})==1
    for method in ("A","C","D","Dstep"):assert rs[0][method]==rs[1][method]
    a,b=sorted(r["truth"] for r in rs)
    # For positive a<=b, minimize (|p-a|/a+|p-b|/b)/2.
    # Derivative inside [a,b] is (1/a-1/b)/2>=0; hence optimum at a.
    floor=50*(1-a/b)
    errors=lambda p:50*(abs(p/a-1)+abs(p/b-1))
    assert math.isclose(errors(a),floor,abs_tol=1e-10)
    assert all(errors(p)+1e-9>=floor for p in (0,a,b,(a+b)/2,*[rs[0][v][1] for v in ("A","C","D","Dstep")]))
    # Minimax per-scenario APE for common prediction is harmonic mean;
    # this is a DIFFERENT objective, not the average MAPE lower bound.
    minimax=100*(b-a)/(b+a)
    out.append(dict(pair=pair,scope=k,use=rs[0]["use"],year=rs[0]["year"],lo=a,hi=b,oracle=floor,minimax=minimax,ratio=b/a,**{v:errors(rs[0][v][1]) for v in ("A","C","D","Dstep")}))
def ci(xs,seed=2026120301):
    rng=random.Random(seed)
    vals=sorted(statistics.mean(rng.choices(xs,k=len(xs))) for _ in range(5000))
    return [vals[124],vals[4874]]
summary=[]
for k in range(3):
    for label in ("all","residential","factory","2022","2023"):
        r=[x for x in out if x["scope"]==k and (label=="all" or x["use"]==label or str(x["year"])==label)]
        fs=[x["oracle"] for x in r]; mm=[x["minimax"] for x in r]
        result=dict(scope=k,label=label,groups=len(r),oracle=statistics.mean(fs),oracle_ci=ci(fs),oracle_gt15=sum(v>15 for v in fs),oracle_gt20=sum(v>20 for v in fs),minimax=statistics.mean(mm),minimax_gt15=sum(v>15 for v in mm),ratio_median=statistics.median(x["ratio"] for x in r),**{v:statistics.mean(x[v] for x in r) for v in ("A","C","D","Dstep")})
        result["gap_C"]=result["C"]-result["oracle"]
        summary.append(result);print("R27 "+json.dumps(result))
Path("e02-r27-oracle.json").write_text(json.dumps(dict(summary=summary,pairs=out),indent=2))
print("R27 COMPLETE: 240 paired scope groups verified; empirical oracle only, no new predictions or production changes")
