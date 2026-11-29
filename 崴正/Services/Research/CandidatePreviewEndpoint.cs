using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;

namespace 崴正.Services.Research;

// Narrow test-mode credential, not a user account or production authorization system.
public sealed class CandidateAccessGate
{
    private readonly byte[] expected;
    public CandidateAccessGate(string? token)
    {
        if (token is null || token.Length != 64 || !token.All(Uri.IsHexDigit))
            throw new InvalidOperationException("Research candidate token must be 64 hex characters.");
        expected = Encoding.ASCII.GetBytes(token);
    }

    public bool Allows(string authorization)
    {
        const string prefix = "Bearer ";
        if (!authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            || authorization.Length != prefix.Length + 64) return false;
        var supplied = authorization[prefix.Length..];
        if (!supplied.All(Uri.IsHexDigit)) return false;
        return CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(supplied));
    }
}

public static class CandidatePreviewEndpoint
{
    public const string Path = "/api/research/candidate-preview";
    public const int MaxRows = 2000;
    public static bool IsAllowedPath(string? path) => new[] { Path, CandidateWorkbookEndpoint.SheetsPath, CandidateWorkbookEndpoint.PreviewPath }
        .Contains(path, StringComparer.OrdinalIgnoreCase);

    private static bool TextOk(string? text, int max, bool required = false) =>
        text is not null && text.Length <= max && (!required || !string.IsNullOrWhiteSpace(text));

    private static bool Valid(CandidateInput? row) =>
        row is not null && TextOk(row.Document, 128, true) && TextOk(row.Sheet, 128, true)
        && row.Row > 0 && row.ProjectType is "住宅" or "廠房"
        && TextOk(row.MajorCategory, 256) && TextOk(row.ItemCode, 128)
        && TextOk(row.Name, 1024, true) && TextOk(row.Spec, 1024)
        && TextOk(row.Note, 1024) && TextOk(row.Unit, 64);

    public static async Task<IResult> HandleAsync(CandidateInput?[]? rows, ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        if (rows is null || rows.Length == 0 || rows.Length > MaxRows || rows.Any(r => !Valid(r)))
            return Results.BadRequest(new { code = "INVALID_ROWS" });
        var input = rows.Select(r => r!).ToArray();
        if (input.Select(r => r.Document).Distinct(StringComparer.Ordinal).Count() != 1
            || input.Select(r => r.ProjectType).Distinct(StringComparer.Ordinal).Count() != 1
            || input.GroupBy(r => (r.Sheet, r.Row)).Any(g => g.Count() > 1))
            return Results.BadRequest(new { code = "INVALID_DOCUMENT" });

        List<MasterSnapshot> masters;
        try
        {
            // Exact target names; no client-supplied IDs and no SaveChanges.
            masters = await (from m in db.MaterialMasters.AsNoTracking()
                             join u in db.UnitMasters.AsNoTracking() on m.UnitId equals u.UnitId
                             where m.MaterialName == "鋼筋" || m.MaterialName == "混凝土" || m.MaterialName == "結構鋼骨"
                             select new MasterSnapshot(m.MaterialId, m.MaterialName, u.UnitName,
                                 m.IsActive, u.IsActive, u.ToBaseFactor ?? 0m))
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { code = "MASTER_UNAVAILABLE" }, statusCode: 503);
        }
        BidCandidatePreviewService service;
        try { service = new BidCandidatePreviewService(masters); }
        catch (ArgumentException)
        {
            return Results.Json(new { code = "MASTER_NOT_READY" }, statusCode: 503);
        }
        var results = service.EvaluateDocument(input);
        return Results.Ok(new { count = results.Length, canPublish = false, rows = results });
    }
}
