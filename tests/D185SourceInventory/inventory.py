"""D185 private inventory, Python 3.12, openpyxl 3.1.5, xlrd 2.0.1.
Run with a trusted ZIP path and the second quantity column label as arguments.
Keep all logs private (library warnings may identify sheets).
Text matches are leads only. No formulas are executed or quantities approved.
"""
import zipfile,io,re,sys,xlrd,openpyxl,collections,unicodedata
from xml.etree import ElementTree as ET
from openpyxl.utils.cell import coordinate_to_tuple
def clean(s):
 return re.sub(r'\s+','',unicodedata.normalize('NFKC',s)).upper()
def sheets(data,old):
 if old:
  b=xlrd.open_workbook(file_contents=data,on_demand=True)
  for sh in b.sheets():
   yield sh.name,{(r+1,c+1):v for r in range(sh.nrows) for c,v in enumerate(sh.row_values(r)) if isinstance(v,str) and v.strip()}
 else:
  b=openpyxl.load_workbook(io.BytesIO(data),read_only=True,data_only=True,keep_links=False)
  for sh in b:
   d={}
   with b._archive.open(sh._worksheet_path) as f:
    for _,e in ET.iterparse(f):
     if e.tag.endswith('}c'):
      t=e.get('t');v=e.findtext('{*}v')
      if t=='s': v=sh._shared_strings[int(v)]
      elif t=='inlineStr':v=''.join(i.text or '' for i in e.findall('./{*}is/.//{*}t'))
      elif t!='str':v=None
      if v and v.strip():d[coordinate_to_tuple(e.get('r'))]=v
      e.clear()
     elif e.tag.endswith('}row'):e.clear()
   yield sh.title,d
  b.close()
from openpyxl.utils import get_column_letter
def audit(path, second_header):
 z=zipfile.ZipFile(path)
 assert z.testzip() is None
 hits=collections.defaultdict(set)
 def add(tag,*keys):hits[tag].add(keys)
 for i,n in enumerate(z.namelist()):
  if not n.lower().endswith(('.xlsx','.xls')): continue
  ext=n.split('.')[-1].lower()
  data=z.read(n)
  add(ext,i)
  formulas=None
  for j,(title,d) in enumerate(sheets(data,ext=='xls')):
   add(ext+' sheets',i,j)
   if re.search('說明|規範|分析|附註|須知|備註|契約',title):add('named sheets',i,j)
   if '說明' in title:add('instructions',i,j)
   notes=set()
   for (r,c),v in sorted(d.items()):
    if v=='備註':
     notes.add(c);add('remark headers',i,j)
    if v in ('數量','工程數量','預估數量','標單數量','合約數量'):add('qty header',i,j)
    if v=='數量' and any(d.get((r,b))==second_header for b in range(1,32)):add('parallel qty',i,j)
    if c in notes and v!='備註' and re.search('損耗|工資|含料|另計|供料|甲供|連工帶料|不含材',v):add('note hints',i,j,r)
    if not re.search('鋼筋|SD280|SD420|混凝土|預拌|模板|模版|清水模|系統模',v):continue
    add('target text',i,j,r)
    if '損耗' in v:add('loss text',i,j,r)
    if '連工帶料' in v:add('bundle text',i,j,r)
    if '不含材料' in v:add('without material',i,j,r)
    if '鋼筋' in v and '連工帶料' in v and '加工' in v:add('rebar bundled processing',i,j,r)
    if ext=='xls' or '鋼筋' not in v or not re.search('加工|綁紮',v) or d.get((r,c+1)) not in ('噸','T','公噸','TON','KG','公斤'):continue
    if not all('鋼筋' in d.get((a,c),'') and '材料費' in d[a,c] and d.get((a,c+1))==d[r,c+1] for a in (r-2,r-1)):continue
    if not any(d.get((h,c+2))=='數量' for h in range(1,r)):continue
    add('adjacent pair',i,j,r)
    col=get_column_letter(c+2)
    if formulas is None:formulas=openpyxl.load_workbook(io.BytesIO(data),read_only=True,data_only=False,keep_links=False)
    f=formulas.worksheets[j].cell(r,c+2).value
    if clean(str(f)).replace('$','')==f'=SUM({col}{r-2}:{col}{r-1})':add('sum reuse',i,j,r)
  if formulas:formulas.close()
 for tag,keys in sorted(hits.items()):print(tag,len(keys),'files',len({k[0] for k in keys}))
if __name__=='__main__':audit(sys.argv[1], clean(sys.argv[2]))
