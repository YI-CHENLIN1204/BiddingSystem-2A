"""Offline project-type profile comparison; all outputs unapproved.
Uses frozen V4/V5 row extracts. Synthetic label removal is audit-only.
"""
import argparse,csv,re
from collections import Counter,defaultdict
from decimal import Decimal
from pathlib import Path
from replay_bid_candidate import norm,unit,num,classify
from replay_bid_candidate_v2 import refine
from replay_bid_candidate_v4 import quantity_review

# General work families: these are not exclusive to either building use.
COMMON=[
 ('擋土及基礎施工','擋土.*支撐|連續壁.*導溝','式 M'),
 ('臨時水電及設備','臨時.*(?:電力|照明|配電|排水)|抽排水.*集水井','組 M 式 座'),
 ('安全設施','警示.*告示牌','組'),
 ('防水工程','止水鋼板|施工縫.*止水','M'),
 ('排水設備','雨水立管|排水側溝','M'),
 ('電氣配管配線','電氣配管|照明迴路.*配線','M'),
 ('弱電資訊設備','弱電線槽|資訊插座|網路.*配線|門禁讀卡|監視攝影','組 只 M'),
 ('給排水管路','給排水管路|PVC.*排水管','M'),
 ('接地工程','接地銅排|接地極|接地.*測試點','組 點'),
 ('防火填塞','防火區劃.*填塞','處'),
 ('衛浴設備','衛浴.*配管|洗面盆|馬桶','組'),
 ('電力設備','受電盤|電纜橋架','組 M'),
 ('照明設備','緊急照明燈具','只'),
 ('消防設備','火警受信|消防警報|消防水帶箱|消防栓|灑水頭|排煙風機','組 只'),
 ('空調設備','空調風管|空調冷凝|新風機','M2 組'),
 ('油漆塗裝','油漆|乳膠漆','M2'),
 ('輕隔間','輕隔間','M2'),
 ('欄杆扶手','不[鏽銹]鋼欄杆','M'),
 ('門窗工程','鋁窗框','樘'),
 ('屋頂排水','屋頂排水.*泛水','M'),
 ('裝修收邊及開口','樓梯止滑條','M'),
 ('粉光泥作','水泥砂漿.*找平','M2'),
]
# Profiles are contextual suggestions, not evidence of material quantity or exclusivity.
PROFILES={
 '住宅':[('住宅衛浴防水','(?:浴廁|浴室|廁所).*防水','M2'),('住宅裝修收邊','梯廳.*收邊|陽台.*滴水線','M')],
 '廠房':[('金屬屋面工程','金屬鋼板屋面|金屬屋面板','M2'),('金屬外牆板工程','金屬外牆板','M2'),('工業捲門工程','工業捲門','樘'),('工業耐磨地坪','工業.*耐磨地坪','M2')],
}

def match(rules,n,u):return {f for f,p,us in rules if u in us.split() and re.search(p,n)}

def classify_row(row,project_type,mode='routed'):
    n,u=norm(row['原始工項']),unit(row['單位'])
    old=set(filter(None,row['V2候選工項族'].split(' / ')))
    # Add shared candidates only for an unresolved family; keep old ambiguity intact.
    core=old or match(COMMON,n,u)
    if project_type not in PROFILES:return core,set(), '用途待核'
    by={p:match(r,n,u) for p,r in PROFILES.items()}
    selected=by[project_type] if mode=='routed' else set().union(*by.values()) if mode=='pooled' else set()
    other=set().union(*(v for k,v in by.items() if k!=project_type))
    # Preserve evidence instead of overwriting any common family.
    flags=''
    if mode=='routed' and other:flags='非當前用途專屬線索待核'
    if selected and core and not selected<=core:flags='共用及專屬候選並存待核'
    if len(selected)>1:flags='專屬候選衝突待核'
    return core,selected,flags

BLOCK=r'(?:不含|未含|不包含|不包括|不計|另計|另列)(?:主材|材料|料費|鋼筋|混凝土)|(?:主材|材料|料費|鋼筋|混凝土)(?:另計|另列)|純(?:施工|加工|綁紮|彎紮|壓送)?工資|僅(?:含)?(?:壓送|施工|加工|綁紮|彎紮)|(?:加工|綁紮|彎紮|壓送|泵送|澆置|澆築|施工|安裝)(?:費用|費|工資)|運費|運輸費|補貼|租賃|切除|打除|拆除|續接器|組立用|鋼筋計'

def quantity(row,project_type,layout):
    if project_type not in PROFILES:return '', '', '用途待核'
    text='；'.join(norm(row.get(k,'')) for k in ('原始工項','規格','原備註'))
    if re.search(BLOCK,text):return '', '', '名稱/規格/備註含服務或排除材料線索待核'
    r=dict(row)
    k,s,q,status=quantity_review(r,layout)
    # Permit exact generic concrete after V4's preceding gates, without inferring premix.
    if k=='混凝土' and status=='主材名稱不足' and norm(r['原始工項'])=='混凝土':
        q=str(num(r['數量']));status='混凝土簡稱計量待核'
    return k,q,status

def audit_clean(row):
    r=dict(row)
    r['原始工項']=re.sub(r'[－-]廠房作業區\d+$','',r['原始工項'])
    if r.get('規格','').startswith('合成情境/'):r['規格']=''
    s,h,qs=classify(r['原始工項'],r['單位'],r['項次'],num(r['數量']))
    return refine(dict(r,**{'候選工項族':h,'對應候選狀態':s,'數量資格':qs}))

def duplicates(rows):
    groups=defaultdict(list)
    for r in rows:
        if r['V6候選量']:
            groups[(r['V6聚合鍵'],norm(r['V6判斷名稱']),Decimal(r['V6候選量']))].append(r)
    for g in groups.values():
        if len(g)>1:
            for r in g:r['V6候選量']='';r['V6數量狀態']='跨工作表/同文件重複計量待核'

def run(path,project_type,layout,synthetic=False):
    with open(path,encoding='utf-8-sig',newline='') as f:rows=list(csv.DictReader(f))
    out=[]; counts=Counter()
    for raw in rows:
        r=audit_clean(raw) if synthetic else dict(raw)
        old=bool(r['V2候選工項族']);counts['baseline']+=old
        allhits={}
        for mode in ('common','pooled','routed'):
            c,p,flag=classify_row(r,project_type,mode);allhits[mode]=(c,p,flag);counts[mode]+=bool(c|p)
        c,p,flag=allhits['routed'];counts['routed_review']+=bool(flag)
        k,q,status=quantity(r,project_type,layout)
        if flag and q:q='';status='分流候選衝突待核'
        out.append(dict(raw,**{'V6判斷名稱':r['原始工項'],'V6共用候選':' / '.join(sorted(c)),'V6專屬候選':' / '.join(sorted(p)),'V6分流狀態':flag or '候選待核','V6聚合鍵':k,'V6候選量':q,'V6數量狀態':status,'V6發布資格':'禁止'}))
    # One document at a time, including all sheets; synthetic markers are removed.
    duplicates(out)
    totals=defaultdict(Decimal)
    for r in out:
        if r['V6候選量']:totals[r['V6聚合鍵']]+=Decimal(r['V6候選量'])
    print(path,len(out),dict(counts),'quantity',sum(bool(r['V6候選量']) for r in out),dict(totals))
    return out

def selftest():
    def row(n,u,q='1',i='1',s='',note=''):
        st,h,qs=classify(n,u,i,num(q))
        return refine({'原始工項':n,'單位':u,'數量':q,'項次':i,'原始大項線索':'結構體工程','規格':s,'原備註':note,'候選工項族':h,'對應候選狀態':st,'數量資格':qs})
    cases=[('鋼筋材料費','kg','1','1','',True),('鋼筋及彎紮組立','噸','1','1','',True),('鋼筋綁紮工資','kg','1','1','',False),('混凝土壓送工資','m3','1','1','',False),('鋼筋續接器','組','1','1','',False),('鋼筋','m3','1','1','',False),('鋼筋','kg','0','1','',False),('鋼筋','kg','1','拆','',False),('混凝土或級配回填','m3','1','1','',False),('預拌混凝土壓送澆築','m3','1','1','',True),('混凝土','m3','1','1','',True),('鋼筋','kg','1','1','純施工工資，不含材料',False),('鋼筋加工費','kg','1','1','',False),('預拌混凝土','m3','1','1','僅壓送，不含材料',False)]
    for n,u,q,i,s,w in cases:
        for p in PROFILES:assert bool(quantity(row(n,u,q,i,s),p,'final')[1])==w,(n,p)
    assert not quantity(row('鋼筋','kg',note='材料另計'),'住宅','final')[1] # checked below by explicit phrase
    assert not quantity(row('鋼筋','kg',note='不含材料'),'廠房','final')[1]
    assert not quantity(row('鋼筋','kg'),'未知','final')[1]
    assert classify_row(row('金屬鋼板屋面','M2'),'廠房')[1]=={'金屬屋面工程'}
    assert not classify_row(row('金屬鋼板屋面','M2'),'住宅')[1]
    assert classify_row(row('金屬鋼板屋面','M2'),'住宅')[2]
    assert classify_row(row('電氣配管 EMT','m'),'住宅')[0]==classify_row(row('電氣配管 EMT','m'),'廠房')[0]=={'電氣配管配線'}
    assert classify_row(row('工業捲門','樘'),'廠房')[2]=='共用及專屬候選並存待核'
    d=[{'V6聚合鍵':'鋼筋','V6判斷名稱':'鋼筋','V6候選量':q,'工作表':s} for s,q in [('A','1000'),('B','1000.0')]];duplicates(d);assert all(not r['V6候選量'] for r in d)
    print('V6 checks: 28 paired original cases + 9 new checks PASS')

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--final');p.add_argument('--review');p.add_argument('--factory');p.add_argument('--outdir',type=Path);p.add_argument('--selftest',action='store_true');a=p.parse_args()
    if a.selftest:selftest()
    for key,path,typ,layout,syn in [('final',a.final,'住宅','final',False),('review',a.review,'住宅','review',False),('factory',a.factory,'廠房','final',True)]:
        if not path:continue
        rows=run(path,typ,layout,syn)
        if a.outdir:
            with open(a.outdir/(key+'_v6.csv'),'x',encoding='utf-8-sig',newline='') as f:
                w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
