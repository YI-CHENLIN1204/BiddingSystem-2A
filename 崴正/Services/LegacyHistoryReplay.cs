using System.Security.Cryptography;
using 崴正.Models;

namespace 崴正.Services;

// Read-only historical replay. This is an advisory report, not an authorization to
// change a stored note, quantity, mapping, approval, transaction or estimate.
public static class LegacyHistoryReplay
{
    public sealed record RowReview(long FinalBidItemId, string SheetName, int RowNumber,
        string Status, string Charge, string Reason, string? ExistingDecision);
    public sealed record Report(string Status, IReadOnlyList<RowReview> Rows);

    public static Report Inspect(ProjectMaster project, IReadOnlyList<FinalBidItem> items,
        byte[]? originalBytes, IReadOnlyList<string>? selectedSheets,
        IReadOnlyList<TenderColumnSelection>? columnSelections = null)
    {
        Report Stop(string status) => new(status, Array.Empty<RowReview>());
        if (originalBytes is null || originalBytes.Length == 0) return Stop("OriginalUnavailable");
        if (string.IsNullOrWhiteSpace(project.SourceFileHash)) return Stop("MissingSourceHash");
        if (!string.Equals(Convert.ToHexString(SHA256.HashData(originalBytes)),project.SourceFileHash,StringComparison.OrdinalIgnoreCase))
            return Stop("SourceHashMismatch");
        // Start with native xlsx only; other formats need independent conversion evidence.
        if (!string.Equals(Path.GetExtension(project.SourceFileName),".xlsx",StringComparison.OrdinalIgnoreCase))
            return Stop("UnsupportedSourceFormat");
        if (items.Count == 0 || items.Any(x=>x.ProjectMasterId != project.ProjectId ||
            string.IsNullOrWhiteSpace(x.SheetName) || x.RowNumber is null or <=0))
            return Stop("MissingSourceCoordinates");
        if (selectedSheets is null || selectedSheets.Count == 0 ||
            !selectedSheets.ToHashSet(StringComparer.Ordinal).SetEquals(items.Select(x=>x.SheetName!)))
            return Stop("SheetSelectionUnverified");
        // Explicit selections may reconstruct the original columns, but row decisions must
        // never be replayed as evidence. The caller/human must verify the note column.
        if (columnSelections?.Any(x=>x.RowClassifications?.Count>0)==true)
            return Stop("ReviewSelectionsNotSourceEvidence");
        if (items.Select(x=>(x.SheetName!,x.RowNumber!.Value)).Distinct().Count()!=items.Count)
            return Stop("DuplicateStoredCoordinates");

        List<TenderImportRowDto> rows;
        try {
            using var stream = new MemoryStream(originalBytes);
            rows = new TenderExcelParser().Parse(stream,project.SourceFileName!,
                selectedSheets.ToArray(),columnSelections:columnSelections?.ToArray());
        } catch (Exception ex) when (ex is InvalidDataException or ArgumentException or NotSupportedException) {
            return Stop("ParserRejected");
        }
        if (rows.Count!=items.Count || rows.Select(x=>(x.SheetName,x.RowNumber)).Distinct().Count()!=rows.Count)
            return Stop("RowRosterMismatch");
        var byKey=rows.ToDictionary(x=>(x.SheetName,x.RowNumber));
        static bool Same(string? a,string? b)=> string.Equals(a??"",b??"",StringComparison.Ordinal);
        var result = new List<RowReview>();
        foreach(var item in items.OrderBy(x=>x.SheetName,StringComparer.Ordinal).ThenBy(x=>x.RowNumber))
        {
            if(!byKey.TryGetValue((item.SheetName!,item.RowNumber!.Value),out var source))
                return Stop("RowRosterMismatch");
            if(!Same(item.ItemCode,source.ItemCode)||!Same(item.ItemName,source.ItemName)||
               !Same(item.Spec,source.Spec)||!Same(item.Unit,source.Unit)||
               !Same(item.Category1,source.Category1)||!Same(item.Category2,source.Category2)||!Same(item.Category3,source.Category3)||
               item.Qty!=source.Qty||item.UnitPrice!=source.UnitPrice||item.Amount!=source.Amount)
                return Stop("StoredRowDiffers");
            string? existing=TargetQuantityReview.Read(item.SourceEvidenceJson);
            var charge=TenderChargeEvidence.Classify(source.ItemName,source.Spec,source.ExplicitNote,source.Unit,source.Qty);
            // Never derive note from concatenated legacy Note. No automatic import or mapping.
            string status=TargetQuantityReview.Note(item.SourceEvidenceJson)!=null?"AlreadyHasIndependentNote":
                item.IsIgnored?"IgnoredKeep":
                existing!=null?"ExistingDecisionReview":
                charge.Charge=="labor"||charge.Reason=="other_charge"?"ReviewExclude":
                charge.Charge=="bundle"||TwoAScopePolicy.IsExplicitSupplyAndInstall(source.ItemName,source.Spec)?"ReviewBundle":
                charge.Charge=="material"?"ReviewMaterial":"ReviewUnknown";
            result.Add(new(item.FinalBidItemId,source.SheetName,source.RowNumber,status,charge.Charge,charge.Reason,existing));
        }
        return new("CandidatesOnly",result);
    }
}
