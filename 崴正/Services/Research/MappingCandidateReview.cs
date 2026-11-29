using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Services;

namespace 崴正.Services.Research;

public sealed record MappingCandidateSuggestion(string[] Families, string IdentityState,
    int? MaterialId, string? MaterialName, string Reason, bool DuplicateMeasurementReview)
{
    public bool CanPublish => false;
}

public sealed record MappingCandidateBatch(string Status, IReadOnlyDictionary<long, MappingCandidateSuggestion> Items);

// Only advisory fields are returned. Existing mapping, quantity history and approval
// remain under their current services; this class never writes or changes those values.
public static class MappingCandidateReview
{
    private const int MaxDocumentRows = 5000;
    private static MappingCandidateBatch Empty(string status) => new(status, new Dictionary<long, MappingCandidateSuggestion>());

    public static MappingCandidateBatch Load(ApplicationDbContext db, int? projectId)
    {
        if (!projectId.HasValue) return Empty("SELECT_PROJECT");
        var project = db.ProjectMasters.AsNoTracking()
            .Where(p => p.ProjectId == projectId.Value && !p.IsDeleted)
            .Select(p => new { p.ProjectType, p.HistoryStatus }).SingleOrDefault();
        if (project is null || project.HistoryStatus != "Draft") return Empty("DRAFT_ONLY");
        if (project.ProjectType is not ("住宅" or "廠房")) return Empty("UNKNOWN_PROJECT_TYPE");

        // Always classify the entire document, not the filtered/paginated visible subset.
        var source = db.FinalBidItems.AsNoTracking().Where(x => x.ProjectMasterId == projectId.Value)
            .OrderBy(x => x.FinalBidItemId).Take(MaxDocumentRows + 1).ToList();
        if (source.Count > MaxDocumentRows) return Empty("DOCUMENT_LIMIT");
        if (source.Count == 0) return Empty("EMPTY");
        if (source.Any(r => r.RowNumber is null or <= 0 || string.IsNullOrWhiteSpace(r.SheetName))
            || source.GroupBy(r => (r.SheetName, r.RowNumber)).Any(g => g.Count() > 1)
            || source.Select(r => r.SourceFileName).Distinct(StringComparer.Ordinal).Count() != 1)
            return Empty("SOURCE_REVIEW");
        var inputs = source.Select(r => new CandidateInput(
            projectId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            r.SheetName!, r.RowNumber!.Value, project.ProjectType!,
            TwoAScopePolicy.ResolveEffectiveMajorCategory(r.MajorCategoryOverride,r.Category1,r.Category2,r.Category3) ?? "",
            r.ItemCode ?? "", r.ItemName, r.Spec ?? "", r.Note ?? "", r.Unit ?? "", r.Qty)).ToArray();

        // Existing saved Note is a whole-row snapshot, not an independently verified
        // material note. Use it only as conservative veto evidence; never offer quantity
        // or a publication decision based on it.
        var masters = (from m in db.MaterialMasters.AsNoTracking()
                       join u in db.UnitMasters.AsNoTracking() on m.UnitId equals u.UnitId
                       where m.MaterialName == "鋼筋" || m.MaterialName == "混凝土" || m.MaterialName == "結構鋼骨"
                       select new MasterSnapshot(m.MaterialId,m.MaterialName,u.UnitName,m.IsActive,u.IsActive,u.ToBaseFactor ?? 0m)).ToList();
        BidCandidatePreviewService service;
        try { service = new BidCandidatePreviewService(masters); }
        catch (ArgumentException) { return Empty("MASTER_NOT_READY"); }
        var results = service.EvaluateDocument(inputs);
        var names = masters.Where(m => m.Active && m.UnitActive).GroupBy(m => m.Id)
            .Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single().Name);
        var suggestions = new Dictionary<long, MappingCandidateSuggestion>();
        for (int i=0;i<source.Count;i++)
        {
            var item=source[i];
            if (item.IsIgnored) continue;
            var result=results[i];
            var duplicate=result.Reason=="DUPLICATE_MEASUREMENT_REVIEW";
            suggestions[item.FinalBidItemId]=new(result.Families,result.IdentityState,result.CandidateMaterialId,
                result.CandidateMaterialId.HasValue && names.TryGetValue(result.CandidateMaterialId.Value,out var name)?name:null,
                result.Reason,duplicate);
        }
        return new("READY", suggestions);
    }
}
