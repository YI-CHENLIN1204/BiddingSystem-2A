"""D197: controlled downstream omission, not parser accuracy. Use D067 prepare.py first."""
import csv, json, hashlib, sys
from pathlib import Path
from statistics import mean
from itertools import product

def q(v,p):
    a=sorted(v)
    i=(len(a)-1)*p
    j=int(i)
    return a[j]+(a[j+1]-a[j])*(i-j)

def run(split,boq):
    d=json.loads(Path(split).read_text(encoding='utf8'))
    raw=Path(boq).read_bytes()
    assert hashlib.sha256(raw).hexdigest()=='895971861359cd1c589a62e04ad61312add7afc46a63e329e9829441dbd230d2'
    rows=list(csv.DictReader(raw.decode('utf8').splitlines()))
    train,test=d['train'],d['test']
    assert len(train)==len(test)==24
    assert not {x['group'] for x in train}&{x['group'] for x in test}
    for mat,field,baseline in [('rebar','rebar_kg',13.202696),('concrete','concrete_m3',12.170479)]:
        truth={x['project_id']:float(x[field]) for x in d['test_truth']}
        def total(pid,omit):
            parts=[r for r in rows if r['project_id']==pid and r['item']==mat
                   and r['count_in_core_material_quantity']=='True']
            assert sum(r['part']=='beam_x' for r in parts)==1
            return sum(float(r['quantity']) for r in parts if not omit or r['part']!='beam_x')
        for x in test:
            pid=x['project_id']
            assert abs(total(pid,False)-truth[pid])<1e-6
        def area(x):
            return float(x['total_floor_area_m2'])
        def predict(x,h):
            densities=[total(y['project_id'],h)/area(y) for y in train if y['use']==x['use']]
            assert len(densities)==12
            return tuple(round(q(densities,p)*area(x),2) for p in (.15,.50,.85))
        def classify(v,r):
            return 'low' if round(v,2)<r[0] else 'high' if round(v,2)>r[2] else 'in'
        clean=[predict(x,False) for x in test]
        ids=[x['project_id'] for x in test]
        for history,target in product((False,True),repeat=2):
            estimates=[predict(x,history) for x in test]
            obs=[round(total(i,target),6) for i in ids]
            actual=[truth[i] for i in ids]
            def mape(values):
                return mean(abs(r[1]/v-1)*100 for r,v in zip(estimates,values))
            changed=sum(r[1]!=c[1] for r,c in zip(estimates,clean))
            flips=sum(classify(v,r)!=classify(t,c) for v,r,t,c in zip(obs,estimates,actual,clean))
            if not history:
                assert estimates==clean and abs(mape(actual)-baseline)<1e-6
            if not target:
                assert obs==actual
            print(mat,int(history),int(target),changed,round(mape(actual),4),round(mape(obs),4),flips)
if __name__=='__main__':
    run(*sys.argv[1:])
