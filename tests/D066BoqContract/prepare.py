import csv,json,sys,hashlib
from pathlib import Path
p=Path(sys.argv[1]);manifest=json.loads((p/'manifest.json').read_text())
expected={'boq.csv':'895971861359cd1c589a62e04ad61312add7afc46a63e329e9829441dbd230d2','projects.csv':'913cc80c402a571c14ebf7634e12792b5d360c3b83b569ff72427dbc4cd06af5','truth.csv':'e7cd49fbabcfb669192a01c89e38e3da704bad6431b642e70707e46015aec4be'}
data={}
for name,h in expected.items():
    assert hashlib.sha256((p/name).read_bytes()).hexdigest()==h==manifest['sha256'][name]
    with (p/name).open(encoding='utf-8',newline='') as f:data[name[:-4]]=list(csv.DictReader(f))
Path(sys.argv[2]).write_text(json.dumps(data,ensure_ascii=False),encoding='utf-8')
