"""Rules and TF-IDF comparison; no auto use of similarity output."""
from collections import Counter
import json
import numpy as np
from sklearn.feature_extraction.text import TfidfVectorizer
from charge import classify,norm
from panel import REF,VAL,TEST

def doc(r,include_note=True):
    return '|'.join(norm(x) for x in r[:3 if include_note else 2])
assert not ({doc(r) for r in REF}&{doc(r) for r in TEST})
assert not ({doc(r) for r in VAL}&{doc(r) for r in TEST})
labels=['material','labor','bundle']
def fit(note):
    v=TfidfVectorizer(analyzer='char',ngram_range=(2,4),norm='l2')
    x=v.fit_transform([doc(r,note) for r in REF])
    def predict(r):
        scores=(v.transform([doc(r,note)])@x.T).toarray()[0]
        ranked=sorted(((max(scores[i] for i,t in enumerate(REF) if t[-2]==l),l) for l in labels),reverse=True)
        return ranked[0][1],float(ranked[0][0]),float(ranked[0][0]-ranked[1][0])
    return predict

def rule(r):
    return classify(*r[:6])

def summary(rows,preds):
    known=sum(r[-2]!='unknown' for r in rows)
    offered=sum(p!='unknown' for p in preds)
    right=sum(p==r[-2] and p!='unknown' for r,p in zip(rows,preds))
    wrong=sum(p!='unknown' and p!=r[-2] for r,p in zip(rows,preds))
    return dict(n=len(rows),known=known,offered=offered,right=right,wrong=wrong,
                withheld=len(rows)-offered,known_recall=round(right/known,4),
                precision=round(right/offered,4) if offered else None)

def threshold(predict):
    # Predefined grid, choose on validation only. Prefer no bad suggestions;
    # then maximize correct suggestions, then select more conservative boundary.
    results=[]
    for score in (.10,.20,.30,.40,.50,.60,.70,1.01):
        for margin in (.00,.05,.10,.15,.20):
            def decide(r):
                p,s,m=predict(r)
                return p if s>=score and m>margin else 'unknown'
            m=summary(VAL,[decide(r) for r in VAL])
            results.append((-m['wrong'],m['right'],score,margin))
    return max(results)[2:]

def run():
    print('train/val/test',len(REF),len(VAL),len(TEST))
    print('rule_without_note',summary(TEST,[classify(r[0],r[1],'',*r[3:6]).charge for r in TEST]))
    print('rule',summary(TEST,[rule(r).charge for r in TEST]))
    for note in (False,True):
        predict=fit(note)
        score,margin=threshold(predict)
        def retrieval(r):
            p,s,m=predict(r)
            return p if s>=score and m>margin else 'unknown'
        print('raw_top1',note,summary(TEST,[predict(r)[0] if predict(r)[1]>0 else 'unknown' for r in TEST]))
        print('tfidf',note,score,margin,'validation',summary(VAL,[retrieval(r) for r in VAL]),'test',summary(TEST,[retrieval(r) for r in TEST]))
        if note:
            eligible=[r for r in TEST if rule(r).reason=='insufficient_charge_evidence']
            print('raw_unresolved_top1',summary(eligible,[predict(r)[0] if predict(r)[1]>0 else 'unknown' for r in eligible]))
            print('unresolved eligible',summary(eligible,[retrieval(r) for r in eligible]))
            # The rule's unknown remains unknown; ranking only shown for review.
            print('hybrid suggestions',summary(TEST,[rule(r).charge if rule(r).charge!='unknown' else retrieval(r) if rule(r).reason=='insufficient_charge_evidence' else 'unknown' for r in TEST]))
            for i,r in enumerate(TEST,1):
                d=rule(r); p,s,m=predict(r)
                print(i,r[-2],d.charge,d.reason,d.quantity,p,round(s,3),round(m,3),retrieval(r))
    print('quantity_actions',dict(Counter(rule(r).quantity for r in TEST)))
    # D200 subset: compare net and gross errors if weak material and bundle
    # cues were wrongly treated as automatic quantity approvals (illustrative).
    core=TEST[:9]
    for unit in ('KG','M3'):
        rows=[r for r in core if r[3]==unit]
        for name,admit in [('material_only',{'material'}),('material_and_bundle',{'material','bundle'})]:
            truth=sum(r[4] for r in rows if r[-1])
            missed=sum(r[4] for r in rows if r[-1] and rule(r).charge not in admit)
            extra=sum(r[4] for r in rows if not r[-1] and rule(r).charge in admit)
            print('D200 counterfactual',unit,name,'truth',truth,'missing',missed,'excess',extra)
    assert all(rule(r).quantity.endswith(('review','candidate')) for r in TEST)
    assert all(rule(r).quantity=='duplicate_review' for r in TEST if r[5])
    assert all(rule(r).quantity=='scope_unit_quantity_review' for r in TEST if r[3] in ('式','車'))
    assert all(rule(r).charge=='unknown' for r in TEST if r[-2]=='unknown' and rule(r).reason!='insufficient_charge_evidence')
if __name__=='__main__': run()
