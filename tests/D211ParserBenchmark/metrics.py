"""Frozen synthetic benchmark metrics; TF-IDF advisory only, no product changes."""
import collections, csv, json, math, pathlib, re, sys, unicodedata
from collections import Counter
rows=json.load(open(sys.argv[1],encoding="utf-8"))
train=list(csv.DictReader(open(sys.argv[2],encoding="utf-8"),delimiter="\t"))
assert len(rows)==48 and len({(r["case"],r["line"]) for r in rows})==48
def show(key,value): print("D211 "+key+" "+json.dumps(value,ensure_ascii=False,sort_keys=True))
fields=["name","spec","unit","qty","price","amount","note"]
show("FIELDS",dict(zip(fields,[sum(r["fields"][i] for r in rows) for i in range(7)])))
show("FIELD_ALL",sum(all(r["fields"]) for r in rows))
show("CHARGE",{"correct":sum(r["predCharge"]==r["charge"] for r in rows),"unknownPred":sum(r["predCharge"]=="unknown" for r in rows),"wrongDecisive":sum(r["predCharge"] not in (None,"unknown",r["charge"]) for r in rows),"missing":sum(r["predCharge"] is None for r in rows),"confusion":dict(Counter((r["charge"]+"->"+str(r["predCharge"])) for r in rows))})
def included(r):return r["status"]=="Included" and r["normalized"] is not None
def correct_include(r):return included(r) and r["detection"]==r["family"] and r["normalized"]==r["qty"]
true=[r for r in rows if r["truth"]=="include"]
false=[r for r in rows if r["truth"]=="exclude"]
unknown=[r for r in rows if r["truth"]=="review"]
family={"鋼筋":"Rebar","混凝土":"Concrete"}
show("SCOPE",{"includeTruth":len(true),"excludeTruth":len(false),"reviewTruth":len(unknown),"correctInclude":sum(correct_include(r) for r in true),"truePending":sum(r["status"]=="Pending" for r in true),"trueExcluded":sum(r["status"]=="Excluded" for r in true),"correctExclude":sum(r["status"]=="Excluded" for r in false),"falseIncluded":sum(included(r) for r in false),"falsePending":sum(r["status"]=="Pending" for r in false),"unknownIncluded":sum(included(r) for r in unknown),"unknownPending":sum(r["status"]=="Pending" for r in unknown),"totalPending":sum(r["status"]=="Pending" for r in rows),"totalBlocked":sum(r["status"]=="Blocked" for r in rows),"familyCandidateCorrect":sum(r["previewCandidate"]==family.get(r["family"]) for r in true),"familyReviewOption":sum(family.get(r["family"]) in r["reviewOptions"] for r in true)})
for case in sorted({r["case"] for r in rows}):
 for f in family:
  rs=[r for r in rows if r["case"]==case]
  expected=sum(r["qty"] for r in rs if r["family"]==f and r["truth"]=="include")
  observed=sum(r["normalized"] for r in rs if included(r) and r["detection"]==f)
  missed=sum(r["qty"] for r in rs if r["family"]==f and r["truth"]=="include" and not correct_include(r))
  over=sum(r["normalized"] for r in rs if included(r) and r["detection"]==f and r["truth"]=="exclude")
  unresolved=sum(r["normalized"] for r in rs if included(r) and r["detection"]==f and r["truth"]=="review")
  show("TOTAL",{"case":case,"family":f,"expectedKnown":expected,"observed":observed,"missed":missed,"overKnown":over,"unknownIncluded":unresolved,"netPct":round((observed-expected)*100/expected,2) if expected else None})
for r in rows:
 if r["predCharge"]!=r["charge"] or (r["truth"]=="include" and not correct_include(r)) or (r["truth"]=="exclude" and r["status"]!="Excluded") or (r["truth"]=="review" and r["status"]!="Pending"):
  show("REVIEW",{k:r[k] for k in ("case","line","family","charge","predCharge","truth","status","detection","normalized","reason")})
# Fixed character 2/3-gram TF-IDF, trained ONLY on earlier D202 labeled cases.
# No threshold tuning on new panel; candidates never authorize quantity or alter data.
def norm(s):return re.sub(r"\s+","",unicodedata.normalize("NFKC",s).upper())
def text(r):return "|".join(norm(r.get(k,"")) for k in ("name","spec","note"))
def grams(s):return Counter(s[i:i+n] for n in (2,3) for i in range(len(s)-n+1))
training=[r for r in train if r["charge"] in ("material","labor","bundle")]
docs=[grams(text(r)) for r in training]
df=Counter(g for d in docs for g in d)
idf={g:math.log((1+len(docs))/(1+c))+1 for g,c in df.items()}
def vec(d):
 v={g:c*idf[g] for g,c in d.items() if g in idf}
 z=math.sqrt(sum(x*x for x in v.values()))
 return {g:x/z for g,x in v.items()} if z else {}
vs=[vec(d) for d in docs]
def predict(row):
 v=vec(grams(text(row))); scores={}
 for t,w in zip(training,vs):
  score=sum(x*w.get(g,0) for g,x in v.items())
  scores[t["charge"]]=max(scores.get(t["charge"],0),score)
 ordered=sorted(scores.items(),key=lambda x:(-x[1],x[0]))
 return ordered[0][0],ordered[0][1],ordered[0][1]-ordered[1][1]
candidates=[r for r in rows if r["predCharge"]=="unknown" and r["found"] and all(r["fields"])]
out=[]
for r in candidates:
 label,score,margin=predict(r)
 out.append((r,label,score,margin))
suggest=[x for x in out if x[2]>=.35 and x[3]>=.10]
show("TFIDF",{"trainingRows":len(training),"unknownRuleRows":len(candidates),"exactTextOverlap":sum(text(r) in {text(t) for t in training} for r in rows),"forcedCorrect":sum(l==r["charge"] for r,l,s,m in out),"forcedWrong":sum(l!=r["charge"] for r,l,s,m in out),"thresholdScore":.35,"thresholdMargin":.10,"suggestions":len(suggest),"suggestCorrect":sum(l==r["charge"] for r,l,s,m in suggest),"suggestWrong":sum(l!=r["charge"] for r,l,s,m in suggest)})
for r,l,s,m in suggest:show("TFIDF_SUGGEST",{"case":r["case"],"line":r["line"],"truth":r["charge"],"candidate":l,"score":round(s,3),"margin":round(m,3)})
