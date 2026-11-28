"""Offline target-master bridge and original-row reconciliation. Never approve/publish."""
import argparse,csv,json,re
from collections import Counter,defaultdict
from decimal import Decimal
from pathlib import Path
from replay_bid_candidate import read_sheet,norm,unit,num
from replay_bid_candidate_v5_audit import columns
from replay_bid_candidate_v6 import BLOCK

TARGET={'鋼筋主材':('鋼筋','KG'),'混凝土主材':('混凝土','M3'),'結構鋼骨':('結構鋼骨','KG')}
DIM={'KG','T','M3'}

def master_index(entries):
    result={}
    for name,std in TARGET.values():
        matched=[x for x in entries if x['material_name']==name and x['is_active'] is True and x['unit_active'] is True and unit(x['unit_name'])==std and Decimal(str(x['to_base_factor']))==1]
        if len(matched)!=1: raise ValueError('missing or ambiguous active master: '+name)
        result[name]=matched[0]['material_id']
    if len(set(result.values()))!=len(result):raise ValueError('duplicate material ID')
    return result

def bridge(row,masters):
    family=row['V7建議工項族']; n=norm(row.get('V6判斷名稱',row['原始工項'])); u=unit(row['單位'])
    if row['V7身分狀態']!='單一族候選待核' or family not in TARGET:return '', '非本輪單一目標族'
    name,std=TARGET[family]
    if u!=std and not (std=='KG' and u=='T'):return '', '單位不符'
    if (name=='結構鋼骨' and not re.search('鋼柱工程|結構鋼骨|鋼骨',n)) or (name!='結構鋼骨' and name not in n):return '', '名稱證據不足'
    evidence='；'.join(norm(row.get(k,'')) for k in ('規格','原備註'))
    if re.search(BLOCK,n+'；'+evidence) or re.search('或|另計|不含|未含|不包括|不包含',n+'；'+evidence):return '', '範圍或服務衝突待核'
    if any(other in evidence for other in ('鋼筋','混凝土','結構鋼骨') if other!=name):return '', '規格材料衝突待核'
    return str(masters[name]), '身分候選：非核定對應'

def source_rows(path,layout):
    result={}
    if layout!='factory':
        uc,qc=('D','E') if layout=='final' else ('C','D'); major=''
        for rn,d in read_sheet(path):
            item,n=d.get('A',''),d.get('B','')
            if n and not d.get(uc) and num(d.get(qc,'')) is None and re.fullmatch(r'[（(]?[一二三四五六七八九十百]+[）).、]?',item):major=n
            if n:result[('標單',rn)]=(n,d.get(uc,''),num(d.get(qc,'')),item,major)
    else:
        import zipfile,xml.etree.ElementTree as ET
        from replay_bid_candidate import NS
        with zipfile.ZipFile(path) as z:sheets=[s.get('name') for s in ET.fromstring(z.read('xl/workbook.xml')).find('m:sheets',NS)]
        for sheet in sheets:
            rows=list(read_sheet(path,sheet)); headers=[(rn,columns(d)) for rn,d in rows if columns(d)]
            if len(headers)!=1:raise ValueError('ambiguous header '+sheet)
            header,c=headers[0]
            for rn,d in rows:
                if rn<=header:continue
                v={k:d.get(col,'') for k,col in c.items()}
                if v['name']:result[(sheet,rn)]=(v['name'],v['unit'],num(v['quantity']),v['item'],v['major'])
    return result

def run(csvpath,workbook,layout,masters):
    source=source_rows(workbook,layout)
    with open(csvpath,encoding='utf-8-sig',newline='') as f:rows=list(csv.DictReader(f))
    out=[]; seen=set(); totals=defaultdict(Decimal)
    scope={'結構體工程'} if layout!='review' else {'鋼筋工程','混凝土工程'}
    raw_scope={k for k,(n,u,q,i,m) in source.items() if m in scope and unit(u) in DIM}
    for row in rows:
        key=(row.get('工作表','標單'),int(row['Excel列號']))
        observed=(row['原始工項'],row['單位'],num(row['數量']),row['項次'],row['原始大項線索'])
        if key in seen or source.get(key)!=observed:raise ValueError('source mismatch '+str(key))
        seen.add(key)
        if row['V7發布資格']!='禁止':raise ValueError('unexpected publication state')
        candidate,status=bridge(row,masters)
        q=row['V7候選量'] if candidate and candidate in (str(masters['鋼筋']),str(masters['混凝土'])) else ''
        if q:totals[row['V6聚合鍵']]+=Decimal(q)
        out.append(dict(row,**{'V8主檔候選ID':candidate,'V8主檔狀態':status,'V8候選量':q,'V8發布資格':'禁止'}))
    if raw_scope-seen:raise ValueError('scope dimension rows missing from replay')
    print(layout,'rows',len(out),'dimension',sum(unit(x['單位']) in DIM for x in out),'scope dimension',len(raw_scope),'IDs',dict(Counter(x['V8主檔候選ID'] for x in out if x['V8主檔候選ID'])),'preview',sum(bool(x['V8候選量']) for x in out),dict(totals))
    return out

def selftest():
    m={'鋼筋':2,'混凝土':1,'結構鋼骨':3}
    def row(n,u,f,**kw):return dict({'原始工項':n,'單位':u,'V7建議工項族':f,'V7身分狀態':'單一族候選待核'},**kw)
    cases=[(row('鋼筋材料費','噸','鋼筋主材'),'2'),(row('鋼筋綁紮工資','kg','鋼筋主材'),''),(row('鋼筋','kg','鋼筋主材',規格='不含材料'),''),(row('鋼筋','kg','鋼筋主材',規格='混凝土'),''),(row('鋼筋','m3','鋼筋主材'),''),(row('鋼筋續接器','組','鋼筋主材'),''),(row('預拌混凝土','M3','混凝土主材'),'1'),(row('混凝土或級配回填','M3','混凝土主材'),''),(row('鋼柱工程','kg','結構鋼骨'),'3'),(row('鋼筋組立用室內架','m3','混凝土主材'),''),(row('混凝土','M3','混凝土主材',原備註='材料另計'),''),(row('普通模板','M2','模板工程'),'')]
    for r,want in cases:assert bridge(r,m)[0]==want,(r,bridge(r,m),want)
    print('V8 bridge checks:',len(cases),'PASS')

def write(path,rows):
    with open(path,'x',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--masters');p.add_argument('--final',nargs=2);p.add_argument('--review',nargs=2);p.add_argument('--factory',nargs=2);p.add_argument('--outdir',type=Path);p.add_argument('--selftest',action='store_true');a=p.parse_args()
    if a.selftest:selftest()
    if any((a.final,a.review,a.factory)):
        masters=master_index(json.loads(Path(a.masters).read_text(encoding='utf-8')))
        focus=[]
        for layout,pair in [('final',a.final),('review',a.review),('factory',a.factory)]:
            if not pair:continue
            rows=run(*pair,layout,masters)
            if a.outdir:write(a.outdir/(layout+'_v8.csv'),rows)
            for r in rows:
                if unit(r['單位']) in DIM:focus.append({'來源':layout,**{k:r.get(k,'') for k in ('工作表','Excel列號','原始大項線索','項次','原始工項','規格','原備註','單位','數量','V7建議工項族','V8主檔候選ID','V8主檔狀態','V8候選量','V6數量狀態','V8發布資格')}})
        if focus and a.outdir:write(a.outdir/'dimension_review.csv',focus)
