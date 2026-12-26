"""D195. Private D077 zip only. Structural diagnostics, no prediction."""
import csv,io,sys,zipfile
from decimal import Decimal as D
from collections import Counter
from itertools import permutations

def table(z,index):
    entry,=[n for n in z.namelist() if n.startswith(index+'_') and n.endswith('.csv')]
    return list(csv.DictReader(io.StringIO(z.read(entry).decode('utf-8-sig'))))

def parts(a,b):
    def area(k,w):
        x,y=D(a[k]),D(b[k])
        assert x>0 and y>0
        return w*max(D(0),1-abs(y-x)/x)
    ground=abs(int(a['地上層數'])-int(b['地上層數']))
    below=abs(int(a['地下層數'])-int(b['地下層數']))
    return dict(floor_area=area('總樓地板面積㎡',30),site=area('基地面積㎡',10),
                floors=max(D(0),15-D('1.5')*ground-D('2.25')*below),
                city=D(10 if a['縣市']==b['縣市'] else 0))

def study(path):
    with zipfile.ZipFile(path) as z:
        assert z.testzip() is None
        cases,chap=table(z,'01'),table(z,'02')
    ids=[r['案件編號'] for r in cases]
    assert len(ids)==len(set(ids))==22 and len(chap)==22
    assert all(r['案件編號'] in ids for r in chap)
    print('input',Counter(r['輸入狀態'] for r in cases))
    valid=[a for a in cases if a['輸入狀態']=='CANDIDATE_INPUTS']
    print('dated',sum(bool(r['結案日期'] and r['首次可用日期']) for r in valid))
    rc=[a for a in valid if '住宅' in a['建物用途'] and a['構造']=='RC']
    assert len(rc)==9
    for cohort in [rc,[a for a in valid if a not in rc]]:
        print('cohort',len(cohort),Counter(r['建物用途'].split('－')[0] for r in cohort))
        for k in ['鋼筋候選kg','混凝土候選m3']:
            pool={r['案件編號'] for r in chap if r[k] and D(r[k])>0}
            screened={r['案件編號'] for r in chap if r[k] and D(r[k])>0
                      and r['章節角色']=='PRICED' and r['關聯層級']=='SHEET_TITLE_MATCH'}
            for ref in (pool,screened):
                present=[a['案件編號'] for a in cohort if a['案件編號'] in ref]
                print(k,len(present),'other inputs with 5',sum(len(set(present)-{a['案件編號']})>=5 for a in cohort),
                      'paired with 5',sum(len(set(present)-{i})>=5 for i in present))
    # Only an input-only counterfactual. Structure is constant and dates omitted.
    pairs={(i,j):parts(rc[i],rc[j]) for i,j in permutations(range(len(rc)),2)}
    def ranks(i,drop=None):
        scores={j:sum(v for k,v in p.items() if k!=drop)
                for (target,j),p in pairs.items() if target==i}
        order=sorted(scores,key=scores.get,reverse=True)
        return order,scores
    for i in range(9):
        assert len(ranks(i)[0])==8 and i not in ranks(i)[0]
    print('same_subtype_available',Counter(sum(b['建物用途']==a['建物用途'] for b in rc)-1 for a in rc))
    for drop in ('floor_area','site','floors','city'):
        counts=Counter()
        for i in range(9):
            a,x=ranks(i)
            b,y=ranks(i,drop)
            for n in (1,3):
                if x[a[n-1]]==x[a[n]] or y[b[n-1]]==y[b[n]]:
                    counts[f'tie{n}']+=1
                elif set(a[:n])!=set(b[:n]):
                    counts[f'changed{n}']+=1
                else:
                    counts[f'same{n}']+=1
        for n in (1,3):
            assert sum(counts[k+str(n)] for k in ('changed','same','tie'))==9
        for i in range(9):
            b,y=ranks(i,drop)
            if rc[i]['建物用途']=='透天住宅' and y[b[0]]>y[b[1]]:
                counts['townhouse_cross']+=int(rc[b[0]]['建物用途']!='透天住宅')
        print(drop,dict(counts),'zero_pairs',sum(p[drop]==0 for p in pairs.values()))
    print('cross_by_type',Counter(rc[i]['建物用途'] for i in range(9) if rc[i]['建物用途']!=rc[ranks(i)[0][0]]['建物用途']))
    print('cross_type_first',sum(rc[i]['建物用途']!=rc[ranks(i)[0][0]]['建物用途'] for i in range(9)))

if __name__=='__main__':
    study(sys.argv[1])
