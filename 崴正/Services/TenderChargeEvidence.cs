using System.Text;
using System.Text.RegularExpressions;
namespace 崴正.Services;

// D204 read-only hypothesis. No material quantity, price, mapping or history authorization.
public static class TenderChargeEvidence
{
    public sealed record Decision(string Charge, string Reason, string Action);
    private static string Norm(string? x) => Regex.Replace((x??"").Normalize(NormalizationForm.FormKC).ToUpperInvariant(), @"\s+", "");
    private static readonly Regex LABOR = new(@"純工(?:資|錢)?(?!料)|僅(?:含|計)?工(?:資|錢)|只(?:含|計)?工(?:資|錢)|工資(?:專列)?$|人工費$|施工費$|甲供|業主供料|不含(?:任何)?(?:材料|料)(?:費)?");
    private static readonly Regex MATERIAL = new(@"純料(?:錢)?|僅(?:含|計)?材(?:料)?費|只(?:含|計)?材(?:料)?費|材料費$|不含(?:加工|綁紮|澆置)?(?:工資|人工|施工費)|工資另(?:列|計)");
    private static readonly Regex BUNDLE = new(@"連工帶料|工料(?:合計|合一|全含)|包工包料|供料[及與](?:施工|安裝)|材料[及與](?:加工|綁紮)|含(?:材料及人工|料及工資)");
    private static readonly Regex OTHER = new(@"續接器|套筒|接頭|試驗費|檢驗費|運費補貼|出車費|清運費");
    private static readonly Regex NEGATED = new(@"非甲供|純工料|非連工帶料|不含連工帶料|不含供料|未含|不計入|不得計入|不包括|非純工|不含材料費但|不含材料[及與]");
    private static readonly Regex UNRESOLVED = new(@"依(?:契約|附件|說明)|待確認|另議|另見|或|兩者擇一|不明|損耗|重複");
    private static readonly Regex PROCESS = new(@"加工|綁紮|彎紮|組立|澆置|澆灌|搗築|壓送|泵送|拆除");
    private static readonly Regex NEG_LABOR = new(@"(?:不包含|不包括|不含|未含|不計)(?:加工|綁紮|澆置|澆灌)?(?:人工費?|工資|施工費)(?![及與或、以])");
    private static readonly Regex NEG_MATERIAL = new(@"(?:不包含|不包括|不含|未含|不計)(?:任何)?(?:(?:鋼筋|混凝土)(?:本體)?)?(?:材料費?|料費|料)(?![及與或、以])");
    private static readonly Regex NOT_OWNER = new(@"非(?:業主供料|甲供)");
    private static readonly Regex OWN_MATERIAL = new(@"(?:由)?(?:承包商|包商|施工廠商)(?:自行)?(?:購料|採購材料|自備(?:鋼筋|混凝土))");
    private static readonly Regex SEPARATE_LABOR = new(@"(?:人工費|工資|加工費)(?:另列|另計|分列)(?!本)");
    private static readonly Regex LABOR_EXTRA = new(@"(?:僅為|只為|僅含|只含|純)人工(?:費)?|料款由業主支付|業主自購(?:鋼筋|混凝土)");
    private static readonly Regex MATERIAL_EXTRA = new(@"材料價款|料款$");
    private static readonly Regex BUNDLE_EXTRA = new(@"(?:只計|僅計)工料費|料由施作廠商供應");
    private static readonly Regex REVISION = new(@"變更|修訂|調整後|原契約|原約|原先|改為|改列|改由|今改|取消|追加|減作");
    private static readonly Regex UNHANDLED_NEGATION = new(@"不含|未含|不計|不包含|不包括|不需|不須|不再|非|不得|除外|以外|除(?:了)?|另(?:計|列)|分開計價");
    private static readonly Regex QUALIFIER = new(@"除外|以外|但是|惟|但|除(?:了)?|未定|備選|不一定");

    private static string[] Families(string n,string s) =>
        new[]{("rebar", @"鋼筋|SD(?:280|420|490|550)W?(?![A-Z0-9])"),("concrete",@"混凝土|預拌砼")}
            .Where(x=>Regex.IsMatch(n+"|"+s,x.Item2)).Select(x=>x.Item1).ToArray();
    private static bool UnitOk(string family,string unit) => family=="rebar"
        ? unit is "KG" or "公斤" or "千克" or "T" or "噸" or "公噸"
        : unit is "M3" or "立方公尺" or "立方米";
    private static Decision Action(string charge,string reason,string[] family,string unit,decimal? qty,bool linked)
    {
        string action = charge=="labor" || reason=="other_charge" ? "exclude_candidate"
            : family.Length!=1 || !UnitOk(family[0],Norm(unit)) || qty is null or <=0 ? "scope_unit_quantity_review"
            : linked ? "duplicate_review"
            : charge=="bundle" ? "bundle_quantity_review"
            : charge=="material" ? "material_quantity_review" : "charge_review";
        return new(charge,reason,action);
    }
    private static bool Has(Regex rx,IEnumerable<string> fields) => fields.Any(x=>rx.IsMatch(x));
    private static Decision Original(string n,string s,string b,string unit,decimal? qty,bool linked)
    {
        string[] fields={n,s,b};
        string text=string.Join("|",fields);
        string charge,reason;
        if(NEGATED.IsMatch(text)||UNRESOLVED.IsMatch(text))
            (charge,reason)=("unknown","negation_or_unresolved");
        else if(OTHER.IsMatch(text))
        {
            bool standalone=OTHER.IsMatch(n)&&!Regex.IsMatch(n,"含|及|與|連工帶料|材料費")&&!OTHER.IsMatch(b);
            (charge,reason)=("unknown",standalone?"other_charge":"mixed_charge_review");
        }
        else
        {
            var cleaned=fields.Select(x=>Regex.Replace(x,@"不含(?:加工|綁紮|澆置)?(?:工資|人工|施工費)","")).ToArray();
            bool labs=Has(LABOR,cleaned);
            bool mats=Has(MATERIAL,fields.Select(x=>Regex.Replace(x,@"不含(?:任何)?材料費","")));
            bool bundles=Has(BUNDLE,fields);
            if(new[]{labs,mats,bundles}.Count(v=>v)>1)
                (charge,reason)=("unknown","conflicting_evidence");
            else if(bundles) (charge,reason)=("bundle","explicit_bundle");
            else if(labs) (charge,reason)=("labor","explicit_labor");
            else if(mats) (charge,reason)=("material","explicit_material");
            else if(!PROCESS.IsMatch(text)&&Regex.IsMatch(n,@"鋼筋材料$|預拌混凝土$|混凝土材料$"))
                (charge,reason)=("material","weak_material_name");
            else (charge,reason)=("unknown","insufficient_charge_evidence");
        }
        return Action(charge,reason,Families(n,s),unit,qty,linked);
    }
    public static Decision Classify(string? name,string? spec,string? note,string? unit,decimal? qty,bool linked=false)
    {
        string n=Norm(name),s=Norm(spec),b=Norm(note),u=Norm(unit);
        string[] fields={n,s,b};
        string text=string.Join("|",fields);
        var old=Original(n,s,b,u,qty,linked);
        var family=Families(n,s);
        Decision Out(string charge,string reason)=>Action(charge,reason,family,u,qty,linked);
        if(REVISION.IsMatch(text)) return Out("unknown","contract_change_review");
        if(QUALIFIER.IsMatch(text)||UNRESOLVED.IsMatch(text)) return Out("unknown","qualifier_or_uncertain");
        if(OTHER.IsMatch(text))return old.Reason=="other_charge"?old:Out("unknown","other_or_mixed_charge_review");
        bool negativeLabor=Has(NEG_LABOR,fields),negativeMaterial=Has(NEG_MATERIAL,fields),
            notOwner=Has(NOT_OWNER,fields),ownerMaterial=Has(OWN_MATERIAL,fields),separateLabor=Has(SEPARATE_LABOR,fields);
        if(Regex.IsMatch(text,@"(?:不包含|不包括|不含|未含|不計)[^，。；;|]{1,25}(?:及|與|、)[^，。；;|]{0,15}(?:材料|工資|人工|料費)"))
            return Out("unknown","multi_charge_negation_review");
        if(Regex.IsMatch(text,@"不含連工帶料|非連工帶料|非純工|純工料|並非不|不是不|不得不"))
            return Out("unknown","complex_negation_review");
        var cleaned=fields.Select(x=>SEPARATE_LABOR.Replace(NOT_OWNER.Replace(NEG_MATERIAL.Replace(NEG_LABOR.Replace(x,""),""),""),"")).ToArray();
        // D208: a complete explicit labor-only note may explain separately listed material.
        // Do not strip generic "另列" or override conflicting name/spec evidence.
        if(Regex.IsMatch(b,@"^(?:本列|本項)?(?:僅|只)(?:含|計)?工(?:資|錢)[,，;；、]材料另(?:列|計)$"))
            cleaned[2]=Regex.Replace(cleaned[2],@"[,，;；、]材料另(?:列|計)$","");
        string remainder=string.Join("|",cleaned);
        if(UNHANDLED_NEGATION.IsMatch(remainder)) return Out("unknown","unhandled_negation_review");
        if(notOwner&&!ownerMaterial) return Out("unknown","supplier_scope_unconfirmed");
        bool lab=negativeMaterial || Has(LABOR,cleaned) || Has(LABOR_EXTRA,cleaned);
        bool mat=negativeLabor || separateLabor || (notOwner&&ownerMaterial) || Has(MATERIAL,cleaned) || Has(MATERIAL_EXTRA,cleaned);
        bool bundle=Has(BUNDLE,cleaned)||Has(BUNDLE_EXTRA,cleaned);
        if(ownerMaterial&&PROCESS.IsMatch(remainder)&&!negativeLabor&&!separateLabor) bundle=true;
        if(lab&&Regex.IsMatch(remainder,@"(?:已含|包含|含有|含)(?:原料|鋼筋本體|混凝土本體|材料)(?!費?另)"))
            return Out("unknown","labor_with_material_evidence");
        if(new[]{lab,mat,bundle}.Count(v=>v)>1) return Out("unknown","conflicting_charge_evidence");
        if(lab) return Out("labor","labor_charge_evidence");
        if(mat) return Out("material","material_charge_evidence");
        if(bundle) return Out("bundle","bundle_charge_evidence");
        return old;
    }
}
