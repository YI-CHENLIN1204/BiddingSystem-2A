"""D192 offline diagnostic. No database writes.
python reconcile.py --fixture split.json  (D067 prepare.py output)
python reconcile.py expected.csv actual.csv (private, same approved snapshot scope)
Expected CSV: project_master_id,final_bid_item_id,material_id,actual_quantity,
source_file_hash,unit_id,physical_group
Actual CSV: same first six fields plus is_deleted,is_outlier,transaction_id.
Use normalized decimal quantities in material master units. The actual file
joins project and material metadata at export time, not transaction-time proof.
Expected lines require independent approval. physical_group is an optional
reviewer-supplied key for potentially shared physical quantities within a
project/material. Never infer it from equal amounts. Empty output of findings
only establishes consistency with the supplied list.
"""
import csv
import json
import sys
from collections import defaultdict, Counter
from decimal import Decimal

def flag(v):
    return {'true':True,'false':False,'1':True,'0':False,'t':True,'f':False}[str(v).lower()]

def quantity(v):
    n = Decimal(str(v))
    if not n.is_finite():
        raise ValueError('non-finite quantity')
    return n

def reconcile(expected, actual):
    if not expected:
        raise ValueError('missing independent reference')
    issues = defaultdict(set)
    refs, seen, totals = {}, defaultdict(list), defaultdict(Decimal)
    groups = defaultdict(set)
    def key(r):
        return r['project_master_id'], r['material_id'], r['unit_id']
    def issue(r, code):
        issues[key(r)].add(code)
    for r in expected:
        i = r['final_bid_item_id']
        if not i or i in refs or not all(key(r)) or not r['source_file_hash'] or quantity(r['actual_quantity'])<=0:
            raise ValueError('invalid approved reference')
        refs[i] = r
        totals[key(r)] -= quantity(r['actual_quantity'])
        if r.get('physical_group'):
            groups[key(r),r['physical_group']].add(i)
    for (k,_),ids in groups.items():
        if len(ids)>1:
            issues[k].add('shared_physical_group_review')
    transaction_ids = set()
    for r in actual:
        tx = r['transaction_id']
        if not tx or tx in transaction_ids:
            raise ValueError('invalid transaction export')
        transaction_ids.add(tx)
        if flag(r['is_deleted']) or flag(r['is_outlier']):
            continue
        i = r['final_bid_item_id']
        totals[key(r)] += quantity(r['actual_quantity'])
        if not i:
            issue(r,'unlinked')
            continue
        seen[i].append(r)
        if i not in refs:
            issue(r,'unexpected')
            continue
        ref = refs[i]
        for field in ('project_master_id','material_id','unit_id','source_file_hash','actual_quantity'):
            cast = quantity if field=='actual_quantity' else str
            if cast(r[field])!=cast(ref[field]):
                for row in (ref,r):
                    issue(row,'mismatch_'+field)
    for i,ref in refs.items():
        if not seen[i]:
            issue(ref,'missing_active')
    for rows in seen.values():
        if len(rows)>1:
            for row in rows:
                issue(row,'duplicate_active')
    for k,diff in totals.items():
        if diff:
            issues[k].add('total_changed')
    return dict(issues)

def fixture(path):
    with open(path,encoding='utf8') as f:
        d=json.load(f)
    lines=d['train_boq']
    rows=[]
    for x in lines:
        if x['count_in_core_material_quantity']=='True':
            rows.append(dict(project_master_id=x['project_id'],final_bid_item_id=x['line_id'],
                             material_id=x['item'],unit_id=x['unit'],actual_quantity=x['quantity'],
                             source_file_hash='fixture-v1',physical_group=x['component_id']))
    assert len(rows)==288
    tx=[dict(r,transaction_id=str(i),is_deleted=False,is_outlier=False) for i,r in enumerate(rows)]
    assert not reconcile(rows,tx)
    scenarios = {
        'missing':('missing_active',None),
        'duplicate':('duplicate_active',dict(transaction_id='extra')),
        'outlier':('missing_active',dict(is_outlier=True)),
        'deleted':('missing_active',dict(is_deleted=True)),
        'version':('mismatch_source_file_hash',dict(source_file_hash='fixture-v2')),
        'material':('mismatch_material_id',dict(material_id='other')),
        'unit':('mismatch_unit_id',dict(unit_id='other')),
        'project':('mismatch_project_master_id',dict(project_master_id='other')),
        'quantity':('mismatch_actual_quantity',dict(actual_quantity='0')),
        'unlinked':('unlinked',dict(final_bid_item_id='')),
        'extra_installation':('unexpected',dict(transaction_id='extra',final_bid_item_id='service'))
    }
    runs=0
    for i,r in enumerate(tx):
        for name,(code,change) in scenarios.items():
            sample=tx.copy()
            if change is None:
                sample.pop(i)
            elif 'transaction_id' in change:
                sample.append(dict(r,**change))
            else:
                sample[i]=dict(r,**change)
            flags=reconcile(rows,sample)
            assert code in set().union(*flags.values()),name
            runs+=1
    pairs=0
    for p in d['train']:
        ids=[i for i,r in enumerate(tx) if r['project_master_id']==p['project_id'] and r['material_id']=='rebar']
        pair=next(((a,b) for a in ids for b in ids if a<b and tx[a]['actual_quantity']==tx[b]['actual_quantity']),None)
        if pair is None:
            continue
        a,b=pair
        sample=tx.copy()
        sample[b]=dict(tx[a],transaction_id=tx[b]['transaction_id'])
        flags=reconcile(rows,sample)
        assert list(flags.values())==[{'missing_active','duplicate_active'}]
        shared=rows.copy()
        shared[b]=dict(rows[b],physical_group=rows[a]['physical_group'])
        assert list(reconcile(shared,tx).values())==[{'shared_physical_group_review'}]
        pairs+=1
    assert pairs>0 and runs==3168
    print('clean',len(rows),'mutations',runs,'balanced',pairs,'shared group alerts',pairs)

if __name__=='__main__':
    if sys.argv[1]=='--fixture':
        fixture(sys.argv[2])
    else:
        def read(path):
            with open(path,encoding='utf-8-sig',newline='') as f:
                return list(csv.DictReader(f))
        findings=reconcile(read(sys.argv[1]),read(sys.argv[2]))
        print('flagged project/material/unit keys',len(findings),
              Counter(c for codes in findings.values() for c in codes))
