"""Run with the same four private files as D186. No unit conversions or writes."""
from collections import Counter
from pathlib import Path
import sys
import re
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'D187PublicTerms'))
from check import PUBLIC, grades, strength, charge, best, pilot, TfidfVectorizer

def expanded(text):
    return strength(re.sub(r'(?<=/CM)[*^]2', '2', text))

def units(specs):
    return {re.sub(r'^[0-9.]+', '', x) for x in specs}

def dual_psi(query, candidate):
    # Only suggest a single explicit PSI shared with a dual-labelled query.
    q, t = expanded(query), expanded(candidate)
    return (len(q)==2 and units(q) in ({'KG/CM2','PSI'},{'KGF/CM2','PSI'})
            and len(t)==1 and units(t)=={'PSI'} and t < q)

def diagnose(names, groups, queries, qgroups):
    stats = Counter()
    misses = []
    for group in sorted(set(qgroups)):
        ref = sorted(set(names[groups != group]))
        pool = ref + sorted(PUBLIC - set(ref))
        test = queries[qgroups == group]
        vec = TfidfVectorizer(analyzer='char',ngram_range=(2,4),lowercase=False)
        matrix = vec.fit_transform(pool)
        sim = (vec.transform(test) @ matrix.T).toarray()
        for s,scores in zip(test,sim):
            g, q, c = grades(s), strength(s), charge(s)
            ok = np.array([(not g or grades(t)==g) and charge(t)==c for t in pool])
            strict = ok & np.array([not q or strength(t)==q for t in pool])
            original = best(pool,scores*strict)
            wider = ok & np.array([not expanded(s) or expanded(t)==expanded(s) for t in pool])
            corrected = best(pool,scores*wider)
            if corrected:
                stats['expanded_unique' if len(corrected)==1 else 'expanded_tie']+=1
            elif len(expanded(s))==2:
                extra = best(pool,scores*ok*np.array([dual_psi(s,t) for t in pool]))
                if len(extra)==1:
                    stats['review_new' if not original else 'review_prior']+=1
                elif extra:
                    stats['review_tie']+=1
            if original:
                stats['strict_unique' if len(original)==1 else 'tie']+=1
                if corrected!=original:
                    stats['parser_changed_existing']+=1
                continue
            misses.append((group,s))
            if corrected:
                stats['parser_recovered']+=1
            positive = [t for t,v in zip(pool,scores) if v>0]
            if g and not q:
                same = [t for t in positive if grades(t)==g]
                if same:
                    stats['charge_only']+=1
                elif len(g)>1:
                    stats['multi_grade']+=1
                else:
                    stats['single_grade']+=1
                if any(grades(t)==g for t in pool):
                    stats['grade_in_pool']+=1
                if c and not any(charge(t)==c for t in positive):
                    stats['also_missing_charge']+=1
            elif q and not g:
                assert any(ok & (scores>0))
                stats['+'.join(sorted(units(q)))]+=1
                if any(strength(t)==q for t in pool):
                    stats['strength_in_pool']+=1
                if len(q)>1:
                    shortlist = best(pool,scores*ok*np.array([dual_psi(s,t) for t in pool]))
                    stats['dual_unique' if len(shortlist)==1 else 'dual_other']+=1
                elif any(q < expanded(t) for t in positive):
                    stats['single_in_dual_reference']+=1
            else:
                stats['other']+=1
    assert stats['strict_unique']+stats['tie']+len(misses)==len(queries)
    print('misses/groups/names',len(misses),len(set(i for i,_ in misses)),
          len(set(s for _,s in misses)),dict(stats))
    return stats

def tests():
    q='140KG/CM2(2000PSI)預拌混凝土'
    assert dual_psi(q,'2000PSI混凝土')
    assert not dual_psi(q,'2500PSI混凝土')
    assert not dual_psi(q,'2000PSI混凝土(145KG/CM*2)')
    assert not dual_psi('140KG/CM2預拌混凝土','2000PSI混凝土')
    assert expanded('280KG/CM^2混凝土')=={'280KG/CM2'}
    assert grades('SD420W')!=grades('SD420')

if __name__=='__main__':
    tests()
    pilot.rank = diagnose
    pilot.run(*sys.argv[1:])
