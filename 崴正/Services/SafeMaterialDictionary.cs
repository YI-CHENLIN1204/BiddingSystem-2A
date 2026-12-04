using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;

namespace 崴正.Services;

public sealed record DictionaryMaterial(string Keyword, int MaterialId, int UnitId, bool IsActive);
public sealed record SafeMappingDecision(DictionaryMaterial? Match, string? Code, string? Message);
// Research/review evidence only; never grants a mapping or publication.
public sealed record CoreReviewEvidence(int MaterialId, string Scope);

/// <summary>Qualified aliases authorize material mapping; conservative core identity matches require quantity review.</summary>
public sealed class SafeMaterialDictionary
{
    private readonly ILookup<string, DictionaryMaterial> _terms;
    private readonly ILookup<string, DictionaryMaterial> _catalog;

    public SafeMaterialDictionary(IEnumerable<DictionaryMaterial> entries,
        IEnumerable<DictionaryMaterial>? catalog = null)
    {
        _terms = entries.ToLookup(x => Normalize(x.Keyword), StringComparer.Ordinal);
        _catalog = (catalog ?? Array.Empty<DictionaryMaterial>())
            .ToLookup(x => Normalize(x.Keyword), StringComparer.Ordinal);
    }

    internal static SafeMaterialDictionary Load(ApplicationDbContext context) =>
        new(Read(context), (from m in context.MaterialMasters.AsNoTracking()
            join u in context.UnitMasters.AsNoTracking() on m.UnitId equals u.UnitId
            select new DictionaryMaterial(m.MaterialName, m.MaterialId, m.UnitId,
                m.IsActive && u.IsActive)).ToList());

    // Only explicit, anchored site locators; never remove size, strength, model or arbitrary suffix.
    private static readonly Regex FloorSuffix = new(
        @"[-–—](?:[A-Z]棟|戶外|屋頂|公共空間|機電機房)/(?:B[0-9]+|[0-9]+F|RF)\(([^()]*)\)$");
    private static readonly Regex WorkAreaSuffix = new(@"[-–—]廠房作業區[0-9]+$");
    private static readonly Regex CatalogVeto = new(
        @"純工資|僅含工資|只含工資|不含材料|未含材料|材料另計|運費補貼|鋼筋計|續接器|鋼筋組立用");

    private static string CatalogName(string? name, string? spec)
    {
        var n = Normalize(name);
        var suffix = FloorSuffix.Match(n);
        if (suffix.Success && suffix.Groups[1].Value == Normalize(spec))
            return n[..suffix.Index].Trim();
        return WorkAreaSuffix.Replace(n, "").Trim();
    }

    public static bool IsIdentityOnly(string? keyword) =>
        keyword?.StartsWith("IDENTITY:", StringComparison.Ordinal) == true;

    // Core family identity is not a verified material measurement. Do not use
    // grade/strength parsing as a conversion factor or publication authorization.
    private static readonly Regex CoreVeto = new(
        @"示意|鋼筋計|續接器|鋼筋組立用|純工資|僅含工資|只含工資|不含材料|未含材料|材料另計|運費補貼|修補|粉光|拆除|租賃");
    private static string? CoreFamily(string canonical, string evidence)
    {
        if (CoreVeto.IsMatch(evidence)) return null;
        if (canonical.Contains("鋼筋", StringComparison.Ordinal) &&
            !Regex.IsMatch(evidence, "混凝土|鋼骨") &&
            (canonical == "鋼筋" || Regex.IsMatch(canonical, @"SD\s*(?:280|420W?|490W?)(?![0-9A-Z])")))
            return "鋼筋";
        if (canonical.Contains("混凝土", StringComparison.Ordinal) &&
            !Regex.IsMatch(evidence, "鋼筋|鋼骨") &&
            (canonical == "混凝土" || (canonical.Contains("預拌混凝土", StringComparison.Ordinal) &&
                Regex.IsMatch(canonical, @"F'C\s*=\s*[0-9]+"))))
            return "混凝土";
        if (canonical.Contains("結構鋼骨", StringComparison.Ordinal) &&
            !Regex.IsMatch(evidence, "鋼筋|混凝土"))
            return "結構鋼骨";
        return null;
    }

    // Combined-field evidence is intentionally anchored. Never synthesize a
    // qualified dictionary alias or infer a grade/strength from the unit.
    private const string EmbeddedRebarGrade = @"SD\s*(?:280|420W?|490W?)";
    private const string EmbeddedRebarSize = @"(?:D\s*[0-9]{1,2}|#[0-9]{1,2})";
    private static readonly Regex EmbeddedRebar = new(
        @"^(?:" + EmbeddedRebarGrade + @"\s*(?:竹節)?鋼筋(?:\s*" + EmbeddedRebarSize + @")?|(?:竹節)?鋼筋\s*(?:" +
        EmbeddedRebarGrade + @"(?:\s*" + EmbeddedRebarSize + @")?|" + EmbeddedRebarSize + @"))(?:\s*材料(?:費)?)?$");
    private static readonly Regex EmbeddedConcrete = new(
        @"^(?:預拌)?混凝土\s*(?:F['’′]C\s*=\s*[0-9]{2,4}(?:\s*(?:MPA|KGF/CM2))?|[0-9]{2,4}\s*(?:MPA|KGF/CM2))(?:\s*材料(?:費)?)?$");
    // Expanded generic material-only notation; never accept free-form service suffixes.
    private const string StrengthToken = @"(?:(?:[0-9]{1,2}(?:,[0-9]{3})|[0-9]{2,5})\s*(?:PSI|MPA|KGF?/CM2)|F['’′]C\s*=\s*[0-9]{2,4}(?:\s*(?:MPA|KGF/CM2))?)";
    private static readonly Regex ExpandedConcrete = new(
        @"^(?:(?:預拌)?混凝土\s*(?:\(\s*" + StrengthToken + @"\s*\)|" + StrengthToken +
        @")|" + StrengthToken + @"\s*(?:預拌)?混凝土)(?:\s*材料(?:費)?)?$");
    private const string ExpandedGrade = @"SD\s*-?\s*(?:280|420W?|490W?)";
    private const string ExpandedSize = @"(?:D\s*[0-9]{1,2}|#[0-9]{1,2})(?:\s*[-~～]\s*(?:D\s*[0-9]{1,2}|#[0-9]{1,2}))?";
    private const string RebarName = @"(?:高拉力|中拉力|普通|竹節)?鋼筋";
    private static readonly Regex ExpandedRebar = new(
        @"^(?:" + ExpandedGrade + @"\s*" + RebarName + @"(?:\s*(?:\(" + ExpandedSize + @"\)|" + ExpandedSize + @"))?|" +
        RebarName + @"\s*(?:" + ExpandedGrade + @"(?:\s*(?:\(" + ExpandedSize + @"\)|" + ExpandedSize + @"))?|" +
        ExpandedSize + @"))(?:\s*材料(?:費)?)?$");
    // Explicit material-only size bounds in a combined name/spec field.
    // Identity only; the stated size is not a verified material quantity.
    private static readonly Regex MaterialRebarSizeBound = new(
        @"^" + ExpandedGrade + @"\s*" + RebarName +
        @"\s*材料(?:費)?\s*(?:D\s*[0-9]{1,2}|#[0-9]{1,2})(?:\s*\(含\))?\s*(?:以上|以下)$");
    private static readonly Regex EmbeddedStructuralSteel = new(
        @"^結構鋼骨\s*(?:SN(?:400|490)[BC]?|SS400|SM(?:400|490)[ABC]?)(?:\s*材料(?:費)?)?$");

    // Extract bounded specification tokens in either order; the remaining
    // text must consist solely of an explicit material name. No arbitrary stripping.
    private static readonly Regex StrengthEvidence = new(@"(?<![0-9A-Z])" + StrengthToken + @"(?![0-9A-Z])");
    private static readonly Regex GradeEvidence = new(@"(?<![0-9A-Z])" + ExpandedGrade + @"(?![0-9A-Z])");
    private static readonly Regex SizeEvidence = new(@"(?<![0-9A-Z])" + ExpandedSize + @"(?![0-9A-Z])");
    private static readonly Regex ThicknessEvidence = new(@"(?<![A-Z0-9])TH\s*=\s*[0-9]+(?:\.[0-9]+)?\s*(?:MM|CM|M)(?![A-Z0-9])");
    private static string? RemoveSingleToken(string text, Regex token, bool required=false)
    {
        var matches=token.Matches(text);
        if (matches.Count>1 || (required && matches.Count!=1)) return null;
        return matches.Count==0 ? text : text.Remove(matches[0].Index,matches[0].Length);
    }
    private static string CompactMaterialText(string text) =>
        Regex.Replace(Regex.Replace(text,@"\(\s*\)",""),@"\s+","");
    private static string? TokenCoreFamily(string n)
    {
        if (n.Contains("混凝土") && !Regex.IsMatch(n,"鋼筋|鋼骨"))
        {
            var rest=RemoveSingleToken(n,StrengthEvidence,true);
            if (rest is not null) rest=RemoveSingleToken(rest,ThicknessEvidence);
            if (rest is not null && Regex.IsMatch(CompactMaterialText(rest),@"^(?:預拌)?混凝土(?:材料(?:費)?)?$"))
                return "混凝土";
        }
        if (n.Contains("鋼筋") && !Regex.IsMatch(n,"混凝土|鋼骨"))
        {
            var rest=RemoveSingleToken(n,GradeEvidence,true);
            if (rest is not null) rest=RemoveSingleToken(rest,SizeEvidence);
            if (rest is not null && Regex.IsMatch(CompactMaterialText(rest),@"^(?:高拉力|中拉力|普通拉力|普通|竹節)?鋼筋(?:材料(?:費)?)?$"))
                return "鋼筋";
        }
        return null;
    }

    // A separate, non-publishable evidence tier for combined-field rows that
    // may contain both a material and a service. Do not use it as Decide/Auto,
    // as a manual mapping prefill, or as a quantity/price baseline.
    public CoreReviewEvidence? ReviewCoreEvidence(string? name, string? spec, string? unit, decimal? quantity,
        Func<string?, int, bool> canConvert)
    {
        var n=Normalize(name);
        var sp=Normalize(spec);
        if (quantity is null or <=0 || (sp.Length!=0 && sp!=n) || !Informative(n) || n.Contains('|') ||
            CoreVeto.IsMatch(n) || Regex.IsMatch(n,@"試驗|敲除|打除|運棄|清運|由營造廠提供|純人工|僅人工|鋼筋點銲"))
            return null;
        var billing=BillingScopeReview.Describe(name,spec);
        if (billing.Scope is "LABOR_ONLY" or "CONFLICT") return null;
        string? family=null;
        bool service=false;
        if (n.Contains("混凝土") && !Regex.IsMatch(n,@"鋼筋|鋼骨|磚|隔間牆|輕質|低強度|或砂") &&
            StrengthEvidence.Matches(n).Count==1)
        {
            family="混凝土";
            service=Regex.IsMatch(n,@"混凝土\s*(?:及|與|含)?\s*(?:壓送|澆置|澆灌|搗築|搗實)");
        }
        else if (n.Contains("鋼筋") && !Regex.IsMatch(n,@"混凝土|鋼骨") && GradeEvidence.Matches(n).Count==1)
        {
            service=Regex.IsMatch(n,@"鋼筋\s*(?:及|與|含)\s*(?:彎紮|綁紮|加工|組立)");
            if (!service && Regex.IsMatch(n,@"鋼筋\s*(?:彎紮|綁紮|加工|組立)")) return null;
            if (service || n.Contains("材料") || SizeEvidence.IsMatch(n)) family="鋼筋";
        }
        if (family is null) return null;
        var entries=_catalog[family].ToArray();
        if (entries.Length!=1 || !entries[0].IsActive ||
            Candidates(name,spec,null).Any(x=>x.MaterialId!=entries[0].MaterialId) ||
            !canConvert(unit,entries[0].UnitId) ||
            !canConvert(family=="混凝土"?"m3":"kg",entries[0].UnitId))
            return null;
        return new(entries[0].MaterialId,service || billing.Scope=="MATERIAL_AND_LABOR"
            ? "SERVICE_SCOPE_UNCONFIRMED" : "MATERIAL_SCOPE_UNCONFIRMED");
    }

    private static string? CombinedCoreFamily(string? name, string? spec)
    {
        var n = Normalize(name);
        var specification = Normalize(spec);
        if ((specification.Length != 0 && specification != n) ||
            !Informative(n) || n.Contains('|') ||
            TwoAScopePolicy.ExcludesMaterialQuantity(name, spec) ||
            TwoAScopePolicy.ExcludesMaterialQuantity(n, specification) ||
            CoreVeto.IsMatch(n))
            return null;
        if (EmbeddedRebar.IsMatch(n) || ExpandedRebar.IsMatch(n) || MaterialRebarSizeBound.IsMatch(n)) return "鋼筋";
        if (EmbeddedConcrete.IsMatch(n) || ExpandedConcrete.IsMatch(n)) return "混凝土";
        if (EmbeddedStructuralSteel.IsMatch(n)) return "結構鋼骨";
        return TokenCoreFamily(n);
    }

    private SafeMappingDecision? MatchCatalog(string? name, string? spec, string? unit,
        decimal? qty, string? key, Func<string?, int, bool> canConvert, string? combinedFamily = null)
    {
        string canonical = combinedFamily ?? CatalogName(name, spec);
        string evidence = Normalize(name) + " " + Normalize(spec);
        if (CatalogVeto.IsMatch(evidence)) return null;
        // Prefer an exact non-core catalog work item over a core family guess.
        var entries = _catalog[canonical].ToArray();
        bool core = canonical is "鋼筋" or "混凝土" or "結構鋼骨";
        if (combinedFamily is null && (core || entries.Length == 0))
        {
            string? family = CoreFamily(canonical, evidence);
            if (family is null) return null;
            canonical = family;
            entries = _catalog[family].ToArray();
            core = true;
        }
        if (entries.Length == 0) return null;
        if (entries.Length != 1)
            return new(null, "DICTIONARY_CONFLICT", "標準主檔名稱不唯一，請人工對應。");
        var material = entries[0];
        if (Candidates(name, spec, key).Any(x => x.MaterialId != material.MaterialId))
            return new(null, "DICTIONARY_CONFLICT", "標準主檔與既有字典衝突，請人工對應。");
        if (!material.IsActive)
            return new(null, "MATERIAL_UNAVAILABLE", "標準主檔或單位已停用。");
        if (qty is null or <= 0)
            return new(null, "INVALID_MAPPING_QUANTITY", "數量空白或小於等於 0，請人工覆核。");
        if (!canConvert(unit, material.UnitId))
            return new(null, "MAPPING_UNIT_MISMATCH", "標單單位無法換算至標準主檔單位。");
        if (core)
        {
            // Require a genuine physical unit category as well as conversion of the source unit.
            if (!canConvert(canonical == "混凝土" ? "m3" : "kg", material.UnitId))
                return new(null, "MAPPING_UNIT_MISMATCH", "核心材料標準單位不符合物理量。");
            return new(material with { Keyword = "IDENTITY:" + canonical }, "QUANTITY_REVIEW_REQUIRED",
                "已自動辨識材料身份；請確認實際材料用量及重複計量後，使用人工對應核定，或僅排除數量歷史。");
        }
        return new(material with { Keyword = "CATALOG:" + canonical }, null, null);
    }

    internal static IEnumerable<DictionaryMaterial> Read(ApplicationDbContext context) =>
        (from entry in context.ItemDictionaries.AsNoTracking()
         join material in context.MaterialMasters.AsNoTracking()
             on entry.Material_Id equals material.MaterialId into materials
         from material in materials.DefaultIfEmpty()
         select new DictionaryMaterial(entry.Keyword, entry.Material_Id,
             material == null ? 0 : material.UnitId, material != null && material.IsActive)).ToList();

    public static string Normalize(string? value) =>
        Regex.Replace((value ?? "").Normalize(NormalizationForm.FormKC).Trim(), @"\s+", " ")
            .ToUpperInvariant();

    private static bool Informative(string value) =>
        value.Count(char.IsLetterOrDigit) >= 2 && value.Any(char.IsLetter) &&
        value is not ("其他" or "一般" or "項目" or "材料" or "工程" or "規格" or "追加" or "不詳" or "無規格" or "NA" or "N/A" or "NONE" or "UNKNOWN");

    public static string? QualifiedKeyword(string? itemName, string? spec)
    {
        string name = Normalize(itemName);
        string specification = Normalize(spec);
        // Disallow free-form row identifiers and prevent ambiguous field boundaries.
        return Informative(name) && Informative(specification) &&
               !TwoAScopePolicy.ExcludesMaterialQuantity(itemName, spec) &&
               !Regex.IsMatch(name, @"^[A-Z]*[-_. ]*\d[\dA-Z_. -]*$") &&
               !name.Contains('|') && !specification.Contains('|') && name != specification
            ? $"{name} | {specification}" : null;
    }

    public SafeMappingDecision Decide(string? itemName, string? spec, string? unit, decimal? quantity,
        Func<string?, int, bool> canConvert)
    {
        if (TwoAScopePolicy.IsExplicitSupplyAndInstall(itemName, spec))
            return new(null, "COMPOSITE_QUANTITY_EXCLUDED", "明示供料施工，排除純材料數量；依原工程大項規則核對金額。");

        string? key = QualifiedKeyword(itemName, spec);
        if (key is null)
        {
            var family = CombinedCoreFamily(itemName, spec);
            if (family is not null)
            {
                var identity = MatchCatalog(itemName, spec, unit, quantity, null, canConvert, family);
                if (identity is not null) return identity;
            }
            return new(null, "MAPPING_CONTEXT_REQUIRED", "工項名稱或規格不足，請人工對應。");
        }

        var exact = _terms[key].ToList();
        var candidateIds = Candidates(itemName, spec, key)
            .Select(entry => entry.MaterialId).Distinct().Take(2).Count();

        if (candidateIds > 1)
            return new(null, "DICTIONARY_CONFLICT", "工項或規格指向不同材料，請人工核對字典。");

        if (exact.Count == 0)
        {
            var catalog = MatchCatalog(itemName, spec, unit, quantity, key, canConvert);
            if (catalog is not null) return catalog;
            return new(null, candidateIds == 0 ? "NO_DICTIONARY_MATCH" : "UNVERIFIED_SPEC",
                "找不到已核定的完整工項與規格組合或唯一標準主檔，請人工對應。");
        }

        var material = exact[0];
        if (!material.IsActive)
            return new(null, "MATERIAL_UNAVAILABLE", "字典對應材料已停用或不存在。");

        if (!quantity.HasValue || quantity <= 0)
            return new(null, "INVALID_MAPPING_QUANTITY", "數量空白或小於等於 0，請人工覆核。");

        if (!canConvert(unit, material.UnitId))
            return new(null, "MAPPING_UNIT_MISMATCH", "標單單位空白、未定義或無法換算至標準材料單位。");

        return new(material, null, null);
    }

    // E01 isolated research proposal: identify explicit material-plus-service
    // descriptions, without creating aliases or authorizing a physical quantity.
    // Production callers continue using Decide; only the private replay calls this.
    private static readonly Regex ResearchServiceVeto = new(
        @"人工|工資|費用|另計|試驗|敲除|打除|清運|運棄|由營造廠提供|不含|未含|低強度|輕質|或砂|或混凝土");
    private static readonly Regex ResearchConcreteService = new(
        @"^預拌混凝土(?:(?:含|及|與)(?:澆置|澆灌|搗築|搗實|壓送(?:搗築|搗實)?|澆置及搗實)|工料(?:含)?澆置)$");
    private static readonly Regex ResearchRebarSize = new(
        @"(?<![0-9A-Z])" + ExpandedSize + @"(?:\s*\(含\))?\s*(?:以上|以下)?(?![0-9A-Z])");
    private static readonly Regex ResearchRebarService = new(
        @"^(?:高拉力|中拉力|普通拉力|普通|竹節|高拉|中拉)?鋼筋(?:及|與|含)(?:彎紮(?:組立|及組立)?|綁紮|加工(?:及組立|組立)?)-?$");

    public SafeMappingDecision DecideExperimentalIdentity(string? name, string? spec, string? unit, decimal? quantity,
        Func<string?, int, bool> canConvert)
    {
        var original = Decide(name,spec,unit,quantity,canConvert);
        if (original.Match is not null || original.Code != "MAPPING_CONTEXT_REQUIRED")
            return original;
        var n=Normalize(name);
        var sp=Normalize(spec);
        if ((sp.Length!=0 && sp!=n) || !Informative(n) || n.Contains('|') ||
            CoreVeto.IsMatch(n) || ResearchServiceVeto.IsMatch(n) ||
            TwoAScopePolicy.ExcludesMaterialQuantity(name,spec) ||
            TwoAScopePolicy.ExcludesMaterialQuantity(n,sp))
            return original;
        string? family=null;
        if (n.Contains("混凝土") && !Regex.IsMatch(n,"鋼筋|鋼骨"))
        {
            var rest=RemoveSingleToken(n,StrengthEvidence,true);
            if (rest is not null) rest=RemoveSingleToken(rest,ThicknessEvidence);
            if (rest is not null && ResearchConcreteService.IsMatch(CompactMaterialText(rest)))
                family="混凝土";
        }
        else if (n.Contains("鋼筋") && !Regex.IsMatch(n,"混凝土|鋼骨"))
        {
            var rest=RemoveSingleToken(n,GradeEvidence,true);
            if (rest is not null) rest=RemoveSingleToken(rest,ResearchRebarSize);
            if (rest is not null && ResearchRebarService.IsMatch(CompactMaterialText(rest)))
                family="鋼筋";
        }
        if (family is null) return original;
        // Reuse the existing unique/active catalog, conflict, physical-unit,
        // positive quantity and IDENTITY: / QUANTITY_REVIEW_REQUIRED guards.
        return MatchCatalog(name,spec,unit,quantity,null,canConvert,family) ?? original;
    }

    // E01-R02: retain the R01 comparison and recognize bounded work-location
    // annotations and agreeing nominal grade labels. Location is NOT scope
    // approval; no inferred unit conversion, grade equivalence, or quantity.
    private static readonly Regex ResearchLocationPrefix = new(
        @"^(?:擋土柱(?:工程)?|繫[樑梁]|中間樁基礎|二次防溢座|防溢座(?:基腳)?|開工PC|臨時鋪面|景觀結構|汙水處理設施|污水處理設施|回填)[- ]*");
    private const string ResearchFloor = @"(?:FS|RF|PF|B\d{1,2}F?|[-]?\d{1,2}F)L?(?:柱牆|[樑梁]版|版)?(?:\((?:含|不含)\))?(?:以上|以下)?";
    private static readonly Regex ResearchFloorSuffix = new(@"[,，-]" + ResearchFloor + @"(?:~" + ResearchFloor + @")?$");
    private static readonly Regex ResearchFy = new(@"\(\s*FY\s*=\s*(2800|4200|4900)\s*KGF?/CM2\s*\)");
    private static readonly Regex ResearchGradeNumber = new(@"280|420|490");
    private static readonly Regex ResearchLocationConcrete = new(
        @"^(?:預拌)?混凝土(?:(?:含|及|與)(?:澆置|澆灌|搗築|搗實|壓送(?:搗築|搗實)?|澆置及搗實)|工料(?:含)?澆置|澆置及搗實)?$");
    private static readonly Regex ResearchLocationRebar = new(
        @"^(?:高拉力|中拉力|普通拉力|普通|竹節|高拉|中拉)?鋼筋(?:材料(?:費)?|(?:及|與|含)(?:彎紮(?:組立|及組立)?|綁紮|加工(?:及組立|組立)?))?-?$");

    public SafeMappingDecision DecideExperimentalIdentityV2(string? name, string? spec, string? unit, decimal? quantity,
        Func<string?, int, bool> canConvert)
    {
        var prior = DecideExperimentalIdentity(name,spec,unit,quantity,canConvert);
        if (prior.Match is not null || prior.Code != "MAPPING_CONTEXT_REQUIRED") return prior;
        var n = Normalize(name);
        var sp = Normalize(spec);
        if ((sp.Length!=0 && sp!=n) || !Informative(n) || n.Contains('|') ||
            CoreVeto.IsMatch(n) || TwoAScopePolicy.ExcludesMaterialQuantity(name,spec) ||
            TwoAScopePolicy.ExcludesMaterialQuantity(n,sp)) return prior;
        var a = ResearchFloorSuffix.Replace(n,"",1);
        // Negation is allowed solely inside a syntactically bounded floor locator.
        if (ResearchServiceVeto.IsMatch(a)) return prior;
        a = ResearchLocationPrefix.Replace(a,"",1);
        string? family = null;
        if (a.Contains("混凝土") && !Regex.IsMatch(a,"鋼筋|鋼骨"))
        {
            var rest = RemoveSingleToken(a,StrengthEvidence,true);
            if (rest is not null) rest = RemoveSingleToken(rest,ThicknessEvidence);
            if (rest is not null && ResearchLocationConcrete.IsMatch(CompactMaterialText(rest)))
                family = "混凝土";
        }
        else if (a.Contains("鋼筋") && !Regex.IsMatch(a,"混凝土|鋼骨"))
        {
            var fy = ResearchFy.Matches(a);
            if (fy.Count > 0)
            {
                var grades = GradeEvidence.Matches(a);
                if (fy.Count!=1 || grades.Count!=1) return prior;
                var grade = ResearchGradeNumber.Match(grades[0].Value);
                // Compare conventional nominal labels, NOT physical equality or a conversion factor.
                if (!grade.Success || fy[0].Groups[1].Value != grade.Value+"0") return prior;
                a = RemoveSingleToken(a,ResearchFy)!;
            }
            var rest = RemoveSingleToken(a,GradeEvidence,true);
            if (rest is not null) rest = RemoveSingleToken(rest,ResearchRebarSize);
            if (rest is not null && ResearchLocationRebar.IsMatch(CompactMaterialText(rest)))
                family = "鋼筋";
        }
        return family is null ? prior : MatchCatalog(name,spec,unit,quantity,null,canConvert,family) ?? prior;
    }

    // D112 research only: explicit separated specification and bounded location.
    // Never authorizes automatic mapping or publication; retain original decision.
    private static readonly Regex D112Location = new(
        @"\s+(?:[1-9][0-9]?F(?:柱牆|梁版|樑版)|基礎底版|屋頂女兒牆)$");
    private static readonly Regex D112RebarSpec = new(
        @"^SD(?:280|420W?|490W?)\s+D[0-9]{1,2}(?:/D[0-9]{1,2})?$");

    public CoreReviewEvidence? ReviewSeparatedCoreLocation(string? name, string? spec,
        string? unit, decimal? quantity, Func<string?, int, bool> canConvert)
    {
        var n = Normalize(name);
        var sp = Normalize(spec);
        if (quantity is null or <= 0 || !D112Location.IsMatch(n) ||
            CoreVeto.IsMatch(n + " " + sp) ||
            TwoAScopePolicy.ExcludesMaterialQuantity(name, spec)) return null;
        var materialName = D112Location.Replace(n, "");
        string? family = materialName == "竹節鋼筋材料" && D112RebarSpec.IsMatch(sp)
            ? "鋼筋"
            : materialName == "預拌混凝土" && Regex.IsMatch(sp, "^" + StrengthToken + "$")
                ? "混凝土" : null;
        if (family is null) return null;
        var key = QualifiedKeyword(name, spec);
        var result = MatchCatalog(name, spec, unit, quantity, key, canConvert, family);
        return result?.Match is { } match && result.Code == "QUANTITY_REVIEW_REQUIRED"
            ? new CoreReviewEvidence(match.MaterialId, "MATERIAL_SCOPE_UNCONFIRMED") : null;
    }

    // D122 research only: bounded annotations and prefix thickness. Never
    // interprets placement, thickness or a service as approved material quantity.
    private static readonly Regex D122ConcreteAnnotation = new(
        @"\((?:[梁樑]下(?:基腳)?回填|(?:室內|廁所|浴室|走道)地坪(?:加築|回填))\)$");
    private static readonly Regex D122RebarAnnotation = new(@"\((?:一筆箍|閉合箍|箍筋)\)$");
    private static readonly Regex D122ThicknessPrefix = new(@"^[0-9]+(?:\.[0-9]+)?\s*(?:MM|CM)\s*TH\s+");

    public CoreReviewEvidence? ReviewBoundedCoreAnnotation(string? name, string? spec,
        string? unit, decimal? quantity, Func<string?, int, bool> canConvert)
    {
        var n=Normalize(name);
        var sp=Normalize(spec);
        if (quantity is null or <=0 || (sp.Length!=0 && sp!=n) ||
            !Informative(n) || n.Contains('|') || CoreVeto.IsMatch(n) ||
            ResearchServiceVeto.IsMatch(n) || TwoAScopePolicy.ExcludesMaterialQuantity(name,spec))
            return null;
        string? family=null;
        if (n.Contains("混凝土") && !Regex.IsMatch(n,"鋼筋|鋼骨"))
        {
            var a=D122ConcreteAnnotation.Replace(n,"",1);
            a=D122ThicknessPrefix.Replace(a,"",1);
            if(a==n) return null;
            var rest=RemoveSingleToken(a,StrengthEvidence,true);
            if(rest is not null && ResearchLocationConcrete.IsMatch(CompactMaterialText(rest))) family="混凝土";
        }
        else if(n.Contains("鋼筋") && !Regex.IsMatch(n,"混凝土|鋼骨"))
        {
            var a=D122RebarAnnotation.Replace(n,"",1);
            if(a==n) return null;
            var rest=RemoveSingleToken(a,GradeEvidence,true);
            if(rest is not null) rest=RemoveSingleToken(rest,ResearchRebarSize,true);
            if(rest is not null && ResearchLocationRebar.IsMatch(CompactMaterialText(rest))) family="鋼筋";
        }
        if(family is null) return null;
        var result=MatchCatalog(name,spec,unit,quantity,null,canConvert,family);
        return result?.Match is { } match && result.Code=="QUANTITY_REVIEW_REQUIRED"
            ? new CoreReviewEvidence(match.MaterialId,"MATERIAL_SCOPE_UNCONFIRMED") : null;
    }

    // D125: display-only integration of the validated cumulative identity rules.
    // Do not call from import, manual mapping, alias learning or history publication.
    public CoreReviewEvidence? ReviewPendingCoreIdentity(bool isDraft, bool isIgnored,
        string? mappingStatus, int? materialId, string? issueCode,
        string? name, string? spec, string? unit, decimal? quantity,
        Func<string?, int, bool> canConvert)
    {
        if (!isDraft || isIgnored || mappingStatus!="Pending" || materialId.HasValue ||
            issueCode is not ("MAPPING_CONTEXT_REQUIRED" or "NO_DICTIONARY_MATCH" or "UNVERIFIED_SPEC"))
            return null;
        var prior=DecideExperimentalIdentityV2(name,spec,unit,quantity,canConvert);
        if(prior.Match is { } match)
            return IsIdentityOnly(match.Keyword) && prior.Code=="QUANTITY_REVIEW_REQUIRED"
                ? new CoreReviewEvidence(match.MaterialId,"MATERIAL_SCOPE_UNCONFIRMED") : null;
        if(prior.Code is not ("NO_DICTIONARY_MATCH" or "MAPPING_CONTEXT_REQUIRED")) return null;
        var separated=ReviewSeparatedCoreLocation(name,spec,unit,quantity,canConvert);
        if(separated is not null) return separated;
        return prior.Code=="MAPPING_CONTEXT_REQUIRED"
            ? ReviewBoundedCoreAnnotation(name,spec,unit,quantity,canConvert) : null;
    }

    public int? SuggestForReview(string? name, string? spec, string? unit, decimal? quantity,
        Func<string?, int, bool> canConvert)
    {
        string? key = QualifiedKeyword(name, spec);
        if (key is null || quantity is null or <= 0) return null;
        var candidates = Candidates(name, spec, key).DistinctBy(x => x.MaterialId).Take(2).ToArray();
        return candidates is [var candidate] && candidate.IsActive && canConvert(unit, candidate.UnitId)
            ? candidate.MaterialId : null;
    }

    private IEnumerable<DictionaryMaterial> Candidates(string? itemName, string? spec, string? key)
    {
        string name = Normalize(itemName);
        string specification = Normalize(spec);
        return _terms.Where(term => !term.Key.Contains('|') && Informative(term.Key) &&
                (name.Contains(term.Key, StringComparison.Ordinal) ||
                 specification.Contains(term.Key, StringComparison.Ordinal)))
            .SelectMany(term => term).Concat(key is null ? Enumerable.Empty<DictionaryMaterial>() : _terms[key]);
    }
}
