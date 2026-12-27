using System.Security.Cryptography;
using System.Text.Json;
using 崴正.Models;

namespace 崴正.Services;

// Explicit human selections only. The server re-parses the workbook and checks
// the exact row token before accepting any classification. No source rewrite.
public sealed class TenderRowClassification
{
    public int RowNumber { get; set; }
    public string RowToken { get; set; } = "";
    public string MajorCategory { get; set; } = "";
    public string? QuantityDecision { get; set; }
    public string? DetailDecision { get; set; }

    public static string Token(TenderImportRowDto r) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new {
            r.SheetName,r.RowNumber,r.ItemCode,r.ItemName,r.Spec,r.Unit,r.Qty,
            r.UnitPrice,r.Amount,r.Category1,r.Category2,r.Category3,r.SourceEvidenceJson,r.ExplicitNote,r.RequiresDetailReview
        })));

    public static string? Effective(TenderImportRowDto r) =>
        TwoAScopePolicy.ResolveEffectiveMajorCategory(r.ConfirmedMajorCategory,r.Category1,r.Category2,r.Category3);

    public static void Apply(List<TenderImportRowDto> rows,IReadOnlyCollection<TenderColumnSelection>? selections)
    {
        if (selections == null) return;
        var lookup = rows.ToDictionary(r => (r.SheetName.ToUpperInvariant(),r.RowNumber));
        foreach(var sheet in selections)
        {
            var choices=sheet.RowClassifications;
            if(choices==null)continue;
            var seen=new HashSet<int>();
            foreach(var choice in choices)
            {
                if(choice==null || !seen.Add(choice.RowNumber) ||
                    !lookup.TryGetValue((sheet.SheetName.ToUpperInvariant(),choice.RowNumber),out var row) ||
                    !string.Equals(choice.RowToken,Token(row),StringComparison.Ordinal) ||
                    (!string.IsNullOrWhiteSpace(choice.MajorCategory) && !TwoAScopePolicy.IsKnownMajorCategory(choice.MajorCategory)) ||
                    (string.IsNullOrWhiteSpace(choice.MajorCategory) && string.IsNullOrWhiteSpace(choice.QuantityDecision) && string.IsNullOrWhiteSpace(choice.DetailDecision)))
                    throw new InvalidDataException("人工工程大項確認與目前明細不符，請重新檢查工作表後確認。");
                if (!string.IsNullOrWhiteSpace(choice.DetailDecision))
                {
                    if (!row.RequiresDetailReview || choice.DetailDecision is not ("Include" or "Exclude") ||
                        (choice.DetailDecision == "Exclude" && (!string.IsNullOrWhiteSpace(choice.MajorCategory) || !string.IsNullOrWhiteSpace(choice.QuantityDecision))))
                        throw new InvalidDataException("明細／摘要確認不符合目前來源列。");
                    row.ConfirmedDetailDecision=choice.DetailDecision;
                    row.Note += $" | 人工確認明細／摘要：{choice.DetailDecision}";
                }
                if (!string.IsNullOrWhiteSpace(choice.MajorCategory))
                {
                    row.ConfirmedMajorCategory=choice.MajorCategory.Trim();
                    row.Note += $" | 人工確認標準工程大項：{row.ConfirmedMajorCategory}";
                }
                if (!string.IsNullOrWhiteSpace(choice.QuantityDecision))
                {
                    if (!TargetQuantityReview.IsAllowed(row,choice.QuantityDecision))
                        throw new InvalidDataException("人工材料量確認不符合結構體工程範圍、材料資格或單位，請核對原始明細。");
                    row.ConfirmedQuantityDecision=choice.QuantityDecision;
                }
            }
        }
    }
}
