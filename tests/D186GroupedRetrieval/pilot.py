"""D186. Pass D073.zip D074.zip D076.xlsx D077.zip, in that order.
Private inputs only. Counts describe retrieval, never engineering truth.
"""
import csv, io, re, sys, unicodedata, zipfile
from collections import Counter
import openpyxl
import numpy as np
from sklearn.feature_extraction.text import TfidfVectorizer

def table(path, num):
    with zipfile.ZipFile(path) as z:
        if z.testzip() is not None:
            raise ValueError('CRC')
        name, = [n for n in z.namelist() if n.startswith(f'{num:02}_') and n.endswith('.csv')]
        return list(csv.DictReader(io.StringIO(z.read(name).decode('utf-8-sig'))))

def norm(x):
    return re.sub(r'\s+', '', unicodedata.normalize('NFKC', str(x)).upper())

def run(files, rows, review, cases):
    groups = {}
    for i, case in enumerate(table(cases, 1)):
        for f in case['來源檔案ID_D073'].split(';'):
            assert f not in groups
            groups[f] = i
    assert set(groups) == {x['file_id'] for x in table(files, 1)}
    for pair in table(files, 3):
        assert groups[pair['候選檔案A']] == groups[pair['候選檔案B']]
    print('files/groups',len(groups),len(set(groups.values())))
    records = table(rows, 2)
    idx = {(x['sheet_id'], x['row']): norm(x['name']) for x in records}
    assert len(idx) == len(records)
    print('qty evidence',Counter(x['qty_evidence'] for x in records))
    wb = openpyxl.load_workbook(review,read_only=True,data_only=True)
    pool = {}
    seen = set()
    for title in ['章節確認','料工待審','材料數量']:
        head,*body = wb[title].values
        if title == '章節確認':
            print('approved columns',sum(bool(r[head.index('最終數量欄')]) for r in body),len(body))
            continue
        keys = [(r[1],str(r[2])) for r in body]
        pool[title] = [(k[0],norm(r[3])) for k,r in zip(keys,body)]
        assert len(set(keys))==len(keys) and seen.isdisjoint(keys)
        seen.update(keys)
        print(title,len(body),Counter(r[8] for r in body), 'linked',sum(k in idx for k in keys),
              'same name',sum(idx.get(k)==norm(r[3]) for k,r in zip(keys,body)))
    wb.close()
    names = np.array([norm(x['name']) for x in records])
    grp = np.array([groups[x['sheet_id'].split('-')[0]] for x in records])
    assert all(names)
    print('rows/groups/distinct',len(names),len(set(grp)),len(set(names)))
    pool['source'] = [(x['sheet_id'],norm(x['name'])) for x in records]

    for title,queries in pool.items():
        print(title)
        query_groups = np.array([groups[s.split('-')[0]] for s,_ in queries])
        rank(names,grp,np.array([name for _,name in queries]),query_groups)

def rank(names,grp,queries,query_groups):
    counts = Counter()
    for g in sorted(set(query_groups)):
        train = sorted(set(names[grp!=g]))
        vec = TfidfVectorizer(analyzer='char',ngram_range=(2,4),lowercase=False)
        ref = vec.fit_transform(train)
        test = queries[query_groups==g]
        sim = (vec.transform(test) @ ref.T).toarray()
        for name, scores in zip(test,sim):
            def grades(t):
                return set(re.findall(r'SD[0-9]+W?',t))
            required = grades(name)
            top = float(scores.max())
            tied = np.flatnonzero(np.isclose(scores,top,rtol=0,atol=1e-12))
            label = ('exact' if name in train else 'zero' if top==0 else
                     'tie' if len(tied)>1 else 'unique')
            counts[label]+=1
            if label=='unique':
                other = train[tied[0]]
                # Diagnostic only. A mismatch flags review, not necessarily an error.
                def specs(t):
                    return set(re.findall(r'SD[0-9]+W?|#[0-9]+|[0-9]+(?:[.][0-9]+)?(?:PSI|KG/CM2)',t))
                if specs(name) and specs(other) and specs(name)!=specs(other):
                    counts['different_spec_sets']+=1
                for pattern,key in [(r'SD[0-9]+W?', 'grade'),(r'[0-9]+(?:[.][0-9]+)?KG/CM2','strength')]:
                    a,b = (set(re.findall(pattern,t)) for t in (name,other))
                    if a and b and a.isdisjoint(b):
                        counts[key+'_disjoint']+=1
                if required and required.isdisjoint(grades(other)) and grades(other):
                    valid = [float(score) for score,t in zip(scores,train)
                             if score>0 and grades(t)==required]
                    if not valid:
                        counts['no_same_grade']+=1
                    elif sum(abs(x-max(valid))<=1e-12 for x in valid)>1:
                        counts['tied_same_grade']+=1
                    else:
                        counts['unique_same_grade']+=1
                if any(word in name or word in other for word in ['加工','綁紮','連工帶料','工資','不含材料']):
                    counts['labor_cue']+=1
    assert sum(counts[k] for k in ('exact','zero','tie','unique'))==len(queries)
    print(counts)

if __name__=='__main__':
    run(*sys.argv[1:])
