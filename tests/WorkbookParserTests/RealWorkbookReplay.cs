using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Services;

internal static class RealWorkbookReplay
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private sealed record Source(string Path, string Sha256, string[] SelectedSheets, TenderColumnSelection[]? ColumnSelections = null);
    private sealed record Manifest(Source[] Files);
    private sealed record RowResult(int FileIndex, string Sheet, int RowNumber, int? BeforeId, string? BeforeCode,
        bool BeforeIdentityOnly, int? AfterId, string? AfterCode, bool AfterIdentityOnly, bool PositiveTriple, bool AmountConsistent, int? ReviewMaterialId, string? ReviewScope, string? QuantityEvidenceSheet, int? QuantityEvidenceRow, int? ExperimentalId, bool ExperimentalIdentityOnly, string? ExperimentalCode, int? ExperimentalV2Id, bool ExperimentalV2IdentityOnly, string? ExperimentalV2Code);
    private sealed record FileResult(int FileIndex, string Status, int Rows);
    // Test/replay diagnostics only. Match exact item identity and quantity within
    // one workbook, never infer final scope or authorize publication.
    private sealed record QuantityObservation(string Sheet, int Row, string? Code, string? Name,
        string? Spec, string? Unit, decimal? Qty, decimal? Price, decimal? Amount);
    private static Dictionary<(string Sheet,int Row),QuantityObservation> QuantityEvidence(
        IEnumerable<QuantityObservation> observations)
    {
        var index=observations.Where(x=>x.Qty is >0 &&
            !string.IsNullOrWhiteSpace(x.Code) && !string.IsNullOrWhiteSpace(x.Name) &&
            !string.IsNullOrWhiteSpace(x.Unit))
            .GroupBy(x=>(SafeMaterialDictionary.Normalize(x.Code),
                SafeMaterialDictionary.Normalize(x.Name), SafeMaterialDictionary.Normalize(x.Spec),
                SafeMaterialDictionary.Normalize(x.Unit), x.Qty));
        var result=new Dictionary<(string Sheet,int Row),QuantityObservation>();
        foreach(var group in index)
        {
            var rows=group.ToArray();
            // Unique priced row and unique quantity-only counterpart. Multiple
            // matching rows could represent distinct work locations or revisions.
            if(rows.Length!=2) continue;
            var priced=rows.Where(x=>CheckAmount(x.Qty,x.Price,x.Amount).Consistent).ToArray();
            var unpriced=rows.Where(x=>x.Price is null && x.Amount is null).ToArray();
            if(priced.Length!=1 || unpriced.Length!=1 ||
                string.Equals(priced[0].Sheet,unpriced[0].Sheet,StringComparison.OrdinalIgnoreCase)) continue;
            result.Add((priced[0].Sheet,priced[0].Row),unpriced[0]);
        }
        return result;
    }
    // An arithmetic check is an evidence-quality metric, not an accuracy label.
    private static (bool Positive, bool Consistent) CheckAmount(decimal? qty, decimal? price, decimal? amount)
    {
        if (qty is not > 0 || price is not > 0 || amount is not > 0) return (false,false);
        try { return (true, Math.Abs(qty.Value*price.Value-amount.Value)<=Math.Max(.5m,amount.Value*.000000001m)); }
        catch (OverflowException) { return (true,false); }
    }
    private static string Hash(Stream stream) => Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    private static void WriteNew(string path, object value)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(file, value, Json);
    }

    // Local inventory only. Do not select every worksheet by default or claim that it is final.
    public static void Inventory(string directory, string output)
    {
        var parser = new TenderExcelParser();
        // The real workbook bundle has residential/factory subdirectories.
        // Ignore symlinks/reparse points and Excel temporary lock files.
        var files = Directory.EnumerateFiles(directory, "*", new EnumerationOptions {
            RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint,
            IgnoreInaccessible = false
        }).Where(p => !Path.GetFileName(p).StartsWith("~$", StringComparison.Ordinal) &&
            Path.GetExtension(p).ToLowerInvariant() is ".xlsx" or ".xls")
            .OrderBy(p => p, StringComparer.Ordinal).ToArray();
        if (files.Length == 0) throw new InvalidDataException("No Excel files found.");
        var result = new List<object>();
        for (int i = 0; i < files.Length; i++)
        {
            try
            {
                using var source = File.OpenRead(files[i]);
                var sha = Hash(source);
                source.Position = 0;
                var sheets = parser.GetSheetNames(source, files[i]);
                // Probe each worksheet independently so one ambiguous sheet does not
                // hide the usable ones. This is inventory, not a final-sheet decision.
                var probes = new List<object>();
                foreach (var sheet in sheets)
                {
                    try
                    {
                        using var probeStream = File.OpenRead(files[i]);
                        var rows = parser.Parse(probeStream, files[i], new[] { sheet }, maxScanCells: 5_000_000);
                        probes.Add(new { Sheet = sheet, Rows = rows.Count,
                            Status = rows.Count > 0 ? "ParsedCandidate" : "NoParsedRows" });
                    }
                    catch (Exception e) when (e is InvalidDataException or IOException or ArgumentException)
                    {
                        probes.Add(new { Sheet = sheet, Rows = 0, Status = "NeedsColumnReview", ErrorType = e.GetType().Name });
                    }
                }
                result.Add(new { Path = Path.GetFullPath(files[i]), Sha256 = sha, AvailableSheets = sheets,
                    SheetProbes = probes, SelectedSheets = Array.Empty<string>(), Status = "NeedsSelection" });
            }
            catch (Exception e)
            {
                result.Add(new { Path = Path.GetFullPath(files[i]), SelectedSheets = Array.Empty<string>(),
                    Status = "InventoryFailed", ErrorType = e.GetType().Name });
            }
        }
        WriteNew(output, new { Files = result });
        Console.WriteLine($"Inventory: {files.Length} files; select final worksheets and verify columns before replay.");
    }

    public static void Run(string manifestPath, string output)
    {
        var manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(manifestPath), Json)
            ?? throw new InvalidDataException("Invalid manifest.");
        if (manifest.Files is null || manifest.Files.Length == 0 ||
            manifest.Files.Any(x => x.SelectedSheets is null || x.SelectedSheets.Length == 0 ||
                x.SelectedSheets.Distinct(StringComparer.OrdinalIgnoreCase).Count() != x.SelectedSheets.Length ||
                string.IsNullOrWhiteSpace(x.Path) || string.IsNullOrWhiteSpace(x.Sha256)) ||
            manifest.Files.Select(x => x.Sha256).Distinct(StringComparer.OrdinalIgnoreCase).Count() != manifest.Files.Length)
            throw new InvalidDataException("Every distinct file must have a verified SHA-256 and explicit unique final-sheet selection.");

        // Same frozen dictionary and conversion snapshot for both versions; no SaveChanges or migration.
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Set an authorized PostgreSQL read-only connection in the environment.");
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
        using var tx = db.Database.BeginTransaction(IsolationLevel.RepeatableRead);
        db.Database.ExecuteSqlRaw("SET TRANSACTION READ ONLY");
        var terms = (from entry in db.ItemDictionaries.AsNoTracking()
            join material in db.MaterialMasters.AsNoTracking()
                on entry.Material_Id equals material.MaterialId into materials
            from material in materials.DefaultIfEmpty()
            select new DictionaryMaterial(entry.Keyword, entry.Material_Id,
                material == null ? 0 : material.UnitId, material != null && material.IsActive)).ToArray();
        var catalog = (from material in db.MaterialMasters.AsNoTracking()
            join unit in db.UnitMasters.AsNoTracking() on material.UnitId equals unit.UnitId
            select new DictionaryMaterial(material.MaterialName, material.MaterialId, material.UnitId,
                material.IsActive && unit.IsActive)).ToArray();
        var units = new UnitConversionService(db);
        var before = new FrozenA00d062Dictionary(terms, catalog);
        var after = new SafeMaterialDictionary(terms, catalog);
        var parser = new TenderExcelParser();
        var records = new List<RowResult>();
        var files = new List<FileResult>();
        var manifestDir = Path.GetDirectoryName(Path.GetFullPath(manifestPath))!;
        for (int i = 0; i < manifest.Files.Length; i++)
        {
            var spec = manifest.Files[i];
            try
            {
                var file = Path.GetFullPath(spec.Path, manifestDir);
                using var stream = File.OpenRead(file);
                if (!Hash(stream).Equals(spec.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("File hash differs from manifest.");
                stream.Position = 0;
                var rows = parser.Parse(stream, file, spec.SelectedSheets, maxScanCells: 5_000_000,
                    columnSelections: spec.ColumnSelections);
                if (rows.Select(x => (x.SheetName, x.RowNumber)).Distinct().Count() != rows.Count)
                    throw new InvalidDataException("Duplicate source row.");
                var quantityEvidence=QuantityEvidence(rows.Select(x=>new QuantityObservation(x.SheetName,x.RowNumber,
                    x.ItemCode,x.ItemName,x.Spec,x.Unit,x.Qty,x.UnitPrice,x.Amount)));
                var local = rows.Select(row =>
                {
                    var a = before.Decide(row.ItemName, row.Spec, row.Unit, row.Qty, units.CanConvert);
                    var b = after.Decide(row.ItemName, row.Spec, row.Unit, row.Qty, units.CanConvert);
                    var experimental=after.DecideExperimentalIdentity(row.ItemName,row.Spec,row.Unit,row.Qty,units.CanConvert);
                    var experimentalV2=after.DecideExperimentalIdentityV2(row.ItemName,row.Spec,row.Unit,row.Qty,units.CanConvert);
                    var evidence=CheckAmount(row.Qty,row.UnitPrice,row.Amount);
                    var review=b.Match is null ? after.ReviewCoreEvidence(row.ItemName,row.Spec,row.Unit,row.Qty,units.CanConvert) : null;
                    quantityEvidence.TryGetValue((row.SheetName,row.RowNumber),out var corroboration);
                    return new RowResult(i+1, row.SheetName, row.RowNumber, a.Match?.MaterialId, a.Code,
                        SafeMaterialDictionary.IsIdentityOnly(a.Match?.Keyword), b.Match?.MaterialId, b.Code,
                        SafeMaterialDictionary.IsIdentityOnly(b.Match?.Keyword), evidence.Positive, evidence.Consistent, review?.MaterialId, review?.Scope, corroboration?.Sheet, corroboration?.Row, experimental.Match?.MaterialId, SafeMaterialDictionary.IsIdentityOnly(experimental.Match?.Keyword), experimental.Code, experimentalV2.Match?.MaterialId, SafeMaterialDictionary.IsIdentityOnly(experimentalV2.Match?.Keyword), experimentalV2.Code);
                }).ToArray();
                records.AddRange(local);
                files.Add(new FileResult(i+1, rows.Count == 0 ? "NoParsedRows" : "Parsed", rows.Count));
            }
            catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException)
            {
                // File-level fail closed. No raw tender content or exception message in logs.
                files.Add(new FileResult(i+1, e.GetType().Name, 0));
            }
        }
        tx.Rollback();
        int count = records.Count, aCount = records.Count(x => x.BeforeId.HasValue), bCount = records.Count(x => x.AfterId.HasValue);
        int gained = records.Count(x => !x.BeforeId.HasValue && x.AfterId.HasValue);
        int lost = records.Count(x => x.BeforeId.HasValue && !x.AfterId.HasValue);
        int changed = records.Count(x => x.BeforeId.HasValue && x.AfterId.HasValue && x.BeforeId != x.AfterId);
        int gainedIdentity = records.Count(x => !x.BeforeId.HasValue && x.AfterId.HasValue && x.AfterIdentityOnly);
        decimal? Rate(int n) => count == 0 ? null : 100m*n/count;
        WriteNew(output, new { Baseline = "a00d062", Candidate = "token-core-v4", Files = files,
            Terms = terms.Length, Catalog = catalog.Length, ParsedRows = count,
            CompleteSelectedFileReplay = files.All(x => x.Status == "Parsed"),
            BeforeMatched = aCount, AfterMatched = bCount, BeforeCoverage = Rate(aCount), AfterCoverage = Rate(bCount),
            Gained = gained, Lost = lost, ChangedMaterial = changed, GainedIdentityOnly = gainedIdentity,
            BeforeNonIdentityMatches = records.Count(x => x.BeforeId.HasValue && !x.BeforeIdentityOnly),
            AfterNonIdentityMatches = records.Count(x => x.AfterId.HasValue && !x.AfterIdentityOnly),
            PositiveTripleRows = records.Count(x=>x.PositiveTriple),
            ArithmeticConsistentRows = records.Count(x=>x.AmountConsistent),
            PositiveTripleBeforeMatches = records.Count(x=>x.PositiveTriple && x.BeforeId.HasValue),
            PositiveTripleAfterMatches = records.Count(x=>x.PositiveTriple && x.AfterId.HasValue),
            PositiveTripleAfterIdentityOnly = records.Count(x=>x.PositiveTriple && x.AfterIdentityOnly),
            AdditionalReviewEvidenceRows = records.Count(x=>x.ReviewMaterialId.HasValue),
            PositiveTripleAdditionalReviewEvidenceRows = records.Count(x=>x.PositiveTriple && x.ReviewMaterialId.HasValue),
            PositiveTripleServiceScopeUnconfirmed = records.Count(x=>x.PositiveTriple && x.ReviewScope=="SERVICE_SCOPE_UNCONFIRMED"),
            PositiveTripleMaterialScopeUnconfirmed = records.Count(x=>x.PositiveTriple && x.ReviewScope=="MATERIAL_SCOPE_UNCONFIRMED"),
            CrossSheetQuantityEvidenceRows = records.Count(x=>x.QuantityEvidenceRow.HasValue),
            ServiceScopeCrossSheetQuantityEvidenceRows = records.Count(x=>x.ReviewScope=="SERVICE_SCOPE_UNCONFIRMED" && x.QuantityEvidenceRow.HasValue),
            ExperimentalMatched = records.Count(x=>x.ExperimentalId.HasValue),
            ExperimentalIdentityOnly = records.Count(x=>x.ExperimentalId.HasValue && x.ExperimentalIdentityOnly),
            ExperimentalGained = records.Count(x=>!x.AfterId.HasValue && x.ExperimentalId.HasValue),
            ExperimentalGainedNonIdentity = records.Count(x=>!x.AfterId.HasValue && x.ExperimentalId.HasValue && !x.ExperimentalIdentityOnly),
            ExperimentalLost = records.Count(x=>x.AfterId.HasValue && !x.ExperimentalId.HasValue),
            ExperimentalChangedMaterial = records.Count(x=>x.AfterId.HasValue && x.ExperimentalId.HasValue && x.AfterId != x.ExperimentalId),
            ExperimentalCoverage = Rate(records.Count(x=>x.ExperimentalId.HasValue)),
            ExperimentalV2Matched = records.Count(x=>x.ExperimentalV2Id.HasValue),
            ExperimentalV2Gained = records.Count(x=>!x.ExperimentalId.HasValue && x.ExperimentalV2Id.HasValue),
            ExperimentalV2GainedNonIdentity = records.Count(x=>!x.ExperimentalId.HasValue && x.ExperimentalV2Id.HasValue && !x.ExperimentalV2IdentityOnly),
            ExperimentalV2Lost = records.Count(x=>x.ExperimentalId.HasValue && !x.ExperimentalV2Id.HasValue),
            ExperimentalV2ChangedMaterial = records.Count(x=>x.ExperimentalId.HasValue && x.ExperimentalV2Id.HasValue && x.ExperimentalId != x.ExperimentalV2Id),
            ExperimentalV2Coverage = Rate(records.Count(x=>x.ExperimentalV2Id.HasValue)),
            Accuracy = (decimal?)null, QuantityPublicationRate = (decimal?)null, Rows = records });
        Console.WriteLine($"Parsed rows: {count}; baseline matched: {aCount}; candidate matched: {bCount}; gained identity-only: {gainedIdentity}; failed/empty files: {files.Count(x => x.Status != "Parsed")}.");
        if (files.Any(x => x.Status != "Parsed")) Environment.ExitCode = 2;
    }

    public static void Check()
    {
        DictionaryMaterial[] catalog = [new("鋼筋", 51, 10, true), new("混凝土", 52, 11, true)];
        DictionaryMaterial[] terms = [new("鋼筋 | SD420", 51, 10, true)];
        var a = new FrozenA00d062Dictionary(terms, catalog);
        var b = new SafeMaterialDictionary(terms, catalog);
        bool Units(string? unit, int id) => (unit,id) is ("kg",10) or ("m3",11);
        if (a.Decide("鋼筋 SD420 D25", null, "kg", 10, Units).Match is not null ||
            b.Decide("鋼筋 SD420 D25", null, "kg", 10, Units).Match?.Keyword != "IDENTITY:鋼筋" ||
            a.Decide("鋼筋","SD420","kg",10,Units) != b.Decide("鋼筋","SD420","kg",10,Units) ||
            a.Decide("鋼筋 SD420 D25",null,"m3",10,Units).Match is not null ||
            b.Decide("鋼筋 SD420 D25",null,"m3",10,Units).Match is not null)
            throw new InvalidOperationException("Frozen baseline comparison contract failed.");
        if (CheckAmount(2.5m,11m,28m)!=(true,true) ||
            CheckAmount(2.5m,11m,29m)!=(true,false) ||
            CheckAmount(null,11m,28m)!=(false,false) ||
            CheckAmount(0m,11m,28m)!=(false,false))
            throw new InvalidOperationException("amount evidence contract failed");
        Console.WriteLine("PASS: amount evidence is separate from mapping accuracy");
        var priced=new QuantityObservation("Priced",2,"1","Generic material","Spec","kg",2,10,20);
        var unpriced=priced with {Sheet="Quantity",Row=5,Price=null,Amount=null};
        var linked=QuantityEvidence([priced,unpriced]);
        if(linked.Count!=1 || linked[("Priced",2)].Row!=5 ||
            QuantityEvidence([priced,unpriced with {Sheet="Priced"}]).Count!=0 ||
            QuantityEvidence([priced,unpriced with {Qty=3}]).Count!=0 ||
            QuantityEvidence([priced,unpriced with {Name="Different"}]).Count!=0 ||
            QuantityEvidence([priced,unpriced with {Spec="Different"}]).Count!=0 ||
            QuantityEvidence([priced,unpriced with {Code="2"}]).Count!=0 ||
            QuantityEvidence([priced,unpriced with {Unit="m"}]).Count!=0 ||
            QuantityEvidence([priced,unpriced with {Price=0}]).Count!=0 ||
            QuantityEvidence([priced,unpriced,unpriced with {Sheet="Third"}]).Count!=0 ||
            QuantityEvidence([priced with {Amount=21},unpriced]).Count!=0)
            throw new InvalidOperationException("cross-sheet quantity evidence guard failed");
        Console.WriteLine("PASS: unique cross-sheet quantity evidence, no publication or automatic worksheet selection");
        Console.WriteLine("PASS: frozen a00d062 versus current candidate comparison contract");
    }
}
