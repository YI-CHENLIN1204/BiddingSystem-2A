"""Frozen rule comparison with prior D202 development and new D204 challenge.
Synthetic construction, not blind/real. No automatic output or DB writes.
"""
import csv, sys
from pathlib import Path
from collections import Counter
from decimal import Decimal as D
ROOT=Path(__file__).resolve().parents[1]
def folder(a,b):
    return ROOT/(a if (ROOT/a).exists() else b)
sys.path.insert(0,str(folder('D201ChargeEvidence','d201')))
sys.path.insert(0,str(folder('D202ChargeChallenge','d202')))
sys.path.insert(0,str(folder('D198QuantityRecovery','d191')))
from charge import classify, norm
from charge_v2 import decide
from charge_v2_initial import decide as initial
from run202 import load as prior, input_row, converted
from run import summary
from panel import REF,VAL,TEST
from recovery import score

def new():
    with open(Path(__file__).with_name('panel.tsv'),encoding='utf8',newline='') as f:
        rows=list(csv.DictReader(f,delimiter='\t'))
    assert len(rows)==len({(r['project'],r['line']) for r in rows})==32
    assert len({r['project'] for r in rows})==4
    older={tuple(norm(r[k]) for k in ('name','spec','note')) for r in prior()}
    older|={tuple(norm(x) for x in r[:3]) for r in REF+VAL+TEST}
    assert not older&{tuple(norm(r[k]) for k in ('name','spec','note')) for r in rows}
    return rows

def evaluate(label,rows):
    inputs=[input_row(r) for r in rows]
    print(label,'projects',len({r['project'] for r in rows}),'rows',len(rows))
    for name,fn in [('D201',classify),('D204_initial',initial),('D204_revised',decide)]:
        ds=[fn(*r[:6]) for r in inputs]
        print(name,summary(inputs,[d.charge for d in ds]))
        print('actions',dict(Counter(d.quantity for d in ds)))
        # Counterfactual: review every row except exclude candidates.
        # Never perform this in the real system.
        gold=[]; output=[]
        for r,d in zip(rows,ds):
            truth=r['include']=='1'
            base={'project_id':r['project'],'item':r['family'],'line_id':r['line'],
                  'unit':'kg' if r['family']=='rebar' else 'm3','quantity':str(converted(r))}
            expected='include' if truth else 'exclude'
            gold.append(dict(base,status=expected))
            output.append(dict(base,status='exclude' if d.quantity=='exclude_candidate' else expected))
            if d.quantity=='exclude_candidate' and truth:
                print('false exclusion',r['project'],r['line'],r['name'],r['note'])
            if d.charge!=r['charge'] and d.charge!='unknown':
                print('wrong suggestion',r['project'],r['line'],r['charge'],d.charge,d.reason)
        report=list(score(gold,output))
        for family in ('rebar','concrete'):
            rs=[r for r in report if r['item']==family]
            print('quantity',family,'approved',sum(r['approved'] for r in rs),'missed',sum(r['missing'] for r in rs),'extra',sum(r['excess'] for r in rs))
    assert all(decide(*r[:6]).quantity.endswith(('review','candidate')) for r in inputs)

if __name__=='__main__':
    print('D201 prior challenge',summary(TEST,[classify(*r[:6]).charge for r in TEST]),summary(TEST,[decide(*r[:6]).charge for r in TEST]))
    evaluate('D202 development',prior())
    evaluate('D204 challenge',new())
