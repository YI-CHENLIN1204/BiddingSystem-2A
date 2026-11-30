using System.Text.RegularExpressions;

namespace 崴正.Services;

// Advisory billing description, not an approval or a quantity eligibility rule.
// An amount may include labor while its physical quantity remains meaningful.
public sealed record BillingScopeAdvice(string Scope, string Label, bool QuantityReviewRequired, string Message);

public static class BillingScopeReview
{
    private static readonly Regex Combined = new(@"含材料[、, ]*工資[及與]施工|含材料費[及與]工資|工料合一");
    private static readonly Regex Materials = new(@"純材料費|僅含材料費|只含材料費|僅材料費");
    private static readonly Regex Labor = new(@"純工資|僅含工資|只含工資|僅工資|純人工費|僅人工費");
    private static readonly Regex Negation = new(@"(?:不含|未含|不包含|不包括|不計|不|非|另列|另計)[ :]*$");
    private static readonly Regex Separate = new(@"^[ ( :、]*(?:分開|分別|分項|各自|另行|另)(?:計價|列計|列項|列計價)");
    private static bool Has(Regex pattern, string text) =>
        pattern.Matches(text).Cast<Match>().Any(m => !Negation.IsMatch(text[..m.Index]) &&
            !Separate.IsMatch(text[(m.Index + m.Length)..]));

    public static BillingScopeAdvice Describe(string? name, string? spec)
    {
        var n = SafeMaterialDictionary.Normalize(name);
        var s = SafeMaterialDictionary.Normalize(spec);
        bool combined = Has(Combined,n) || Has(Combined,s) || TwoAScopePolicy.IsExplicitSupplyAndInstall(name,spec);
        bool materials = Has(Materials,n) || Has(Materials,s);
        bool labor = Has(Labor,n) || Has(Labor,s);
        if ((combined?1:0)+(materials?1:0)+(labor?1:0)>1)
            return new("CONFLICT","計價敘述衝突",true,"請核對原標單及材料計量口徑；此提示不改變既有發布資格。");
        if (combined)
            return new("MATERIAL_AND_LABOR","材料費＋工資",true,"金額含工資，不宜當純材料單價；另確認物理數量及重複計量。此提示不授權數量發布。");
        if (labor)
            return new("LABOR_ONLY","純工資",true,"請核對是否為純工資及是否誤入材料數量基準；此提示不改寫歷史。");
        if (materials)
            return new("MATERIAL_ONLY","純材料費",false,"僅依明示計價文字辨識；材料身份、單位與數量仍依原規則核對。");
        return new("UNKNOWN","未確認",false,"沒有足夠明示計價文字，不推定為純材料費。");
    }
}
