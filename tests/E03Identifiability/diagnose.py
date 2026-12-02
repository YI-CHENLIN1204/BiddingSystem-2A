"""Exact paired counterexample: substitute the other legitimate synthetic design's full observed vector.
No new estimator calls or classifier fitting. This is a constructed stress test, not prevalence."""
import json,sys,statistics as st
from decimal import Decimal as D
from pathlib import Path
from collections import Counter
rows=json.loads(Path(sys.argv[1]).read_text(),parse_float=D)
assert len(rows)==2160
controls=[r for r in rows if r['Factor']==1]
assert len(controls)==240
pairs={}
for r in controls:
    k=(r['Pair'],r['Scope'])
    pairs.setdefault(k,[]).append(r)
assert len(pairs)==120
results=[]
for scope in range(3):
    swaps=[]
    for (pair,s),items in pairs.items():
        if s!=scope: continue
        assert len(items)==2
        a,b=sorted(items,key=lambda r:r['Id'])
        assert a['Id'].endswith('-A') and b['Id'].endswith('-B')
        assert a['Truth']==a['Observed'] and b['Truth']==b['Observed'] and 0<a['Truth']<b['Truth']
        assert all(a[k]==b[k] for k in ('Lower','Median','Upper','References','Type'))
        for target,other in [(a,b),(b,a)]:
            factor=other['Truth']/target['Truth']
            swaps.append(dict(pair=pair,scope=scope,target=target['Id'],other=other['Id'],change=float((factor-1)*100),abschange=float(abs(factor-1)*100),original=other['original'],tier=other['tier']))
    assert len(swaps)==80
    orig=Counter(r['original'] for r in controls if r['Scope']==scope)
    tier=Counter(r['tier'] for r in controls if r['Scope']==scope)
    assert Counter(r['original'] for r in swaps)==orig
    assert Counter(r['tier'] for r in swaps)==tier
    # Each control has an opposite latent design with precisely identical
    # observed input and an injected change; labels differ, observations do not.
    result=dict(scope=scope,n_pairs=40,controls=80,swaps=80,median_abs_change=st.median(r['abschange'] for r in swaps),
        by_direction={d:dict(n=len(g),min=min(r['abschange'] for r in g),median=st.median(r['abschange'] for r in g),max=max(r['abschange'] for r in g)) for d in ['up','down'] for g in [[r for r in swaps if (r['change']>0)==(d=='up')]]},
        magnitude_ge={str(m):sum(r['abschange']>=m for r in swaps) for m in [10,20,30,50]},
        original=dict(orig),tier=dict(tier),original_recall=orig['Red']/80,original_control_flag=orig['Red']/80,
        tier_red_recall=tier['Red']/80,tier_red_control_flag=tier['Red']/80)
    print('COLLISION '+json.dumps(result))
    results.extend(swaps)
Path('e03-identifiability.json').write_text(json.dumps(results,indent=2))
print('COLLISION PASS: 240 swapped scope observations exactly match another control with same reference inputs; not a real-world accuracy bound')
