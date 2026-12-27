"""D201 research only. Classify a charge cue, separately from physical quantity.
No material mapping, automatic acceptance, database or price changes.
Input name/spec/note must be distinct source fields; never pass full-row notes.
"""
import re
import unicodedata
from dataclasses import dataclass

def norm(x):
    return re.sub(r'\s+', '', unicodedata.normalize('NFKC', x or '').upper())

@dataclass(frozen=True)
class Decision:
    charge: str
    reason: str
    quantity: str

# Conservative literal evidence. A bare process word is not proof of labor-only.
LABOR = re.compile(r'純工(?:資|錢)?(?!料)|僅(?:含|計)?工(?:資|錢)|只(?:含|計)?工(?:資|錢)|工資(?:專列)?$|人工費$|施工費$|甲供|業主供料|不含(?:任何)?(?:材料|料)(?:費)?')
MATERIAL = re.compile(r'純料(?:錢)?|僅(?:含|計)?材(?:料)?費|只(?:含|計)?材(?:料)?費|材料費$|不含(?:加工|綁紮|澆置)?(?:工資|人工|施工費)|工資另(?:列|計)')
BUNDLE = re.compile(r'連工帶料|工料(?:合計|合一|全含)|包工包料|供料[及與](?:施工|安裝)|材料[及與](?:加工|綁紮)|含(?:材料及人工|料及工資)')
OTHER = re.compile(r'續接器|套筒|接頭|試驗費|檢驗費|運費補貼|出車費|清運費')
NEGATED = re.compile(r'非甲供|純工料|非連工帶料|不含連工帶料|不含供料|未含|不計入|不得計入|不包括|非純工|不含材料費但|不含材料[及與]')
UNRESOLVED = re.compile(r'依(?:契約|附件|說明)|待確認|另議|另見|或|兩者擇一|不明|損耗|重複')
PROCESS = re.compile(r'加工|綁紮|彎紮|組立|澆置|澆灌|搗築|壓送|泵送|拆除')
FAMILY = {'rebar':re.compile(r'鋼筋|SD(?:280|420|490|550)W?(?![A-Z0-9])'),
          'concrete':re.compile(r'混凝土|預拌砼')}
UNITS = {'rebar':{'KG','公斤','千克','T','噸','公噸'},
         'concrete':{'M3','立方公尺','立方米'}}

def classify(name,spec='',note='',unit='',quantity=None,linked=False):
    n,s,b=map(norm,(name,spec,note))
    fields=(n,s,b)
    text='|'.join(fields)
    families=[f for f,rx in FAMILY.items() if rx.search(n+'|'+s)]
    # Conflicting or explicitly unresolved source evidence always holds.
    if NEGATED.search(text) or UNRESOLVED.search(text):
        charge,reason='unknown','negation_or_unresolved'
    elif OTHER.search(text):
        standalone=bool(OTHER.search(n) and not re.search(r'含|及|與|連工帶料|材料費',n)) and not OTHER.search(b)
        charge,reason='unknown','other_charge' if standalone else 'mixed_charge_review'
    else:
        # Remove explicit exclusions before looking for a contradictory cue.
        cleaned=tuple(re.sub(r'不含(?:加工|綁紮|澆置)?(?:工資|人工|施工費)','',x) for x in fields)
        labs=any(LABOR.search(x) for x in cleaned)
        mats=any(MATERIAL.search(x) for x in fields)
        bundles=any(BUNDLE.search(x) for x in fields)
        # "材料費" inside "不含材料費" is not affirmative.
        mats=any(MATERIAL.search(re.sub(r'不含(?:任何)?材料費','',x)) for x in fields)
        # Explicit bundle can mention labor; retain true contradictory exclusive terms.
        if sum((labs,mats,bundles))>1:
            charge,reason='unknown','conflicting_evidence'
        elif bundles:
            charge,reason='bundle','explicit_bundle'
        elif labs:
            charge,reason='labor','explicit_labor'
        elif mats:
            charge,reason='material','explicit_material'
        elif not PROCESS.search(text) and re.search(r'鋼筋材料$|預拌混凝土$|混凝土材料$',n):
            charge,reason='material','weak_material_name'
        else:
            charge,reason='unknown','insufficient_charge_evidence'
    if charge=='labor' or reason=='other_charge':
        action='exclude_candidate'
    elif len(families)!=1 or norm(unit) not in UNITS.get(families[0],set()) or quantity is None or quantity<=0:
        action='scope_unit_quantity_review'
    elif linked:
        action='duplicate_review'
    elif charge=='bundle':
        action='bundle_quantity_review'
    elif charge=='material':
        action='material_quantity_review'
    else:
        action='charge_review'
    return Decision(charge,reason,action)
