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
    public string[] ComponentEvidence { get; init; } = [];
    public string IdentityState { get; init; } = "UNCLASSIFIED";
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
public sealed record WorkItemEvidence(string[] Families, string[] Components, string State);
public sealed class WorkItemClassifier
{
    // Rule ordering follows frozen Python V1/V2/V6/V7, without synthetic label matching.
    private static readonly (string Family, string Pattern, string Units)[] Core =
    [
        ("鋼筋主材", @"鋼筋(?!計|續接器|組立用)|\bSD(?:280|420W?|490W?)\b", "KG T"),
        ("混凝土主材", @"混凝土", "M3"),
        ("結構鋼骨", @"鋼柱工程|結構鋼骨|鋼骨", "KG T"),
        ("模板工程", @"模板|板模", "M2 建坪"),
        ("續接器", @"續接器", "組 個 支"),
        ("土方開挖運棄", @"土方|棄土|棄方|挖土", "M3"),
        ("回填工程", @"回填|級配", "M3"),
        ("鷹架及施工架", @"鷹架|室內架|施工架|排架|滿堂架|拆架", "M M2 M3 支 座 工 式"),
        ("安全設施", @"安全[欄攔]杆|臨時扶手|防墜網|安全母索|安全防護網|安全活動柵門|防塵網", "M M2 支 處 件 組"),
        ("圍籬", @"圍籬|綠籬", "M M2 座 式"),
        ("測量及監測", @"放樣|測量|傾度管|鋼筋計|傾斜計|應變計|觀測|水壓計|土壓計", "建坪 處 組 點 式 式月"),
        ("防水工程", @"防水|止漏|止水帶|止水條", "M M2 式"),
        ("磁磚鋪貼", @"磁磚|地磚|壁磚|石英磚|車道磚|丁掛磚|拋光磚|隔熱磚", "M2"),
        ("油漆塗裝", @"刷漆|水泥漆|晴雨漆|洋灰漆|乳膠漆|外牆塗料|塗裝|烤漆", "M M2"),
        ("粉光泥作", @"粉光|水泥砂漿|批土|粉刷|打底", "M M2"),
        ("天花板", @"天花|矽酸鈣板", "M2"),
        ("輕隔間", @"輕隔間|輕質隔間|石膏磚", "M2"),
        ("石材工程", @"石材|大理石|人造石|抿石", "M2 M 支 組"),
        ("木地板", @"木地板", "M2"),
        ("耐磨地坪", @"EPOXY|耐磨地坪", "M2"),
        ("防火門", @"防火門", "樘"),
        ("門窗工程", @"鋁窗|百葉窗|固定窗|鋁門|木纖門|木作拉門|塑鋼門|玻璃門|自動門|鋼板門|捲門|防水閘門", "樘"),
        ("玻璃工程", @"玻璃", "才 M2"),
        ("欄杆扶手", @"欄杆|扶手", "M 組"),
        ("金屬板及格柵", @"金屬板|金屬件|包板|包版|格柵|隔柵", "M2 M 組"),
        ("填縫密封", @"填縫|崁縫|嵌縫|矽利康", "M 樘"),
        ("排水設備", @"排水溝|截水溝|集水槽|排水板|雨水回收|污水處理|汙水處理", "M M2 組 式"),
        ("電梯設備", @"升降梯|無障礙電梯", "部"),
        ("清潔清運", @"清潔|清運|廢棄物", "M2 坪 M3 月 式"),
        ("交通標線", @"劃線|畫線|標線", "位 M2 式"),
        ("植栽景觀", @"植栽|沃土|植草磚", "M2 M3 式 株"),
        ("爬梯", @"爬梯", "支 座"),
        ("人孔蓋", @"人孔蓋", "個 組"),
        ("運輸費", @"運費|運輸|運棄", "式 M3 次"),
        ("純施工工資", @"工資|點工|操作手", "KG T M M2 M3 支 式 工 月"),
    ];
    private static readonly (string Family, string Pattern, string Units)[] Extra =
    [
        ("臨時設施及工務所", @"工務所|臨時廁所|施工便梯|施工走廊|行人安全走廊", "式 M 座"),
        ("臨時水電及設備", @"抽水電費|抽水設備|工地夜間照明|緊急發電機|臨時供水|臨時供電", "式 月"),
        ("施工機具及運輸服務", @"施工電梯|塔吊|壓送車|千斤頂預壓", "式 次 處"),
        ("行政檢測及工程服務", @"消毒費|鄰房鑑定|工程告示牌|污染防治費|設計及取得標章|技師簽證|風雨試驗|美容|現場保護|陽角修補費|配合請照", "次 式 M"),
        ("道路修復", @"人行道修復|道路AC修復", "M M2"),
        ("擋土及基礎施工", @"壓梁|擋土柱|擋土牆|中間支柱|中間柱|構台共構柱|切樁|水平支撐|施工構台|護圈|搭接回填", "M M2 M3 支 KG T 處 個"),
        ("灌漿工程", @"灌漿費|灌漿|無收縮水泥", "M3 式"),
        ("施工架構件", @"工作平台|延伸架|帆布網|壁拉桿|安全斜籬|三角架|鐵夾板|踢腳板|遮斷板|斜板|樑下滿鋪|安全斜撐|扶手先行|地下室階段上下設備|桁架開口|樓層標示帆布", "M M2 支 座 個 件 處"),
        ("螺栓及植筋", @"螺栓|植筋", "支 處"),
        ("止水墩", @"止水墩", "M"),
        ("地坪施工輔具", @"地坪標高器", "M2"),
        ("裝修收邊及開口", @"窗簾盒|燈槽|檢修口|暖風機口|燈孔", "M 個"),
        ("清水面處理", @"拆模不處理", "M2"),
        ("門窗工程", @"鐵板拉門|固定.*窗|上懸窗|社區側門", "樘"),
        ("停車交通設備", @"車輪擋|柱角防撞條|柵欄機|管制號誌|響鈴式指示燈|警示燈|車道反射鏡", "組 支 個"),
        ("無障礙及標誌", @"無障礙標誌|警示磚|無障礙指標|地板指示|店鋪招牌|各戶門牌", "處 式 組"),
        ("浴廁設備", @"(?:浴廁|廁所).*明鏡|(?:浴廁|廁所).*檯面|淋浴拉門", "個 座 組"),
        ("生活附屬設備", @"曬衣架|曬被架|回收桶|垃圾集中槽", "組 個 式"),
        ("防雷工程", @"避雷針", "式"),
        ("臨時牆體", @"假牆", "M2"),
        ("景觀及戶外設施", @"戶外大樹區|碎石|路床分隔板|百歲磚|景石|街道座椅|座椅.*鐵件|不織布", "M2 M 座 式"),
        ("消防箱體", @"消防送水口", "座"),
        ("金屬補強", @"鐵件補強", "處"),
        ("複合地坪", @"聚尿.*厚磚", "M2"),
    ];
    private static readonly (string Family, string Pattern, string Units)[] Common =
    [
        ("擋土及基礎施工", @"擋土.*支撐|連續壁.*導溝", "式 M"),
        ("臨時水電及設備", @"臨時.*(?:電力|照明|配電|排水)|抽排水.*集水井", "組 M 式 座"),
        ("安全設施", @"警示.*告示牌", "組"),
        ("防水工程", @"止水鋼板|施工縫.*止水", "M"),
        ("排水設備", @"雨水立管|排水側溝", "M"),
        ("電氣配管配線", @"電氣配管|照明迴路.*配線", "M"),
        ("弱電資訊設備", @"弱電線槽|資訊插座|網路.*配線|門禁讀卡|監視攝影", "組 只 M"),
        ("給排水管路", @"給排水管路|PVC.*排水管", "M"),
        ("接地工程", @"接地銅排|接地極|接地.*測試點", "組 點"),
        ("防火填塞", @"防火區劃.*填塞", "處"),
        ("衛浴設備", @"衛浴.*配管|洗面盆|馬桶", "組"),
        ("電力設備", @"受電盤|電纜橋架", "組 M"),
        ("照明設備", @"緊急照明燈具", "只"),
        ("消防設備", @"火警受信|消防警報|消防水帶箱|消防栓|灑水頭|排煙風機", "組 只"),
        ("空調設備", @"空調風管|空調冷凝|新風機", "M2 組"),
        ("油漆塗裝", @"油漆|乳膠漆", "M2"),
        ("輕隔間", @"輕隔間", "M2"),
        ("欄杆扶手", @"不[鏽銹]鋼欄杆", "M"),
        ("門窗工程", @"鋁窗框", "樘"),
        ("屋頂排水", @"屋頂排水.*泛水", "M"),
        ("裝修收邊及開口", @"樓梯止滑條", "M"),
        ("粉光泥作", @"水泥砂漿.*找平", "M2"),
    ];
    private static readonly (string Family, string Pattern, string Units)[] Explicit =
    [
        ("衛浴防水", @"(?:浴廁|浴室|廁所).*防水", "M2"),
        ("裝修收邊", @"梯廳.*收邊|陽台.*滴水線", "M"),
        ("金屬屋面工程", @"金屬鋼板屋面|金屬屋面板", "M2"),
        ("金屬外牆板工程", @"金屬外牆板", "M2"),
        ("工業捲門工程", @"工業捲門", "樘"),
        ("工業耐磨地坪", @"工業.*耐磨地坪", "M2"),
    ];

    private static readonly Dictionary<string,string> Parents = new()
    {
        ["衛浴防水"]="防水工程", ["裝修收邊"]="裝修收邊及開口",
        ["工業捲門工程"]="門窗工程", ["工業耐磨地坪"]="耐磨地坪",
        ["金屬屋面工程"]="金屬屋面工程", ["金屬外牆板工程"]="金屬板及格柵"
    };
    private static HashSet<string> Match((string Family,string Pattern,string Units)[] rules,string n,string u) =>
        rules.Where(r=>r.Units.Split(' ').Contains(u)&&CandidateText.Match(n,r.Pattern)).Select(r=>r.Family).ToHashSet(StringComparer.Ordinal);
    private static string[] Sorted(IEnumerable<string> v)=>v.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
    public string[] Classify(CandidateInput row)=>ClassifyWithEvidence(row).Families;
    public WorkItemEvidence ClassifyWithEvidence(CandidateInput row)
    {
        var n=CandidateText.Norm(row.Name);var u=CandidateText.Unit(row.Unit);
        var hits=Match(Core,n,u);
        if(n.Contains("續接器")||n.Contains("鋼筋組立用"))hits.Remove("鋼筋主材");
        if(n.Contains("工資")||n.Contains("運費補貼")){hits.Remove("鋼筋主材");hits.Remove("混凝土主材");}
        if(hits.Count==0)hits=Match(Extra,n,u);
        // V2 composite hypotheses preserve component evidence; no quantity decomposition.
        string? composite=null;
        if(hits.Count>1 && hits.Contains("磁磚鋪貼") && hits.IsSubsetOf(new[]{"粉光泥作","輕隔間","磁磚鋪貼","防水工程"}) && CandidateText.Match(n,"貼|鋪"))composite="磁磚鋪貼複合工項";
        else if(hits.Count>1 && hits.Contains("油漆塗裝") && hits.IsSubsetOf(new[]{"粉光泥作","輕隔間","油漆塗裝","天花板","防水工程"}) && CandidateText.Match(n,"漆|塗裝"))composite="塗裝複合工項";
        else if(hits.SetEquals(new[]{"安全設施","欄杆扶手"}) && CandidateText.Match(n,"臨時|安全"))composite="施工安全欄杆扶手";
        else if(hits.Count>1 && hits.Contains("鷹架及施工架") && hits.IsSubsetOf(new[]{"鷹架及施工架","安全設施","欄杆扶手","爬梯","純施工工資"}))composite="施工架附屬工項";
        if(hits.Count==0)hits=Match(Common,n,u);
        if(hits.Count==0 && n.Contains("連續壁") && n.Contains("止水") && u=="M")hits.Add("防水工程");
        var explicitHits=Match(Explicit,n,u);
        var evidence=Sorted(hits.Union(explicitHits));
        var preferred=new HashSet<string>(hits,StringComparer.Ordinal);
        foreach(var leaf in explicitHits)preferred.Remove(Parents[leaf]);
        preferred.UnionWith(explicitHits);
        if(explicitHits.Count==0 && composite!=null)return new(new[]{composite},evidence,"COMPOSITE_REVIEW");
        if(explicitHits.Count==0 && preferred.SetEquals(new[]{"粉光泥作"}) && CandidateText.Match(n,@"^(?:F\d+(?:-\d+)?)?(?:地坪)?整體粉光$"))
            return new(new[]{"整體粉光工資"},evidence,"SINGLE_FAMILY_REVIEW");
        return new(Sorted(preferred),evidence,preferred.Count switch{0=>"UNCLASSIFIED",1=>"SINGLE_FAMILY_REVIEW",_=>"AMBIGUOUS_REVIEW"});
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
        if(m.Name=="混凝土" && CandidateText.Norm(row.Name)!="混凝土" && !CandidateText.Norm(row.Name).Contains("預拌混凝土"))return (null,null,"MAIN_MATERIAL_REVIEW");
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
        var identity=classifier.ClassifyWithEvidence(row);
        var families=identity.Families;
        var m=profiles.IsKnown(row.ProjectType)?resolver.Resolve(row,families):null;
        var q=quantity.Evaluate(row,m);
        return new(row,families,profiles.Hints(row.ProjectType,families),m?.Id,q.Quantity,q.Unit,q.Reason)
        { ComponentEvidence=identity.Components, IdentityState=identity.State };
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
