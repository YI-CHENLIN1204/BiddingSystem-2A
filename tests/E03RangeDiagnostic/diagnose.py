"""Descriptive post-hoc analysis of existing synthetic C# outputs, no estimator rerun."""
import json, sys, statistics as st
from decimal import Decimal as D
from collections import Counter
from pathlib import Path
rows=json.loads(Path(sys.argv[1]).read_text(),parse_float=D)
assert len(rows)==2160
assert len({(r['Id'],r['Scope'],r['Factor']) for r in rows})==2160
assert all(r['Lower'] is not None and 0<r['Median'] and r['Lower']<=r['Median']<=r['Upper'] for r in rows)
assert all(r['Observed']==r['Truth']*r['Factor'] for r in rows)
def base(r):
    return 'Low' if r['Observed']<r['Lower'] else 'High' if r['Observed']>r['Upper'] else 'Normal'
assert all(base(r)==r['Status'] for r in rows)
def score(r):
    return max((r['Lower']-r['Observed'])/r['Median'],(r['Observed']-r['Upper'])/r['Median'],D(0))
def pct(n,d): return round(100*n/d,4)
def emit(tag,d): print(tag,json.dumps(d,ensure_ascii=False))
out=[]
for scope in range(3):
    data=[r for r in rows if r['Scope']==scope]
    controls=[r for r in data if r['Factor']==1]
    pos=[r for r in data if r['Factor']!=1]
    assert len(controls)==80 and len(pos)==640
    lookup={r['Id']:r for r in controls}
    assert all(tuple(r[k] for k in ('Lower','Median','Upper','References'))==tuple(lookup[r['Id']][k] for k in ('Lower','Median','Upper','References')) for r in data)
    counts=Counter(r['Status'] for r in controls)
    assert (counts['Low']+counts['High'],sum(r['Light']=='Red' for r in pos))==[(30,410),(29,432),(31,418)][scope]
    by_variant={}
    for variant in ['A','B']:
        v=[r for r in controls if r['Id'].endswith('-'+variant)]
        assert len(v)==40
        by_variant[variant]=dict(Counter(r['Status'] for r in v))
    diag=dict(scope=scope,control=dict(counts),variants=by_variant,median_width_pct=float(st.median((r['Upper']-r['Lower'])/r['Median'] for r in controls)*100),median_low_width_pct=float(st.median((r['Median']-r['Lower'])/r['Median'] for r in controls)*100),median_high_width_pct=float(st.median((r['Upper']-r['Median'])/r['Median'] for r in controls)*100))
    emit('DIAG',diag)
    out.append(diag)
    # Prespecified descriptive offsets as a fraction of the fixed median.
    # They are not fitted thresholds or changes to production.
    for margin in map(D,['0','.05','.10','.20','.30']):
        neg_red=[r for r in controls if score(r)>margin]
        pos_red=[r for r in pos if score(r)>margin]
        a=dict(scope=scope,margin=float(margin),fp=len(neg_red),fpr=pct(len(neg_red),80),tp=len(pos_red),recall=pct(len(pos_red),640),magnitudes={})
        for mag in map(D,['.1','.2','.3','.5']):
            group=[r for r in pos if abs(r['Factor']-1)==mag]
            hits=[r for r in group if score(r)>margin]
            a['magnitudes'][str(mag)]=dict(recall=pct(len(hits),160),low=pct(sum(r['Status']=='Low' and r['Factor']<1 for r in hits),80),high=pct(sum(r['Status']=='High' and r['Factor']>1 for r in hits),80))
        emit('OFFSET',a);out.append(a)
    # Rank discrimination, not selecting a cutoff. AUC counts tied pairs as half.
    for mag in map(D,['.1','.2','.3','.5']):
        group=[r for r in pos if abs(r['Factor']-1)==mag]
        a=[score(r) for r in group];b=[score(r) for r in controls]
        auc=sum(1 if p>n else .5 if p==n else 0 for p in a for n in b)/len(a)/len(b)
        result=dict(scope=scope,magnitude=float(mag),auc=round(auc,5));emit('AUC',result);out.append(result)
Path('e03-range-diagnostic.json').write_text(json.dumps(out,indent=2))
print('DIAGNOSTIC PASS: original 2160 classifications verified; no new estimates, no threshold selected')
