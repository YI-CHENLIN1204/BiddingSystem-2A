import json,sys,statistics,collections,random,math
from pathlib import Path
d=json.loads(Path(sys.argv[1]).read_text())
obs=json.loads(Path(sys.argv[2]).read_text())
train={x['project_id']:x for x in d['train']};test={x['project_id']:x for x in d['test']}
groups=collections.defaultdict(list)
for x in d['train_boq']:groups[x['project_id']].append(x)
def values(rs):
    return [sum(float(x['quantity']) for x in rs if x['item']==k and x['count_in_core_material_quantity']=='True') for k in ('concrete','rebar')]+[sum(float(x['amount_ntd']) for x in rs)]
def q(v,p):
    a=sorted(v);i=(len(a)-1)*p;j=int(i);return a[j]+(a[min(j+1,len(a)-1)]-a[j])*(i-j)
# Same-use, same RC, same eligible fixture date; all 12 training references; no holdout truth.
pred={}
for pid,x in test.items():
    for k in range(3):
        eligible=[z for z in train if train[z]['use']==x['use']]
        assert len(eligible)==12
        dens=[values(groups[z])[k]/float(train[z]['total_floor_area_m2']) for z in eligible]
        pred[pid,k]=[round(q(dens,v)*float(x['total_floor_area_m2']),2) for v in (.15,.5,.85)]
assert len(obs)==648 and len({(r['Id'],r['Scope'],r['Factor']) for r in obs})==648
for r in obs:
    assert set(r['References'])<=set(train) and all(train[z]['use']==r['Type'] for z in r['References'])
    assert all(train[z]['group']!=r['Pair'] for z in r['References'])
def pct(a,b):return 100*a/b if b else None
def metric(rs):
    valid=[r for r in rs if r['Median'] is not None and r['Light']!='Gray']
    errs=[abs(r['Median']/r['Truth']-1)*100 for r in valid]
    return dict(n=len(rs),coverage=pct(len(valid),len(rs)),mape=statistics.mean(errs) if errs else None,interval=pct(sum(r['Lower']<=r['Truth']<=r['Upper'] for r in valid),len(valid)),bias=statistics.mean((r['Median']/r['Truth']-1)*100 for r in valid) if valid else None)
def base(rs):
    return dict(n=len(rs),coverage=100,mape=statistics.mean(abs(pred[r['Id'],r['Scope']][1]/r['Truth']-1)*100 for r in rs),interval=pct(sum(pred[r['Id'],r['Scope']][0]<=r['Truth']<=pred[r['Id'],r['Scope']][2] for r in rs),len(rs)))
def conf(rs):
    neg=[r for r in rs if r['Factor']==1];pos=[r for r in rs if r['Factor']!=1]
    tp=sum(r['Light']=='Red' for r in pos);fp=sum(r['Light']=='Red' for r in neg);tn=sum(r['Light']=='Green' for r in neg);fn=sum(r['Light']=='Green' for r in pos)
    gp=sum(r['Light']=='Gray' for r in pos);gn=sum(r['Light']=='Gray' for r in neg)
    return dict(tp=tp,fp=fp,tn=tn,fn=fn,grayPositive=gp,grayControl=gn,precision=pct(tp,tp+fp),recall=pct(tp,len(pos)),fpr=pct(fp,len(neg)),accuracy=pct(tp+tn,len(rs)))
summary=[]
for k in range(3):
    rs=[r for r in obs if r['Scope']==k];controls=[r for r in rs if r['Factor']==1]
    assert len(controls)==24
    result=dict(scope=k,product=metric(controls),baseline=base(controls),anomaly=conf(rs),by_magnitude={str(m):pct(sum(r['Light']=='Red' for r in rs if math.isclose(abs(r['Factor']-1),m)),sum(math.isclose(abs(r['Factor']-1),m) for r in rs)) for m in (.1,.2,.3,.5)})
    paired=collections.defaultdict(list)
    for r in controls:
        if r['Median'] is not None and r['Light']!='Gray':paired[r['Pair']].append(100*(abs(r['Median']/r['Truth']-1)-abs(pred[r['Id'],k][1]/r['Truth']-1)))
    if paired:
        vals=[statistics.mean(z) for z in paired.values()];rng=random.Random(2026120307);boot=sorted(statistics.mean(rng.choices(vals,k=len(vals))) for _ in range(5000))
        result['paired_mape_difference']={'groups':len(vals),'delta':statistics.mean(vals),'ci':[boot[124],boot[4874]]}
    summary.append(result);print('D067 METRIC '+json.dumps(result,ensure_ascii=False))
Path('d067-summary.json').write_text(json.dumps({'summary':summary,'split':d['split'],'baseline':[{'id':i,'scope':k,'range':v} for (i,k),v in pred.items()]},ensure_ascii=False,indent=2))
