using 崴正.Models;

namespace 崴正.Services;

// Explicit opt-in research policy. No assumed duration, no fallback to import/start date.
// Calendar date is Taiwan local; same-day closure/approval is excluded conservatively.
public static class HistoricalCloseDatePolicy
{
    public static DateTime ApprovalCutoffUtc(DateTime asOf) =>
        DateTime.SpecifyKind(asOf.Date.AddHours(-8), DateTimeKind.Utc);

    public static bool IsEligible(ProjectSimilarityTargetDto target, ProjectMaster candidate)
    {
        if (!target.UseCloseDate) return true;
        if (target.ProjectDate == default || candidate.IsDeleted ||
            candidate.HistoryStatus != "Approved" ||
            target.ExcludeProjectId == candidate.ProjectId ||
            !candidate.CloseDate.HasValue || !candidate.HistoryApprovedAt.HasValue)
            return false;
        return candidate.CloseDate.Value.Date < target.ProjectDate.Date &&
            candidate.HistoryApprovedAt.Value < ApprovalCutoffUtc(target.ProjectDate);
    }

    public static DateTime? ReferenceDate(ProjectSimilarityTargetDto target, DateTime? start, DateTime? close) =>
        target.UseCloseDate ? close?.Date : start;

    public static DateTime TargetDate(ProjectSimilarityTargetDto target) =>
        target.UseCloseDate ? target.ProjectDate.Date : target.ProjectDate;
}
