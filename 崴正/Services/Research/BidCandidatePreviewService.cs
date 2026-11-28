using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace 崴正.Services.Research;

// Experimental read-only contract. Never returns an approved mapping or publication authorization.
public sealed record CandidateInput(string Document, string Sheet, int Row, string ProjectType,
    string MajorCategory, string ItemCode, string Name, string Spec, string Note, string Unit, decimal? Quantity);
public sealed record MasterSnapshot(int Id, string Name, string Unit, bool Active, bool UnitActive, decimal Factor);
public sealed record CandidateResult(CandidateInput Source, string[] Families, string[] ProfileHints,
    int? CandidateMaterialId, decimal? PreviewQuantity, string? QuantityUnit, string Reason)
{
    public bool CanPublish => false;
}
public static class CandidateText
{
    public static string Norm(string? value) => Regex.Replace((value ?? "").Normalize(NormalizationForm.FormKC), @"\s+", "").ToUpperInvariant();
    public static string Unit(string? value) => Norm(value) switch
    {
        "公斤" => "KG", "公噸" or "噸" or "頓" => "T", "立方公尺" => "M3",
        "平方公尺" => "M2", "公尺" => "M", var s => s
    };
    public static bool Match(string input, string pattern) => Regex.IsMatch(input, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
}
public sealed class ProjectTypeRuleProvider
{
    public bool IsKnown(string type) => type is "住宅" or "廠房";
    // Profile is a hint only: explicit names retain the same identity in either profile.
    public string[] Hints(string type, IEnumerable<string> families) => families.Where(f => type switch
    {
        "住宅" => f is "衛浴防水" or "裝修收邊",
        "廠房" => f is "金屬屋面工程" or "金屬外牆板工程" or "工業捲門工程" or "工業耐磨地坪",
        _ => false
    }).OrderBy(f => f, StringComparer.Ordinal).ToArray();
}
public sealed class WorkItemClassifier
{
    // Initial target-family and profile contracts, not a complete port of the V1–V7 catalog.
    private static readonly (string Family, string Pattern, string Units)[] Rules =
    [
        ("鋼筋主材", @"鋼筋(?!計|續接器|組立用)", "KG T"),
        ("混凝土主材", "混凝土", "M3"),
        ("結構鋼骨", "鋼柱工程|結構鋼骨|鋼骨", "KG T"),
        ("回填工程", "回填|級配", "M3"),
        ("施工架", "室內架|排架|滿堂架|鷹架", "M3 M2 M"),
        ("續接器", "續接器", "組 個 支"),
        ("模板工程", "模板|板模", "M2 建坪"),
        ("衛浴防水", "(?:浴廁|浴室|廁所).*防水", "M2"),
        ("防水工程", "防水|連續壁.*止水", "M M2"),
        ("工業捲門工程", "工業捲門", "樘"),
        ("門窗工程", "捲門|鋁窗|木門", "樘"),
        ("金屬屋面工程", "金屬鋼板屋面|金屬屋面板", "M2"),
        ("金屬外牆板工程", "金屬外牆板", "M2"),
        ("工業耐磨地坪", "工業.*耐磨地坪", "M2"),
        ("裝修收邊", "梯廳.*收邊|陽台.*滴水線", "M"),
        ("電氣配管配線", "電氣配管|照明迴路.*配線", "M"),
        ("純施工工資", "工資|加工費|綁紮費|壓送費", "KG T M3 M2 M 式"),
        ("運輸服務", "運費|補貼|運輸", "KG T M3 式 次"),
    ];
    public string[] Classify(CandidateInput row)
    {
        var n = CandidateText.Norm(row.Name);
        var u = CandidateText.Unit(row.Unit);
        var hits = Rules.Where(r => r.Units.Split(' ').Contains(u) && CandidateText.Match(n,r.Pattern))
            .Select(r => r.Family).ToHashSet(StringComparer.Ordinal);
        if (hits.Contains("衛浴防水")) hits.Remove("防水工程");
        if (hits.Contains("工業捲門工程")) hits.Remove("門窗工程");
        return hits.OrderBy(x => x,StringComparer.Ordinal).ToArray();
    }
}
public sealed class MaterialCandidateResolver
{
    private static readonly Dictionary<string,(string Name,string Unit)> Target = new()
    {
        ["鋼筋主材"]=("鋼筋","KG"), ["混凝土主材"]=("混凝土","M3"), ["結構鋼骨"]=("結構鋼骨","KG")
    };
    private readonly Dictionary<string,MasterSnapshot> masters = new();
    public MaterialCandidateResolver(IEnumerable<MasterSnapshot> snapshot)
    {
        var rows=snapshot.ToArray();
        foreach(var (family, target) in Target)
        {
            var matches=rows.Where(m => m.Name==target.Name && m.Active && m.UnitActive &&
                CandidateText.Unit(m.Unit)==target.Unit && m.Factor==1m && m.Id>0).ToArray();
            if(matches.Length!=1) throw new ArgumentException("Missing/ambiguous active target: "+target.Name);
            masters[family]=matches[0];
        }
        if(masters.Values.Select(m=>m.Id).Distinct().Count()!=masters.Count)
            throw new ArgumentException("Duplicate target IDs");
    }
    public MasterSnapshot? Resolve(CandidateInput row, string[] families)
    {
        if(families.Length!=1 || !masters.TryGetValue(families[0],out var m)) return null;
        var unit=CandidateText.Unit(row.Unit);
        var std=CandidateText.Unit(m.Unit);
        if(unit!=std && !(std=="KG" && unit=="T"))return null;
        var n=CandidateText.Norm(row.Name);
        if(m.Name=="結構鋼骨" ? !CandidateText.Match(n,"鋼柱工程|結構鋼骨|鋼骨") : !n.Contains(m.Name,StringComparison.Ordinal))return null;
        if(QuantityEligibilityPolicy.HasScopeConflict(row))return null;
        var evidence=CandidateText.Norm(row.Spec)+"；"+CandidateText.Norm(row.Note);
        if(Target.Values.Any(t=>t.Name!=m.Name && evidence.Contains(t.Name,StringComparison.Ordinal)))return null;
        return m;
    }
}
public sealed class QuantityEligibilityPolicy
{
    private const string Block=@"(?:不含|未含|不包含|不包括|不計|另計|另列)(?:主材|材料|料費|鋼筋|混凝土)|(?:主材|材料|料費|鋼筋|混凝土)(?:另計|另列)|工資|僅(?:含)?(?:壓送|施工|加工|綁紮|彎紮)|(?:加工|綁紮|彎紮|壓送|泵送|澆置|澆築|施工|安裝)(?:費用|費)|運費|運輸費|補貼|租賃|切除|打除|拆除|續接器|組立用|鋼筋計|或|另計|不含|未含|不包括|不包含|回填";
    public static bool HasScopeConflict(CandidateInput row) =>
        CandidateText.Match(string.Join("；", new[]{row.Name,row.Spec,row.Note}.Select(CandidateText.Norm)),Block);
    public (decimal? Quantity,string? Unit,string Reason) Evaluate(CandidateInput row,MasterSnapshot? m)
    {
        if(row.ProjectType is not ("住宅" or "廠房"))return (null,null,"UNKNOWN_PROJECT_TYPE");
        if(m is null)return (null,null,"NO_UNIQUE_TARGET");
        if(m.Name is not ("鋼筋" or "混凝土"))return (null,null,"IDENTITY_ONLY");
        if(row.MajorCategory!="結構體工程")return (null,null,"OUT_OF_SCOPE");
        if(row.Quantity is not >0)return (null,null,"INVALID_QUANTITY");
        if(CandidateText.Match(CandidateText.Norm(row.ItemCode),"增|拆"))return (null,null,"CHANGE_ITEM_REVIEW");
        if(HasScopeConflict(row))return (null,null,"SCOPE_REVIEW");
        var std=CandidateText.Unit(m.Unit);var u=CandidateText.Unit(row.Unit);
        if(u!=std && !(std=="KG" && u=="T"))return (null,null,"UNIT_MISMATCH");
        try{return (checked(row.Quantity.Value*(u=="T"?1000m:1m)),std,"UNAPPROVED_PREVIEW");}
        catch(OverflowException){return (null,null,"QUANTITY_OVERFLOW");}
    }
}
public sealed class BidCandidatePreviewService(IEnumerable<MasterSnapshot> masters)
{
    private readonly WorkItemClassifier classifier=new();
    private readonly ProjectTypeRuleProvider profiles=new();
    private readonly MaterialCandidateResolver resolver=new(masters);
    private readonly QuantityEligibilityPolicy quantity=new();
    public CandidateResult Evaluate(CandidateInput row)
    {
        var families=classifier.Classify(row);
        var m=profiles.IsKnown(row.ProjectType)?resolver.Resolve(row,families):null;
        var q=quantity.Evaluate(row,m);
        return new(row,families,profiles.Hints(row.ProjectType,families),m?.Id,q.Quantity,q.Unit,q.Reason);
    }
    public CandidateResult[] EvaluateDocument(IEnumerable<CandidateInput> source)
    {
        var rows=source.ToArray();
        if(rows.Select(r=>r.Document).Distinct().Count()>1)throw new ArgumentException("One document per evaluation");
        if(rows.Any(r=>string.IsNullOrWhiteSpace(r.Document)||string.IsNullOrWhiteSpace(r.Sheet)||r.Row<=0) ||
            rows.GroupBy(r=>(r.Sheet,r.Row)).Any(g=>g.Count()>1))throw new ArgumentException("Invalid/duplicate source locator");
        var results=rows.Select(Evaluate).ToArray();
        var dup=results.Where(r=>r.PreviewQuantity.HasValue).GroupBy(r=>
            (r.CandidateMaterialId,CandidateText.Norm(r.Source.Name),r.QuantityUnit,r.PreviewQuantity))
            .Where(g=>g.Count()>1).SelectMany(g=>g).Select(r=>(r.Source.Sheet,r.Source.Row)).ToHashSet();
        return results.Select(r=>dup.Contains((r.Source.Sheet,r.Source.Row))?
            r with {PreviewQuantity=null,QuantityUnit=null,Reason="DUPLICATE_MEASUREMENT_REVIEW"}:r).ToArray();
    }
}
