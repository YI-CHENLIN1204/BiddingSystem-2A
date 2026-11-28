"""Offline hierarchy audit. Explicit work identities are shared; project use is a hint.
V6 quantity gates and all original evidence are preserved; no approvals or database access.
"""
import argparse,csv
from collections import Counter
from pathlib import Path
from replay_bid_candidate import norm,unit,num,classify
from replay_bid_candidate_v2 import refine
from replay_bid_candidate_v6 import PROFILES,match,classify_row,audit_clean,quantity

# Explicit name evidence is not exclusive to a building use. The parent is a
# browsing/identity relationship only, never an authorization to pool quantities.
REL={
 '住宅衛浴防水':('衛浴防水','防水工程'),
 '住宅裝修收邊':('裝修收邊','裝修收邊及開口'),
 '工業捲門工程':('工業捲門工程','門窗工程'),
 '工業耐磨地坪':('工業耐磨地坪','耐磨地坪'),
 '金屬屋面工程':('金屬屋面工程','金屬屋面工程'),
 '金屬外牆板工程':('金屬外牆板工程','金屬板及格柵'),
}

def identity(row,typ):
    n,u=norm(row['原始工項']),unit(row['單位'])
    core,selected,oldflag=classify_row(row,typ)
    by={p:match(r,n,u) for p,r in PROFILES.items()}
    explicit=set().union(*by.values())
    parents={REL[x][1] for x in explicit}
    if not core and '連續壁' in n and '止水' in n and u=='M':core={'防水工程'}
    leaves={REL[x][0] for x in explicit}
    # Drop a parent only from the preferred display, never from source evidence.
    preferred=(core-parents)|leaves
    context='符合用途偏好' if selected else '跨用途明示名稱' if explicit else '共用規則'
    if typ not in PROFILES:state='用途待核'
    elif not preferred:state='未分類待核'
    elif not explicit and row.get('V2身分狀態')=='複合工項候選' and row.get('V2建議工項身分'):
        # Preserve the existing composite hypothesis, not an approved material.
        preferred={row['V2建議工項身分']};state='複合族候選待核'
    elif len(preferred)>1:state='多工項或衝突待核'
    else:state='單一族候選待核'
    return core,explicit,preferred,state,context,oldflag

def make_row(n,u,s='',note=''):
    st,h,qs=classify(n,u,'1',num('1'))
    return refine({'原始工項':n,'單位':u,'數量':'1','項次':'1','原始大項線索':'結構體工程','規格':s,'原備註':note,'候選工項族':h,'對應候選狀態':st,'數量資格':qs})

# Constructed contract cases, not independently labelled engineering data.
CASES=[
 ('浴廁牆面防水','M2',{'衛浴防水'}),('工業捲門','樘',{'工業捲門工程'}),
 ('金屬鋼板屋面','M2',{'金屬屋面工程'}),('金屬外牆板','M2',{'金屬外牆板工程'}),
 ('工業耐磨地坪','M2',{'工業耐磨地坪'}),('梯廳收邊','M',{'裝修收邊'}),
 ('陽台滴水線','M',{'裝修收邊'}),('地下室連續壁止水處理','M',{'防水工程'}),
 ('金屬鋼板屋面及金屬外牆板','M2',{'金屬屋面工程','金屬外牆板工程'}),
 ('浴廁防水及工業耐磨地坪','M2',{'衛浴防水','工業耐磨地坪'}),
 ('電氣配管 EMT','M',{'電氣配管配線'}),('鋼筋材料費','KG',{'鋼筋主材'}),
 ('金屬屋面板','KG',set()),('未命名項目','式',set()),
]
def selftest():
    oldpass=newpass=oldmiss=newmiss=0
    for n,u,want in CASES:
        r=make_row(n,u)
        for typ in PROFILES:
            c,p,flag=classify_row(r,typ)
            # Compare V6's raw displayed family set to the desired leaf set;
            # translate only renamed labels, not parent+child combinations.
            old={REL.get(x,(x,x))[0] for x in c|p}
            want_state='單一族候選待核' if len(want)==1 else '多工項或衝突待核' if want else '未分類待核'
            oldstate='多工項或衝突待核' if flag or len(old)>1 else '單一族候選待核' if old else '未分類待核'
            oldpass+=old==want and oldstate==want_state
            oldmiss+=bool(want) and not old
            _,_,got,state,_,_=identity(r,typ)
            newpass+=got==want and state==want_state
            newmiss+=bool(want) and not got
            assert got==want and state==want_state,(n,typ,got,state,want)
    for typ in PROFILES:
        assert not quantity(make_row('鋼筋','KG',note='材料另計'),typ,'final')[1]
        assert not quantity(make_row('混凝土','M3',s='不含材料'),typ,'final')[1]
        assert quantity(make_row('鋼筋材料費','T'),typ,'final')[1]=='1000'
    assert identity(make_row('工業捲門','樘'),'未知')[3]=='用途待核'
    composite=make_row('水泥砂漿打底貼磁磚','M2')
    assert identity(composite,'住宅')[3]=='複合族候選待核'
    print('contract',len(CASES)*2,'V6',oldpass,'V7',newpass,'missed',oldmiss,newmiss,'8 additional guard checks PASS')

def run(path,typ,layout,synthetic=False):
    with open(path,encoding='utf-8-sig',newline='') as f:rows=list(csv.DictReader(f))
    out=[]; counts=Counter()
    for raw in rows:
        r=audit_clean(raw) if synthetic else dict(raw)
        c,e,p,state,context,flag=identity(r,typ)
        # Preserve V6 preview values, including all previous duplicate vetoes.
        # No promotion is allowed from a changed identity classification.
        q=raw['V6候選量'] if state=='單一族候選待核' else ''
        assert raw['V6發布資格']=='禁止'
        out.append(dict(raw,**{'V7共用證據':' / '.join(sorted(c)),'V7明示子類證據':' / '.join(sorted(e)),'V7建議工項族':' / '.join(sorted(p)),'V7身分狀態':state,'V7用途提示':context,'V7候選量':q,'V7發布資格':'禁止'}))
        counts['v6coverage']+=bool(raw['V6共用候選'] or raw['V6專屬候選']);counts['v7coverage']+=bool(p)
        counts['v6profileflags']+=raw['V6分流狀態']!='候選待核';counts['v7ambiguous']+=state=='多工項或衝突待核'
        counts['resolved_hierarchy']+=bool(flag) and state=='單一族候選待核' and len(c)==1 and bool(e) and c<={REL[x][1] for x in e}
        counts['v6quantity']+=bool(raw['V6候選量']);counts['v7quantity']+=bool(q)
    print(path,len(out),dict(counts),dict(Counter(r['V7身分狀態'] for r in out)))
    return out

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--final');p.add_argument('--review');p.add_argument('--factory');p.add_argument('--outdir',type=Path);p.add_argument('--selftest',action='store_true');a=p.parse_args()
    if a.selftest:selftest()
    for key,path,typ,layout,syn in [('final',a.final,'住宅','final',False),('review',a.review,'住宅','review',False),('factory',a.factory,'廠房','final',True)]:
        if path:
            rows=run(path,typ,layout,syn)
            if a.outdir:
                with open(a.outdir/(key+'_v7.csv'),'x',encoding='utf-8-sig',newline='') as f:
                    w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
