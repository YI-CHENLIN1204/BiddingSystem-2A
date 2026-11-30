using 崴正.Services;

namespace 崴正.Services.Research;

// Offline candidate generation only. No persistence, no Auto authorization.
public sealed record ReviewedAliasObservation(int ProjectId, string Name, string? Spec,
    string? Unit, decimal? Quantity, DictionaryMaterial Material, bool Reviewed);
public sealed record AliasReviewCandidate(string Keyword, int MaterialId, int UnitId, int SupportingProjects);

public static class ReviewedAliasCandidates
{
    public static IReadOnlyList<AliasReviewCandidate> Build(
        IEnumerable<ReviewedAliasObservation> observations,
        IEnumerable<DictionaryMaterial> existing, Func<string?, int, bool> canConvert,
        int minimumProjects = 3)
    {
        if (minimumProjects < 1) throw new ArgumentOutOfRangeException(nameof(minimumProjects));
        var original = existing.ToArray();
        var result = new List<AliasReviewCandidate>();
        foreach (var group in observations.Where(x => x.Reviewed && x.ProjectId > 0)
            .Select(x => (Row: x, Key: SafeMaterialDictionary.QualifiedKeyword(x.Name, x.Spec)))
            .Where(x => x.Key is not null).GroupBy(x => x.Key!, StringComparer.Ordinal))
        {
            var rows = group.Select(x => x.Row).ToArray();
            var ids = rows.Select(x => (x.Material.MaterialId, x.Material.UnitId)).Distinct().ToArray();
            int support = rows.Select(x => x.ProjectId).Distinct().Count();
            if (support < minimumProjects || ids.Length != 1 ||
                rows.Any(x => !x.Material.IsActive || x.Quantity is null or <= 0 ||
                    !canConvert(x.Unit, x.Material.UnitId))) continue;
            var alias = rows[0].Material with { Keyword = group.Key };
            // Existing qualified and legacy conflicts veto suggestions. Never replace them.
            var matcher = new SafeMaterialDictionary(original.Append(alias));
            if (rows.Any(x => matcher.Decide(x.Name, x.Spec, x.Unit, x.Quantity, canConvert)
                    .Match?.MaterialId != alias.MaterialId)) continue;
            if (original.Any(x => SafeMaterialDictionary.Normalize(x.Keyword) == group.Key)) continue;
            result.Add(new(group.Key, alias.MaterialId, alias.UnitId, support));
        }
        return result.OrderBy(x => x.Keyword, StringComparer.Ordinal).ToArray();
    }
}

public sealed record PositiveRange(decimal Lower, decimal Median, decimal Upper)
{
    public bool IsValid => Lower > 0 && Lower <= Median && Median <= Upper;
}
public sealed record CalibrationObservation(int ProjectId, decimal Actual, PositiveRange Range);

// Offline only: preserve median, refuse malformed or overlapping calibration evidence.
public sealed class RangeCalibrationCandidate
{
    private readonly HashSet<int> _calibrationProjects;
    public decimal Factor { get; }
    public int SampleCount => _calibrationProjects.Count;
    private RangeCalibrationCandidate(decimal factor, HashSet<int> ids)
    {
        Factor = factor;
        _calibrationProjects = ids;
    }
    public static RangeCalibrationCandidate Fit(IEnumerable<CalibrationObservation> source,
        decimal coverage = 0.7m, int minimumProjects = 30)
    {
        if (coverage <= 0 || coverage >= 1 || minimumProjects < 30)
            throw new ArgumentOutOfRangeException(nameof(coverage));
        var rows = source.ToArray();
        var ids = rows.Select(x => x.ProjectId).ToHashSet();
        if (rows.Length < minimumProjects || ids.Count != rows.Length ||
            rows.Any(x => x.ProjectId <= 0 || x.Actual <= 0 || !x.Range.IsValid))
            throw new ArgumentException("Invalid or insufficient independent project calibration observations.");
        int rank = (int)decimal.Ceiling((rows.Length + 1) * coverage);
        if (rank > rows.Length) throw new ArgumentException("Insufficient calibration observations.");
        // exp(max(0, log(lo/y), log(y/hi))) equals max(1,lo/y,y/hi).
        var factors = rows.Select(x => Math.Max(1m,
            Math.Max(x.Range.Lower / x.Actual, x.Actual / x.Range.Upper))).Order().ToArray();
        return new RangeCalibrationCandidate(factors[rank - 1], ids);
    }
    public PositiveRange Apply(int projectId, PositiveRange range)
    {
        if (projectId <= 0 || _calibrationProjects.Contains(projectId) || !range.IsValid)
            throw new ArgumentException("Invalid range or calibration project overlap.");
        return new(range.Lower / Factor, range.Median, range.Upper * Factor);
    }
}
