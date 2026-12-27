"""Generate expected results for C# port, no product data."""
import csv
from run204 import *
from charge_v2 import decide
from pathlib import Path
with open('edge.tsv',encoding='utf8') as f:
    edge=list(csv.DictReader(f,delimiter='\t'))
out=[]
for name,rs in [('D202',prior()),('D204',new()),('edge',edge)]:
    for i,r in enumerate(rs):
        z=(r['name'],r['spec'],r['note'],r['unit'],D(r['qty']),r['linked']=='1')
        d=decide(*z)
        out.append([name,str(i+1),*z[:4],str(z[4]),str(int(z[5])),d.charge,d.reason,d.quantity])
for i,r in enumerate(TEST):
    d=decide(*r[:6])
    out.append(['D201',str(i+1),*r[:4],str(r[4]),str(int(r[5])),d.charge,d.reason,d.quantity])
with open('parity.tsv','w',encoding='utf8',newline='') as f:
    w=csv.writer(f,delimiter='\t',lineterminator='\n')
    w.writerow(['panel','id','name','spec','note','unit','qty','linked','charge','reason','action'])
    w.writerows(out)
print('rows',len(out))
