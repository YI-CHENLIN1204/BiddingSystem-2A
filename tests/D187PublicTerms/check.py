"""D187. Same private CLI inputs as D186. No production writes or labels."""
import sys
from pathlib import Path
from collections import Counter
import re
import numpy as np
from sklearn.feature_extraction.text import TfidfVectorizer

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'D186GroupedRetrieval'))
import pilot

# Chapter identifiers only document provenance. These are search terms, not IDs.
# Taoyuan public works 03110 (revision table), 03210 (2025); WRA 03310 §2.2.
TERMS = {
    '03110': ('場鑄結構混凝土用模板','模板','模板拆除','拆模'),
    '03210': ('鋼筋','竹節鋼筋','鋼筋機械式續接','鋼筋加工','鋼筋排紮及組立'),
    '03310': ('結構用混凝土','混凝土','預拌混凝土','工地拌和混凝土','混凝土澆置')
}
PUBLIC = {s for words in TERMS.values() for s in words}

def grades(s):
    return set(re.findall(r'SD[0-9]+W?', s))

def strength(s):
    if '混凝土' not in s and '預拌' not in s:
        return set()
    return set(re.findall(r'[0-9]+(?:[.][0-9]+)?(?:KG[F]?/CM2|PSI|MPA)',s))

def charge(s):
    cues = set()
    if re.search('不含材料|材料另計|純工資|僅含工資',s):
        cues.add('excluded_material')
    if re.search('(?<!不)(?<!非)(?<!未)連工帶料|材料[及與]加工',s):
        cues.add('bundle')
    if '材料費' in s:
        cues.add('material_word')
    return cues

def best(pool, scores):
    high = scores.max()
    if high <= 0:
        return ()
    return tuple(pool[i] for i in np.flatnonzero(np.isclose(scores,high,atol=1e-12,rtol=0)))

def compare(names, groups, queries, qgroups):
    result = [Counter() for _ in range(5)]
    for group in sorted(set(qgroups)):
        base = sorted(set(names[groups != group]))
        added = sorted(PUBLIC - set(base))
        pool = base + added
        q = queries[qgroups == group]
        def simulate(training):
            v = TfidfVectorizer(analyzer='char',ngram_range=(2,4),lowercase=False).fit(training)
            return (v.transform(q) @ v.transform(pool).T).toarray()
        old, new = simulate(base), simulate(pool)
        for s,x,y in zip(q,old,new):
            a = best(base,x[:len(base)])
            valid = np.array([(not grades(s) or grades(s)==grades(t)) and charge(s)==charge(t) for t in pool])
            strict = valid & np.array([not strength(s) or strength(s)==strength(t) for t in pool])
            for counts,top in zip(result,[a,best(pool,x),best(pool,y),best(pool,y*valid),best(pool,y*strict)]):
                counts['rows']+=1
                if a != top:
                    counts['changed']+=1
                if not top:
                    counts['empty']+=1
                    continue
                if len(top)>1:
                    counts['tie']+=1
                    continue
                t, = top
                if strength(s) and strength(s)!=strength(t):
                    counts['strength_mismatch']+=1
                    if t in added:
                        counts['public_missing_strength']+=1
                if t in added:
                    counts['public']+=1
                    counts[t]+=1
                if s == t:
                    counts['exact']+=1
                if grades(s) and not grades(t):
                    counts['missing_grade']+=1
                elif grades(s) and grades(s).isdisjoint(grades(t)):
                    counts['grade_conflict']+=1
                if charge(s) and not charge(s).issubset(charge(t)):
                    counts['lost_charge_cue']+=1
                if a != top and t in added and grades(s):
                    counts['public_lost_grade']+=1
    for label,c in zip(['original','frozen_idf','refit_idf','screened','strict'],result):
        print(label,dict(c))
    return result

if __name__ == '__main__':
    pilot.rank = compare
    pilot.run(*sys.argv[1:])
