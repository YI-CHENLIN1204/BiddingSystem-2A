import zipfile,io,re,unicodedata,json,hashlib,collections,sys
from openpyxl.formula.translate import Translator
from lxml import etree as E
from decimal import Decimal as D,ROUND_HALF_UP,localcontext
p=sys.argv[1]; z=zipfile.ZipFile(p); ns='{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
def norm(x):return re.sub(r'\s+','',unicodedata.normalize('NFKC',x or ''))
def name(x):return x in '名稱 名稱規格 名稱‧規格 名稱·規格 名稱.規格 名稱.規範 名稱‧說明 名稱及規格 項目及規格 工程內容 明細 工項'.split() or any(k in x for k in '項目名稱 項目及說明 名稱與說明 工項名稱 工作項目 工程項目 品名 工料名稱'.split())
sets=[name,lambda x:x in ['單位','計量單位'],lambda x:x in '數量 工程數量 自估數量 原數量 合約數量 決標數量 核定數量 計價數量 崴正數量 崴正 成本數量 最終數量'.split(),lambda x:x in '單價 自估單價 決標單價 合約單價 核定單價 最終單價 成本單價 工程單價 單價(元)'.split(),lambda x:x in '複價 自估複價 決標複價 合約複價 金額 總價 工程金額 複價(元) 最終複價 核定複價 成本複價'.split()]
C=collections.Counter(); reasons=collections.Counter(); files=collections.defaultdict(set); terms=collections.Counter(); termfiles=collections.defaultdict(set); pair_cols=collections.Counter();
def number(c):
 if c is None or c[1] not in ('n','') or not c[2]:return None
 try:
  v=D(c[2]);return v if v.is_finite() else None
 except:return None
def get_text(c,ss,masters):
 typ=c.get('t','n');v=c.findtext(ns+'v') or '';f=c.find(ns+'f');txt=ss[int(v)] if typ=='s' and v else ''.join(c.xpath('.//*[local-name()="t"]/text()')) if typ=='inlineStr' else v
 formula=f.text if f is not None else None
 if f is not None and not formula and f.get('t')=='shared':
  m=masters.get(f.get('si'))
  if m:
   try:formula=Translator('='+m[1],origin=m[0]).translate_formula(c.get('r'))[1:]; C['shared_expanded']+=1
   except Exception:C['shared_unresolved']+=1
  else:C['shared_unresolved']+=1
 return (c.get('r',''),typ,v,formula,f is not None,txt)
for i,entry in enumerate(z.infolist()):
 if not entry.filename.lower().endswith('.xlsx'):continue
 C['xlsx']+=1
 with zipfile.ZipFile(io.BytesIO(z.read(entry))) as w:
  ss=[]
  if 'xl/sharedStrings.xml' in w.namelist():ss=[''.join(s.xpath('.//*[local-name()="t"]/text()')) for s in E.fromstring(w.read('xl/sharedStrings.xml'))]
  for sn in w.namelist():
   if not re.fullmatch(r'xl/worksheets/sheet\d+\.xml',sn):continue
   C['sheets']+=1; head=None; has_unique=False; has_rows=False
   root=E.fromstring(w.read(sn)); masters={}
   for c in root.iter(ns+'c'):
    f=c.find(ns+'f')
    if f is not None and f.get('t')=='shared' and f.text:masters[f.get('si')]=(c.get('r'),f.text)
   for r in root.iter(ns+'row'):
    cells={re.match('[A-Z]+',c.get('r','A1')).group():get_text(c,ss,masters) for c in r.iterchildren(ns+'c')};texts={k:norm(c[5]) for k,c in cells.items() if c[5]}
    for c in texts.values():
     for term in ['結案','竣工','完工','驗收','核定','決標','結算','設計數量','實際數量','核定數量','變更數量','樓地板面積','基地面積','單價分析','核定單價','決標單價']:
      if term in c:terms[term]+=1;termfiles[term].add(i)
    hits=[[k for k,x in texts.items() if pred(x)] for pred in sets]
    if all(hits):
     if all(len(h)==1 for h in hits):head=[h[0] for h in hits];has_unique=True
     else:head=None;C['ambiguous_headers']+=1
     continue
    if head is None:continue
    nc,uc,qc,pc,ac=[cells.get(k) for k in head];nm=norm(nc[5]) if nc else '';unit=norm(uc[5]) if uc else ''
    if not nm or not unit or any(t in nm for t in ['小計','合計','總計','總表','工程名稱']):continue
    if not any(c and (c[2] or c[4] or c[5]) for c in (qc,pc,ac)):continue
    has_rows=True;C['candidates']+=1;files['candidates'].add(i)
    if ac and ac[4]:
     C['amount_formula']+=1
     C['amount_formula_numeric_cache' if number(ac) is not None else 'amount_formula_no_numeric_cache']+=1
    if unit in ('式','總價','LS','L.S.'):reason='scope'
    else:
     q,pv,a=map(number,(qc,pc,ac))
     if q is None or pv is None or a is None or q<=0 or pv<=0 or a<0:reason='missing_or_nonpositive_numeric'
     elif qc[4] or pc[4] or not ac[4] or not ac[3]:reason='formula_or_input_not_supported'
     else:
      f=ac[3].replace('$','').replace(' ','').upper().lstrip('=');m=re.fullmatch(r'ROUND\(([^(),]+),([0-8])\)',f);ex=m.group(1) if m else f
      if ex not in (qc[0]+'*'+pc[0],pc[0]+'*'+qc[0]):reason='other_formula'
      else:
       with localcontext() as ctx:
        ctx.prec=40; expected=q*pv
        if expected>D('1e12'):reason='magnitude'
        else:
         reason='eligible'
         if m:
          digits=int(m.group(2));scaled=expected*D(10)**digits;near=abs(scaled-int(scaled)-D('.5'))
          if 0<near<=max(D('1e-8'),abs(scaled)*D('1e-12')):reason='rounding_uncertain'
          expected=expected.quantize(D(10)**-digits,rounding=ROUND_HALF_UP)
         if reason=='eligible':
          reason='eligible_match' if abs(a-expected)<=max(D('1e-8'),abs(expected)*D('1e-12')) else 'eligible_review'
    reasons[reason]+=1;files[reason].add(i)
   C['unique_sheets']+=has_unique;C['sheets_with_rows']+=has_rows
print(json.dumps({'counts':C,'classification':reasons,'file_counts':{k:len(v) for k,v in files.items()},'keyword_cells':terms,'keyword_files':{k:len(v) for k,v in termfiles.items()}},ensure_ascii=False,indent=2))
