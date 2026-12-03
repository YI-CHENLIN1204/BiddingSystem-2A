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

    public static string Token(TenderImportRowDto r) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new {
            r.SheetName,r.RowNumber,r.ItemCode,r.ItemName,r.Spec,r.Unit,r.Qty,
            r.UnitPrice,r.Amount,r.Category1,r.Category2,r.Category3,r.SourceEvidenceJson,r.ExplicitNote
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
                    !TwoAScopePolicy.IsKnownMajorCategory(choice.MajorCategory))
                    throw new InvalidDataException("人工工程大項確認與目前明細不符，請重新檢查工作表後確認。");
                row.ConfirmedMajorCategory=choice.MajorCategory.Trim();
                row.Note += $" | 人工確認標準工程大項：{row.ConfirmedMajorCategory}";
            }
        }
    }
}
