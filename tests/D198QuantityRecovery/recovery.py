"""D198. Python 3.10+. No DB access.
python recovery.py --fixture split.json raw/boq.csv   # D067
python recovery.py approved.csv parsed.csv
Both UTF-8 CSVs: project_id,item,unit,line_id,quantity,status
Use stable source IDs (file/sheet/row/allocation), normalized kg or m3.
Approved must enumerate all target and excluded lines, status include/exclude.
Parsed may omit rows, repeat rows or use pending. Supply nonnegative quantities
(empty for non-included allowed). A wrong category requires a corresponding
negative reference row in that category, otherwise unmatched extra IDs count
as spurious. Report quantities only, no claim about price or work scope.
"""
import csv
import hashlib
import json
import sys
from collections import defaultdict
from decimal import Decimal as D
from pathlib import Path
from statistics import mean

def index(rows, gold):
    groups = defaultdict(lambda: defaultdict(list))
    for r in rows:
        p, m, u, k, s = (r[f].strip() for f in
                           ('project_id','item','unit','line_id','status'))
        if not p or not k or u != {'rebar':'kg','concrete':'m3'}[m]:
            raise ValueError('missing ID or wrong unit')
        if s not in ('include','exclude') and (gold or s != 'pending'):
            raise ValueError('invalid status')
        q = D(r['quantity'] or ('NaN' if s == 'include' else '0'))
        if not q.is_finite() or q < 0:
            raise ValueError('invalid quantity')
        line = groups[p,m][k]
        if gold and line:
            raise ValueError('duplicate approved ID')
        line.append((s, q if s == 'include' else D(0)))
    if gold and not groups:
        raise ValueError('empty reference')
    return groups

def score(expected, actual):
    ref, out = index(expected, True), index(actual, False)
    for p,m in sorted(set(ref) | set(out)):
        a,b = ref[p,m],out[p,m]
        total = observed = missing = excess = D(0)
        exact = pending = duplicate = omitted = extra = 0
        for k in a.keys() | b.keys():
            x,y = a.get(k,[]),b.get(k,[])
            exact += x == y
            omitted += not y
            extra += not x
            pending += any(s=='pending' for s,_ in y)
            duplicate += sum(s=='include' for s,_ in y)>1
            q = sum(v for _,v in x)
            t = sum(v for _,v in y)
            total += q
            observed += t
            missing += max(q-t,0)
            excess += max(t-q,0)
        assert observed-total == excess-missing
        yield dict(project=p,item=m,approved=total,parsed=observed,
                   missing=missing,excess=excess,omitted=omitted,extra=extra,
                   pending=pending,repeated_include_ids=duplicate,
                   exact_pct=100*exact/len(a) if a else None,
                   total_error_pct=float(100*abs(observed-total)/total) if total else None,
                   gross_error_pct=float(100*(missing+excess)/total) if total else None)

def fixture(split,boq):
    truth=json.loads(Path(split).read_text(encoding='utf8'))['test_truth']
    raw=Path(boq).read_bytes()
    assert hashlib.sha256(raw).hexdigest()=='895971861359cd1c589a62e04ad61312add7afc46a63e329e9829441dbd230d2'
    rows=list(csv.DictReader(raw.decode().splitlines()))
    assert len({t['project_id'] for t in truth})==len(truth)==24
    for m,key in [('rebar','rebar_kg'),('concrete','concrete_m3')]:
        reports=defaultdict(list)
        for t in truth:
            a=[dict(r,status='include' if r['count_in_core_material_quantity']=='True' else 'exclude')
               for r in rows if r['item']==m and r['project_id']==t['project_id']]
            inc=sorted((r for r in a if r['status']=='include'),key=lambda r:D(r['quantity']))
            lo,hi=inc[0],inc[-1]
            labor,=[r for r in a if r['component_id']==hi['component_id'] and r['status']=='exclude']
            assert labor['quantity']==hi['quantity']
            drop=[r for r in a if r!=hi]
            cases={'clean':a,'omit_min':[r for r in a if r!=lo],'omit_max':drop,
                   'repeat_max':a+[hi],'pending_max':drop+[dict(hi,status='pending')],
                   'labor_extra':[dict(r,status='include') if r==labor else r for r in a],
                   'swap':[dict(r,status='include') if r==labor else r for r in drop]}
            for name,b in cases.items():
                result,=score(a,b)
                assert result['approved']==D(str(t[key]))
                missed=D(lo['quantity']) if name=='omit_min' else D(hi['quantity']) if name in ('omit_max','pending_max','swap') else 0
                added=D(hi['quantity']) if name in ('repeat_max','labor_extra','swap') else 0
                assert (result['missing'],result['excess'])==(missed,added)
                assert result['pending']==(name=='pending_max')
                assert result['repeated_include_ids']==(name=='repeat_max')
                reports[name].append(result)
        for name,rs in reports.items():
            print(m,name,len(rs),*(round(mean(r[f] for r in rs),4)
                for f in ('exact_pct','total_error_pct','gross_error_pct')))

if __name__=='__main__':
    if sys.argv[1]=='--fixture':
        fixture(*sys.argv[2:])
    else:
        with open(sys.argv[1],encoding='utf-8-sig',newline='') as a, open(sys.argv[2],encoding='utf-8-sig',newline='') as b:
            for row in score(csv.DictReader(a),csv.DictReader(b)):
                print(json.dumps(row,ensure_ascii=False,default=str))
