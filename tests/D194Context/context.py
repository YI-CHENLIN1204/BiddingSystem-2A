"""D194 private ZIP, D073 ZIP, D076 workbook. No quantities authorized."""
import sys, csv, io, re, zipfile
from pathlib import Path
from collections import Counter, defaultdict
import openpyxl
root=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(root/'D185SourceInventory'),str(root/'D193MaterialLayers')]
from inventory import sheets
from layers import inspect,norm

def signals(text):
    phrases={
        'supply':r'(?<!不)(?<!未)(?<!非)(?:連工帶料|工料合併|含料|含材料|含鋼筋材料|供料及施工|材料及加工)',
        'labor':r'純工資|僅含工資|不含材料|材料另計|甲供|業主供料',
        'award':r'業主已發包',
        'loss':r'損耗|耗損',
        'scope':r'含景觀數量|不含穿梁補強|含地下室外牆|含開工',
        'revision':r'調整更正數量|建議.*加重',
        'weld':r'熔接工法',
    }
    return {tag for tag,rx in phrases.items() if re.search(rx,text)}

def read(z,name):
    return list(csv.DictReader(io.StringIO(z.read(name).decode('utf-8-sig'))))

def run(source,register,review):
    b=openpyxl.load_workbook(review,read_only=True,data_only=True)
    chapters={r[0]:r for r in list(b['章節確認'].values)[1:]}
    service={(r[0],int(r[4])) for r in list(b['重複量證據'].values)[1:]}
    q=[r for title in ('料工待審','材料數量') for r in list(b[title].values)[1:]
       if inspect(r[3],r[4]).charge=='service_cue']
    b.close()
    with zipfile.ZipFile(register) as reg:
        files={r['file_id']:r['原始檔案'] for r in read(reg,'01_file_review.csv')}
        titles={r['sheet_id']:r['工作表名稱'] for r in read(reg,'02_sheet_review.csv')}
    needed={r[1] for r in q}
    source_rows={}
    with zipfile.ZipFile(source) as z:
        assert z.testzip() is None
        for f in sorted({s.split('-')[0] for s in needed}):
            path=files[f]
            for j,(title,values) in enumerate(sheets(z.read(path),path.lower().endswith('.xls')),1):
                sid=f+'-S%02d'%j
                if sid not in needed: continue
                assert title==titles[sid]
                block=defaultdict(dict)
                for (row,col),v in values.items(): block[row][col]=norm(v)
                source_rows[sid]=block
    assert len(q)==len({(r[1],r[2]) for r in q})==73
    stats=Counter()
    for chapter,sid,r,name,unit,*_ in q:
        r=int(r)
        rec=chapters[chapter]
        lo,hi=map(int,rec[6].split('–'))
        block=source_rows[sid]
        assert rec[5]==sid and lo<=r<=hi and norm(name) in block[r].values()
        extras=[v for v in block[r].values() if v not in {norm(name),norm(unit)}]
        tags=signals('|'.join(extras))
        stats.update(sorted(tags))
        stats['other_chinese_text']+=any(re.search('[一-龥]',v) for v in extras)
        stats['linked_service']+=(sid,r) in service
        stats['review_clue']+=bool(tags or (sid,r) in service)
        stats['service_plus_material_word']+=bool(re.search('預拌混凝土|混凝土,預拌',norm(name)))
        stats['chapter_heading_bundle']+='連工帶料' in '|'.join(block[lo].values())
        family=inspect(name,unit).family
        nearby=[v for i in range(max(lo,r-3),min(hi,r+3)+1) if i!=r
                for v in block[i].values() if inspect(v,unit).family==family]
        stats['near_material_word']+=any('材料' in v for v in nearby)
        def grades(v):
            return set(re.findall(r'SD[0-9]+W?',norm(v)))
        stats['different_grade_near_material']+=any(
            '材料' in v and grades(name) and grades(v) and grades(name).isdisjoint(grades(v))
            for v in nearby)
        stats['connector_bundle_heading']+='續接器連工帶料' in '|'.join(block[lo].values())
        if (sid,r) in service:
            stats['queue_link']+=1
        elif 'award' in tags:
            stats['queue_award']+=1
        elif tags:
            stats['queue_note']+=1
        else:
            stats['queue_no_rule']+=1
        stats['near_same_family']+=bool(nearby)
    print(len(q),len(needed),len({s.split('-')[0] for s in needed}),stats)

if __name__=='__main__':
    assert signals('不含材料')=={'labor'}
    assert signals('鋼筋連工帶料')=={'supply'}
    assert signals('業主已發包')=={'award'}
    assert signals('加5%損耗')=={'loss'}
    assert signals('涉及熔接工法者須採SD420W')=={'weld'}
    run(*sys.argv[1:])
