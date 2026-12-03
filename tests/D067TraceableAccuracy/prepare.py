import csv,json,hashlib,sys,collections
from pathlib import Path
p=Path(sys.argv[1])
expected={'boq.csv':'895971861359cd1c589a62e04ad61312add7afc46a63e329e9829441dbd230d2','projects.csv':'913cc80c402a571c14ebf7634e12792b5d360c3b83b569ff72427dbc4cd06af5','truth.csv':'e7cd49fbabcfb669192a01c89e38e3da704bad6431b642e70707e46015aec4be'}
data={}
for n,h in expected.items():
    assert hashlib.sha256((p/n).read_bytes()).hexdigest()==h
    with (p/n).open(encoding='utf-8',newline='') as f:data[n[:-4]]=list(csv.DictReader(f))
# nx/ny reversal excluded; same dimensions/design pairing stays together.
train=[];test=[];split=[]
for x in data['projects']:
    nx,ny,span,f=map(int,(x['nx'],x['ny'],x['span_mm'],x['floors']))
    use=x['use'];level=([3,5,7] if use=='住宅' else [1,2,3]).index(f)
    shape={(2,2):0,(2,3):1,(3,3):2}[tuple(sorted((nx,ny)))]
    span_index=(span-5000)//1000
    group=f'{use}-{shape}-{span_index}-{level}'
    x['group']=group
    if nx>ny:status='MIRROR_EXCLUDED'
    elif (shape+span_index+level)%3==0:status='TEST';test.append(x)
    elif x['design_variant']==('A' if (shape+span_index+level)%2==0 else 'B'):status='TRAIN';train.append(x)
    else:status='UNUSED_TRAIN_SIBLING'
    split.append({'project_id':x['project_id'],'group':group,'status':status})
assert len(train)==len(test)==24 and len({x['group'] for x in train})==24 and len({x['group'] for x in test})==12
assert not {x['group'] for x in train}&{x['group'] for x in test}
assert collections.Counter(x['status'] for x in split)==dict(TRAIN=24,TEST=24,MIRROR_EXCLUDED=24,UNUSED_TRAIN_SIBLING=24)
assert collections.Counter(x['use'] for x in train)==collections.Counter(x['use'] for x in test)=={'住宅':12,'廠房':12}
tr={x['project_id'] for x in train};te={x['project_id'] for x in test}
out=dict(train=train,test=test,train_boq=[x for x in data['boq'] if x['project_id'] in tr],test_truth=[x for x in data['truth'] if x['project_id'] in te],split=split)
Path(sys.argv[2]).write_text(json.dumps(out,ensure_ascii=False),encoding='utf-8')
print('D067 SPLIT',collections.Counter(x['status'] for x in split))
