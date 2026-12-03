"""Create a closed, checksummed archive of only public-source synthetic evidence."""
import hashlib,json,sys,zipfile,shutil
from pathlib import Path
root=Path(sys.argv[1]);source=Path(sys.argv[2]);prior=Path(sys.argv[3]);out=Path(sys.argv[4])
assert not out.exists()
meta=json.loads((root/'metadata.json').read_text())
assert meta['source']=='SYNTHETIC' and meta['history_eligible'] is False
assert len(meta['projects'])==24 and len(meta['targets'])==4 and len(meta['review'])==672
assert sum(x['action']=='MANUAL_MAP' for x in meta['review'])==288
assert all(x['price_included'] for x in meta['review'])
assert all(not x['history_eligible'] for x in meta['projects']+meta['targets'])
assert len(list((root/'history').glob('*.xlsx')))==24 and len(list((root/'targets').glob('*.xlsx')))==4
source_dir=root/'source';source_dir.mkdir()
for name in ['boq.csv','projects.csv','truth.csv','manifest.json','sources.json']:
    if (source/name).is_file():shutil.copyfile(source/name,source_dir/name)
evidence=root/'evidence';evidence.mkdir()
scenarios=json.loads((prior/'scenarios.json').read_text())
assert scenarios['errors']==[] and scenarios['savedRuns']==8 and len(scenarios['report'])==4
for scenario,lights in zip(scenarios['report'],[['Green']*3,['Red','Red','Green'],['Green','Green','Red'],['Gray']*3]):
    assert [x['light'] for x in scenario['results']]==lights
    if lights[0]=='Gray':assert all(x['referenceCount']==0 and x['median'] is None for x in scenario['results'])
shutil.copyfile(prior/'scenarios.json',evidence/'D070-scenarios.json')
for name in ['normal-quantity.png','normal-price.png','quantity-only-quantity.png','quantity-only-price.png','price-only-quantity.png','price-only-price.png','insufficient-quantity.png','insufficient-price.png','restored-v1.png']:
    p=prior/name
    assert p.read_bytes()[:8]==b'\x89PNG\r\n\x1a\n'
    shutil.copyfile(p,evidence/name)
for p in root.rglob('*.xlsx'):
    with zipfile.ZipFile(p) as z:assert z.testzip() is None
files=sorted(p for p in root.rglob('*') if p.is_file())
assert all(p.suffix in {'.xlsx','.json','.csv','.png','.md'} for p in files)
manifest={'source':'SYNTHETIC','history_eligible':False,'product_candidate':'ec457b1f43e505729649c781fc656441cf2c1318','validated_scenario_commit':'d9d50991980b09ca95961491704509036dd15f9e','source_run':47039677218,'scenario_run':47090947690,'files':{p.relative_to(root).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in files}}
(root/'PACKAGE_MANIFEST.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False))
with zipfile.ZipFile(out,'w',compression=zipfile.ZIP_DEFLATED) as z:
    for p in sorted(root.rglob('*')):
        if p.is_file():z.write(p,p.relative_to(root).as_posix())
with zipfile.ZipFile(out) as z:
    assert z.testzip() is None
    m=json.loads(z.read('PACKAGE_MANIFEST.json'))
    assert set(z.namelist())==set(m['files'])|{'PACKAGE_MANIFEST.json'}
    assert all(hashlib.sha256(z.read(p)).hexdigest()==h for p,h in m['files'].items())
print('D071 PACKAGE VERIFIED',len(manifest['files']),'payload files; ZIP CRC and all SHA256 PASS',out.stat().st_size,'bytes')
