using System.Text;
using System.Text.RegularExpressions;
using 崴正.Models;

namespace 崴正.Services.Research;

// D083 experimental rule table only. Never replace the production source fields.
// A default is a candidate, not an independently verified construction scope.
public static class StandardWorkCandidate
{
    public record Decision(string? WorkCode, string? WorkName, string? MajorCategory, string State, string Reason);
    private static string Norm(string? x) => Regex.Replace((x ?? "").Normalize(NormalizationForm.FormKC), @"\s+", "").ToUpperInvariant();
    private static bool Has(string text, params string[] terms) => terms.Any(text.Contains);

    public static Decision Classify(TenderImportRowDto row, string? confirmedMajor = null)
    {
        var name = Norm(row.ItemName);
        var spec = Norm(row.Spec);
        var text = name + "|" + spec;
        var headings = new[] { row.Category1, row.Category2, row.Category3 };
        var sourceMajors = headings.Select(x => TwoAScopePolicy.ResolveMajorCategory(x))
            .Where(x => x != null).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        bool form = Has(text, "模板", "模版", "清水模", "系統模");
        bool rebar = Has(text, "鋼筋", "SD280", "SD420");
        bool concrete = Has(text, "混凝土", "預拌");
        int families = (form ? 1 : 0) + (rebar ? 1 : 0) + (concrete ? 1 : 0);
        string? code = families != 1 ? null : form ? "FORMWORK" : rebar ? "REBAR_WORK" : "CONCRETE_WORK";
        string? work = code switch { "FORMWORK" => "模板工程", "REBAR_WORK" => "鋼筋工程", "CONCRETE_WORK" => "混凝土工程", _ => null };

        if (!string.IsNullOrWhiteSpace(confirmedMajor))
        {
            if (!TwoAScopePolicy.IsKnownMajorCategory(confirmedMajor))
                return new(code, work, null, "Review", "InvalidManualCategory");
            return new(code, work, confirmedMajor.Trim(), "Manual", "ConfirmedSystemCategory");
        }
        if (families > 1)
            return new(null, null, null, "Review", "MultipleWorkFamilies");
        if (families == 0)
            return new(null, null, null, "Review", "NoStandardWorkRule");
        // Non-structural / temporary / demolition terms must not be silently forced into RC scope.
        bool normalFormRemoval = form && Has(name, "模板拆除", "模版拆除", "模板拆卸") && !Has(name, "既有", "舊有");
        if ((!normalFormRemoval && Has(text, "拆除")) ||
            Has(text, "打除", "道路", "路面", "人行道", "排水溝", "景觀", "臨時", "假設", "墊層", "植筋", "鋼筋組立用室內架"))
            return new(code, work, null, "Review", "DifferentWorkPurpose");
        bool foundation = Has(text, "基礎", "基腳", "承台", "樁帽", "地梁", "筏基");
        bool above = Has(text, "地上", "上部結構", "樓板", "梁柱", "柱梁");
        bool sourceFoundation = sourceMajors.Any(x => x is "基礎工程" or "土方及基礎工程");
        bool sourceStructural = sourceMajors.Contains("結構體工程");
        bool sourceOther = sourceMajors.Any(x => x is not ("基礎工程" or "土方及基礎工程" or "結構體工程"));
        if ((foundation && above) || (sourceFoundation && sourceStructural) ||
            (foundation && sourceStructural) || (above && sourceFoundation) || sourceOther)
            return new(code, work, null, "Review", "ConflictingScopeEvidence");
        if (foundation || sourceFoundation)
            return new(code, work, "土方及基礎工程", "Candidate", "FoundationScope");
        if (above || sourceStructural)
            return new(code, work, "結構體工程", "Candidate", "StructuralScope");
        // Canonical default for ordinary core work. Explicitly flag missing scope, not a final assignment.
        return new(code, work, "結構體工程", "Provisional", "DefaultCoreWorkScopeUnconfirmed");
    }
}
