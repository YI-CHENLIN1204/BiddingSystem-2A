"""R06: R28 observed interval diagnostic plus independent line arithmetic evidence.
Only item rows explicitly defined as quantity * unit price; no actual product change.
"""
import csv,json,hashlib,math,statistics,sys,random
from collections import defaultdict
from decimal import Decimal as D,ROUND_HALF_UP
from pathlib import Path
root=Path(sys.argv[1])
def locate(n):
    p=list(root.rglob(n));assert len(p)==1,(n,p);return p[0]
hashes={"projects.csv":"978e0f39362ba4326e8656a3d223f3b7130df9f3c2748f5853bd42f64a37125d","boq.csv":"494685949c2f7b3c7c2482ba2385278e8f3c06500a17dae655baa2a9bd62808f","truth.csv":"ed7579a7b8a5d0bceb085186e68a994a3cdd809fd9d201c65d981a5693fc2602","history_boq.csv":"c98c08852ff40761ac8c8f7b456f68486f5f62a3243a4684c393f2bec4ce2062"}
for n,h in hashes.items():assert hashlib.sha256(locate(n).read_bytes()).hexdigest()==h,n
def read(n):
    with locate(n).open(encoding="utf-8") as f:return list(csv.DictReader(f))
p={x["project_id"]:x for x in read("projects.csv") if int(x["start_date"][:4])>=2022}
raw=defaultdict(list)
for b in read("boq.csv"):
    if b["project_id"] in p:raw[b["project_id"]].append(b)
ranges={(r["id"],r["scope"]):r for r in json.loads(locate("e02-r28-summary.json").read_text())["rows"]}
actual={(o["Id"],o["Scope"],o["Method"]):o for o in json.loads(locate("e02-r28-current.json").read_text())}
assert len(p)==len(raw)==160 and len(ranges)==480 and len(actual)==960
def money(x):return x.quantize(D(".01"),rounding=ROUND_HALF_UP)
def normalize(rows):
    return [dict(item=b["item"],scope=b["scope"],unit=b["unit"],qty=D(b["quantity"]),rate=D(b["unit_price"]),amount=money(D(b["amount"]))) for b in rows]
def obs(rows,k):
    if k==2:return sum(b["amount"] for b in rows)
    return sum(b["qty"] for b in rows if b["scope"]=="material" and b["unit"]==("m3" if k==0 else "kg"))
def relevant(b,k):
    return k==2 or (b["scope"]=="material" and b["unit"]==("m3" if k==0 else "kg"))
def integrity(rows,k):
    # Excludes subtotal, lump sum, explicit adjustments; fixture contains only multiplicative rows.
    return any(abs(b["amount"]-money(b["qty"]*b["rate"]))>D(".01") for b in rows if relevant(b,k))
def tier(value,rr):
    lo,mid,hi=map(lambda x:D(str(x)),rr)
    assert 0<lo<=mid<=hi
    excess=max((lo-value)/mid,(value-hi)/mid,D(0))
    return "Red" if excess>D(".10") else ("Yellow" if value<lo or value>hi else "Green")
factors=tuple(map(D,(".5",".7",".8",".9","1.1","1.2","1.3","1.5")))
output=[]
for pid,x in p.items():
    original=normalize(raw[pid]);assert len(original)==4
    assert not integrity(original,2)
    for k in range(3):
        r=ranges[(pid,k)]
        assert math.isclose(float(obs(original,k)),r["truth"],abs_tol=.025,rel_tol=1e-10)
        for v in ("A","C"):
            a=actual[(pid,k,v)];assert [a["Lo"],a["Mid"],a["Hi"]]==r[v]
        # Prior C candidate for expanded reference range; A remains actual current model.
        # E0 separately exploratory, price-only; no choosing best on this diagnostic.
        def add(kind,f,rows):
            value=obs(rows,k);bad=integrity(rows,k)
            levels={v:tier(value,r[v]) for v in ("A","C")}
            if k==2:levels["E0"]=tier(value,r["E0"])
            output.append(dict(id=pid,pair=x["pair_id"],use=x["project_type"],scope=k,kind=kind,factor=float(f),observed=float(value),arithmetic=bad,**levels))
        add("control",D(1),original)
        # Legitimate alternate commercial terms: same quantity, changed line rate with correct amount.
        # Only a separate arithmetic-safe control, not evidence of statistically normal project.
        alt=[dict(b) for b in original]
        for b in alt:
            b["rate"]*=D("1.08");b["amount"]=money(b["qty"]*b["rate"])
        add("valid_reprice",D("1.08"),alt)
        for f in factors:
            for kind in ("stale","coherent"):
                changed=[dict(b) for b in original]
                for b in changed:
                    if not relevant(b,k):continue
                    if k<2:
                        b["qty"]*=f
                        if kind=="coherent":b["amount"]=money(b["qty"]*b["rate"])
                    else:
                        if kind=="stale":b["amount"]=money(b["amount"]*f)
                        else:
                            b["rate"]*=f;b["amount"]=money(b["qty"]*b["rate"])
                add(kind,f,changed)
assert len(output)==160*3*18
# Assert precisely which generated changes are arithmetically inconsistent, independently of range.
assert all(r["arithmetic"]==(r["kind"]=="stale") for r in output)
def rate(a,b):return 100*a/b if b else None
def metric(rs,fn):
    neg=[r for r in rs if r["kind"]=="control"]
    pos=[r for r in rs if r["kind"] in ("stale","coherent")]
    tp=sum(fn(r) for r in pos);fp=sum(fn(r) for r in neg)
    recall=tp/len(pos);fpr=fp/len(neg)
    return dict(tp=tp,fp=fp,tn=len(neg)-fp,fn=len(pos)-tp,recall=rate(tp,len(pos)),fpr=rate(fp,len(neg)),precision=rate(tp,tp+fp),precision_at_10pct_prevalence=100*.1*recall/(.1*recall+.9*fpr) if recall or fpr else None,
        stale_recall=rate(sum(fn(r) for r in pos if r["kind"]=="stale"),sum(r["kind"]=="stale" for r in pos)),
        coherent_recall=rate(sum(fn(r) for r in pos if r["kind"]=="coherent"),sum(r["kind"]=="coherent" for r in pos)),
        major_coherent_recall=rate(sum(fn(r) for r in pos if r["kind"]=="coherent" and abs(r["factor"]-1)>=.499999),sum(r["kind"]=="coherent" and abs(r["factor"]-1)>=.499999 for r in pos)))
summary=[]
for k in range(3):
    rs=[r for r in output if r["scope"]==k]
    assert len(rs)==2880
    methods={"arithmetic":lambda r:r["arithmetic"]}
    for v in ("A","C","E0") if k==2 else ("A","C"):
        methods[v+"_red"]=lambda r,v=v:r[v]=="Red"
        methods[v+"_review"]=lambda r,v=v:r[v]!="Green"
        methods[v+"_or_integrity"]=lambda r,v=v:r[v]=="Red" or r["arithmetic"]
        methods[v+"_review_or_integrity"]=lambda r,v=v:r[v]!="Green" or r["arithmetic"]
    result=dict(scope=k,controls=160,valid_reprice=160,stale=1280,coherent=1280,metrics={name:metric(rs,fn) for name,fn in methods.items()},valid_reprice_arithmetic_flags=sum(r["arithmetic"] for r in rs if r["kind"]=="valid_reprice"))
    # Magnitude and direction breakdown, separate coherent vs stale.
    result["by_factor"]=[dict(kind=kind,factor=float(f),n=160,**{name:rate(sum(fn(r) for r in rs if r["kind"]==kind and r["factor"]==float(f)),160) for name,fn in methods.items()}) for kind in ("stale","coherent") for f in factors]
    summary.append(result)
    print("R06 "+json.dumps({k:v for k,v in result.items() if k!="by_factor"}))
    for b in result["by_factor"]:print("R06_FACTOR "+json.dumps(dict(scope=k,**b)))
Path("e03-r06-integrity.json").write_text(json.dumps(dict(summary=summary,rows=output),indent=2))
print("R06 COMPLETE: 8640 controlled scope observations, including valid arithmetic repricing; no new CSharp calls or product changes")
