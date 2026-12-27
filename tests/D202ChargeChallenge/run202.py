"""D202 independent-authored synthetic challenge (not blind or real).
Run in tests/D202ChargeChallenge. Imports frozen D201 and D198 files.
All fixtures assume a qualifying engineering scope; quantities for included
rows must be convertible without guessing. Invalid units have no confirmed
physical quantity and remain excluded from the approved total.
"""
import csv, sys, json
from pathlib import Path
from collections import Counter
from decimal import Decimal as D
from statistics import mean
ROOT=Path(__file__).resolve().parent.parent
# local scratch and repo layouts
sys.path.insert(0,str(ROOT/('D201ChargeEvidence' if (ROOT/'D201ChargeEvidence').exists() else 'd201')))
sys.path.insert(0,str(ROOT/('D198QuantityRecovery' if (ROOT/'D198QuantityRecovery').exists() else 'd191')))
from charge import classify,norm
from panel import REF, VAL, TEST
from recovery import score
from run import fit,summary

def load():
    with open(Path(__file__).with_name('panel.tsv'),encoding='utf8',newline='') as f:
        rows=list(csv.DictReader(f,delimiter='\t'))
    assert len(rows)==len({(r['project'],r['line']) for r in rows})==48
    assert len({r['project'] for r in rows})==6
    old={tuple(norm(x) for x in r[:3]) for r in REF+VAL+TEST}
    assert not old&{tuple(norm(r[k]) for k in ('name','spec','note')) for r in rows}
    return rows

def input_row(r,note=True):
    return (r['name'],r['spec'],r['note'] if note else '',r['unit'],D(r['qty']),r['linked']=='1',r['charge'],r['include']=='1')

def converted(r):
    u=norm(r['unit'])
    factor={'rebar':{'KG':1,'公斤':1,'千克':1,'T':1000,'噸':1000,'公噸':1000},
            'concrete':{'M3':1,'立方公尺':1,'立方米':1}}[r['family']].get(u)
    if factor is None:
        assert r['include']=='0'
        return D(0)
    return D(r['qty'])*factor

def main():
    rows=load()
    print('groups',Counter(r['project'] for r in rows))
    inputs=[input_row(r) for r in rows]
    decisions=[classify(*r[:6]) for r in inputs]
    for note in (False,True):
        s=[input_row(r,note) for r in rows]
        print('rules notes',note,summary(inputs,[classify(*r[:6]).charge for r in s]))
        p=fit(note)
        print('raw TFIDF notes',note,summary(inputs,[p(r)[0] if p(r)[1]>0 else 'unknown' for r in inputs]))
    print('actions',Counter(d.quantity for d in decisions))
    gold=[]; methods={k:[] for k in ('unsafe_material_and_bundle','review_except_exclude','review_everything')}
    for r,d in zip(rows,decisions):
        approved=r['include']=='1'
        q=converted(r)
        base=dict(project_id=r['project'],item=r['family'],line_id=r['line'],
                  unit='kg' if r['family']=='rebar' else 'm3',quantity=str(q))
        expected='include' if approved else 'exclude'
        gold.append(dict(base,status=expected))
        automatic=d.quantity in ('material_quantity_review','bundle_quantity_review')
        methods['unsafe_material_and_bundle'].append(dict(base,status='include' if automatic else 'exclude'))
        methods['review_except_exclude'].append(dict(base,status='exclude' if d.quantity=='exclude_candidate' else expected))
        methods['review_everything'].append(dict(base,status=expected))
        if d.charge!=r['charge'] or (d.quantity=='exclude_candidate' and approved) or (automatic and not approved):
            print('row',r['project'],r['line'],r['name'],r['note'],r['charge'],d.charge,d.quantity,'physical',approved,'q',q)
    for name,output in methods.items():
        results=list(score(gold,output))
        print('method',name)
        for m in ('rebar','concrete'):
            group=[r for r in results if r['item']==m]
            print(m,'groups',len(group),'approved',sum(r['approved'] for r in group),
                  'included',sum(r['parsed'] for r in group),
                  'missing',sum(r['missing'] for r in group),
                  'excess',sum(r['excess'] for r in group),
                  'mean_total_err_pct',round(mean(r['total_error_pct'] for r in group),4),
                  'mean_gross_err_pct',round(mean(r['gross_error_pct'] for r in group),4))
        assert len(results)==12
        if name=='review_everything':
            assert all(r['gross_error_pct']==0 for r in results)
    print('review workload',len(rows)-sum(d.quantity=='exclude_candidate' for d in decisions),'exclude candidate',sum(d.quantity=='exclude_candidate' for d in decisions))
    print('false exclusions',sum(r['include']=='1' and d.quantity=='exclude_candidate' for r,d in zip(rows,decisions)))
    assert all(d.quantity!='include' for d in decisions)
    # Different locations with equal quantities must not be automatically deduplicated.
    assert all(d.quantity!='duplicate_review' for r,d in zip(rows,decisions) if r['project']=='F' and r['line'] in ('1','2','5','6'))
if __name__=='__main__':main()
