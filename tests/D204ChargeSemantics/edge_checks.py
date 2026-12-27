"""Additional synthetic development assertions authored after challenge."""
import csv,sys
from pathlib import Path
from decimal import Decimal
from run204 import new, prior, norm, REF, VAL, TEST
from charge_v2 import decide
old={tuple(norm(x) for x in r[:3]) for r in REF+VAL+TEST}
old|={tuple(norm(r[k]) for k in ('name','spec','note')) for r in prior()+new()}
with open(Path(__file__).with_name('edge.tsv'),encoding='utf8',newline='') as f:
    rows=list(csv.DictReader(f,delimiter='\t'))
assert len(rows)==12
assert not old&{tuple(norm(r[k]) for k in ('name','spec','note')) for r in rows}
for r in rows:
    d=decide(r['name'],r['spec'],r['note'],r['unit'],Decimal(r['qty']),r['linked']=='1')
    assert d.charge==r['charge'],(r,d)
    assert d.quantity.endswith(('review','candidate'))
print('D204 edge cases',len(rows),'PASS')
