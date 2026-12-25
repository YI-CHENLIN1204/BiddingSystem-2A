"""D191. Run on D067 prepare.py split.json. No real quotes or product changes."""
import json
import sys
from itertools import combinations
from statistics import median, mean

def study(d, material, truth_field, divisor, expected):
    truth = {r['project_id']:float(r[truth_field])/divisor for r in d['test_truth']}
    assert len(truth)==24 and all(v>0 for v in truth.values())
    def area(p):
        return float(p['total_floor_area_m2'])
    for n in (0,1,3,6):
        for mode in (['clean'] if not n else ['missing','double','omit_project']):
            errors, absolute, shifts = [], [], []
            for use in ('住宅','廠房'):
                train, test = [[p for p in d[k] if p['use']==use] for k in ('train','test')]
                assert len(train)==len(test)==12
                assert not {p['group'] for p in train}&{p['group'] for p in test}
                density, delta = [], []
                for p in train:
                    rows = [r for r in d['train_boq'] if r['project_id']==p['project_id'] and r['item']==material]
                    base = [r for r in rows if r['count_in_core_material_quantity']=='True']
                    assert len(base)==(8 if material=='rebar' else 4)
                    largest = max(base,key=lambda r:float(r['quantity']))
                    paired = [r for r in rows if r['component_id']==largest['component_id']
                              and r['scope']=='installation_and_auxiliary']
                    assert len(paired)==1 and paired[0]['quantity']==largest['quantity']
                    density.append(sum(float(r['quantity']) for r in base)/divisor/area(p))
                    delta.append(float(largest['quantity'])/divisor/area(p))
                clean = median(density)
                for bad in combinations(range(12),n):
                    sample = [v + (delta[i]*(-1 if mode=='missing' else 1) if i in bad else 0)
                              for i,v in enumerate(density) if not (mode=='omit_project' and i in bad)]
                    center = median(sample)
                    shifts.append(100*(center/clean-1))
                    for p in test:
                        actual = truth[p['project_id']]
                        diff = round(center*area(p)*divisor,2)/divisor-actual
                        errors.append(100*diff/actual)
                        absolute.append(abs(diff))
            mape = mean(map(abs,errors))
            if not n:
                assert abs(mape-expected)<1e-6, mape
            print(material,n,mode,len(errors),*(round(x,5) for x in
                  (mape,mean(absolute),mean(errors),mean(shifts),max(map(abs,shifts)))))

if __name__=='__main__':
    with open(sys.argv[1],encoding='utf8') as f:
        data=json.load(f)
    print('scope n mode evaluations MAPE MAE signed_pct avg_shift_pct max_abs_shift_pct')
    study(data,'rebar','rebar_kg',1000,13.202696)
    study(data,'concrete','concrete_m3',1,12.170479)
