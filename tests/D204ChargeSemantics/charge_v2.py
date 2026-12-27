"""D204 research-only charge candidates. No automatic quantity decisions.
Keep D201 unchanged. Recognize bounded negation spans before positive cues;
a revision, mixed evidence, or unsupported negation stays reviewable.
"""
import re
from charge import (norm, Decision, classify as v1, FAMILY, UNITS,
                    LABOR, MATERIAL, BUNDLE, OTHER, PROCESS, UNRESOLVED)

# These spans are literal charge/cost evidence, not verified contract scope.
# Avoid matching a prefix of a longer scope list.
NEG_LABOR=re.compile(r'(?:不包含|不包括|不含|未含|不計)(?:加工|綁紮|澆置|澆灌)?(?:人工費?|工資|施工費)(?![及與或、以])')
NEG_MATERIAL=re.compile(r'(?:不包含|不包括|不含|未含|不計)(?:任何)?(?:(?:鋼筋|混凝土)(?:本體)?)?(?:材料費?|料費|料)(?![及與或、以])')
NOT_OWNER=re.compile(r'非(?:業主供料|甲供)')
OWN_MATERIAL=re.compile(r'(?:由)?(?:承包商|包商|施工廠商)(?:自行)?(?:購料|採購材料|自備(?:鋼筋|混凝土))')
SEPARATE_LABOR=re.compile(r'(?:人工費|工資|加工費)(?:另列|另計|分列)(?!本)')
LABOR_EXTRA=re.compile(r'(?:僅為|只為|僅含|只含|純)人工(?:費)?|料款由業主支付|業主自購(?:鋼筋|混凝土)')
MATERIAL_EXTRA=re.compile(r'材料價款|料款$')
BUNDLE_EXTRA=re.compile(r'(?:只計|僅計)工料費|料由施作廠商供應')
REVISION=re.compile(r'變更|修訂|調整後|原契約|原約|原先|改為|改列|改由|今改|取消|追加|減作')
UNHANDLED_NEGATION=re.compile(r'不含|未含|不計|不包含|不包括|不需|不須|不再|非|不得|除外|以外|除(?:了)?|另(?:計|列)|分開計價')
# Scope lists and exceptions can reverse the meaning of any isolated token.
QUALIFIER=re.compile(r'除外|以外|但是|惟|但|除(?:了)?|未定|備選|不一定')
 
def decide(name,spec='',note='',unit='',quantity=None,linked=False):
    n,s,b=map(norm,(name,spec,note))
    fields=(n,s,b); text='|'.join(fields)
    old=v1(name,spec,note,unit,quantity,linked)
    family=[f for f,rx in FAMILY.items() if rx.search(n+'|'+s)]
    def out(charge,reason):
        if charge=='labor':
            action='exclude_candidate'
        elif len(family)!=1 or norm(unit) not in UNITS.get(family[0],set()) or quantity is None or quantity<=0:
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
    if REVISION.search(text):
        return out('unknown','contract_change_review')
    if QUALIFIER.search(text) or UNRESOLVED.search(text):
        return out('unknown','qualifier_or_uncertain')
    if OTHER.search(text):
        return old if old.reason=='other_charge' else out('unknown','other_or_mixed_charge_review')
    # Do not read a negated positive token a second time.
    negative_labor=any(NEG_LABOR.search(x) for x in fields)
    negative_material=any(NEG_MATERIAL.search(x) for x in fields)
    not_owner=any(NOT_OWNER.search(x) for x in fields)
    owner_material=any(OWN_MATERIAL.search(x) for x in fields)
    separate_labor=any(SEPARATE_LABOR.search(x) for x in fields)
    # Detect lists where a second charge may also be in the negated scope.
    if re.search(r'(?:不包含|不包括|不含|未含|不計)[^，。；;|]{1,25}(?:及|與|、)[^，。；;|]{0,15}(?:材料|工資|人工|料費)',text):
        return out('unknown','multi_charge_negation_review')
    # Protect against matches inside longer negated bundle or double-negative wording.
    if re.search(r'不含連工帶料|非連工帶料|非純工|純工料|並非不|不是不|不得不',text):
        return out('unknown','complex_negation_review')
    cleaned=tuple(SEPARATE_LABOR.sub('',NOT_OWNER.sub('',NEG_MATERIAL.sub('',NEG_LABOR.sub('',x)))) for x in fields)
    remainder='|'.join(cleaned)
    if UNHANDLED_NEGATION.search(remainder):
        return out('unknown','unhandled_negation_review')
    if not_owner and not owner_material:
        return out('unknown','supplier_scope_unconfirmed')
    # Operation words alone do not prove labor; only bounded affirmative cues.
    lab=negative_material or any(LABOR.search(x) or LABOR_EXTRA.search(x) for x in cleaned)
    mat=negative_labor or separate_labor or (not_owner and owner_material) or any(MATERIAL.search(x) or MATERIAL_EXTRA.search(x) for x in cleaned)
    bundle=any(BUNDLE.search(x) or BUNDLE_EXTRA.search(x) for x in cleaned)
    if owner_material and PROCESS.search(remainder) and not negative_labor and not separate_labor:
        bundle=True
    # Affirmative material inclusion does not prove pure material charge.
    # But it contradicts a labor-only suggestion, unless explicitly negated.
    if lab and re.search(r'(?:已含|包含|含有|含)(?:原料|鋼筋本體|混凝土本體|材料)(?!費?另)', remainder):
        return out('unknown','labor_with_material_evidence')
    if sum((lab,mat,bundle))>1:
        return out('unknown','conflicting_charge_evidence')
    if lab:
        return out('labor','labor_charge_evidence')
    if mat:
        return out('material','material_charge_evidence')
    if bundle:
        return out('bundle','bundle_charge_evidence')
    return old
