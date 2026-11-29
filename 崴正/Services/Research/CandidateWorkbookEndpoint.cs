using System.IO.Compression;
using System.Security.Cryptography;
using 崴正.Data;
using 崴正.Services;

namespace 崴正.Services.Research;

// Isolated upload preview: no persistence and no legacy import or publication.
public static class CandidateWorkbookEndpoint
{
    public const string SheetsPath = "/api/research/candidate-sheets";
    public const string PreviewPath = "/api/research/candidate-workbook";
    private const int MaxFile = 1800 * 1024;
    private const long MaxExpanded = 32 * 1024 * 1024;
    private const long MaxScanCells = 500_000;

    private static async Task<(byte[] Bytes, IFormCollection Form)> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        if (!request.HasFormContentType || request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) != true)
            throw new InvalidDataException("Expected multipart form.");
        var form = await request.ReadFormAsync(ct);
        var file = form.Files.GetFile("excelFile");
        if (form.Files.Count != 1 || file is null || file.Length <= 0 || file.Length > MaxFile ||
            !string.Equals(System.IO.Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Only bounded XLSX uploads are accepted.");
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        if (zip.Entries.Count > 256 || zip.Entries.Sum(e => e.Length) > MaxExpanded ||
            zip.GetEntry("xl/workbook.xml") is null || zip.GetEntry("[Content_Types].xml") is null)
            throw new InvalidDataException("Invalid or oversized workbook archive.");
        return (bytes, form);
    }

    public static async Task<IResult> SheetsAsync(HttpRequest request, CancellationToken ct)
    {
        try
        {
            var (bytes, _) = await ReadAsync(request, ct);
            var names = new TenderExcelParser().GetSheetNames(new MemoryStream(bytes), "preview.xlsx")
                .Where(n => !n.Contains("總表", StringComparison.Ordinal)).ToArray();
            return Results.Ok(new { sheets = names });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.BadRequest(new { code = "INVALID_WORKBOOK" });
        }
    }

    public static async Task<IResult> PreviewAsync(HttpRequest request, ApplicationDbContext db, CancellationToken ct)
    {
        CandidateInput[] input;
        try
        {
            var (bytes, form) = await ReadAsync(request, ct);
            var projectType = form["projectType"].ToString();
            var sheets = form["includedSheetNames"].ToArray();
            if (projectType is not ("住宅" or "廠房") || sheets.Length == 0 || sheets.Length > 32 ||
                sheets.Any(n => string.IsNullOrWhiteSpace(n) || n.Contains("總表", StringComparison.Ordinal)) ||
                sheets.Distinct(StringComparer.OrdinalIgnoreCase).Count() != sheets.Length)
                return Results.BadRequest(new { code = "INVALID_SELECTION" });
            var rows = new TenderExcelParser().Parse(new MemoryStream(bytes), "preview.xlsx", sheets!, MaxScanCells);
            // A document fingerprint is sufficient; never store or return original file name.
            var document = Convert.ToHexString(SHA256.HashData(bytes));
            input = rows.Select(r => new CandidateInput(document, r.SheetName, r.RowNumber,
                projectType, r.Category1, r.ItemCode, r.ItemName, r.Spec, r.ExplicitNote, r.Unit, r.Qty)).ToArray();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.BadRequest(new { code = "INVALID_WORKBOOK" });
        }
        return await CandidatePreviewEndpoint.HandleAsync(input, db, ct);
    }
}
