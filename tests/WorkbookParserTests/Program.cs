using ClosedXML.Excel;
using 崴正.Services;

if (args is ["--d204",var chargeFixture])
{
    D204Parity.Run(chargeFixture);
    return;
}

if (args is ["--d203"])
{
    D203Review.Run();
    return;
}

if (args is ["--d202",var fixturePath])
{
    D202Replay.Run(fixturePath);
    return;
}

if (args is ["--d200"])
{
    Environment.ExitCode=ScopeAuditD200.Run();
    return;
}

if (args is ["--d199"])
{
    Environment.ExitCode=UploadParity.Run();
    return;
}

if (args is ["--d196"])
{
    using var book = new XLWorkbook();
    var sheet = book.Worksheets.Add("明細");
    string[] d196Headers = { "項次", "工項名稱", "單位", "數量", "單價", "複價", "備註" };
    for (int i=0;i<d196Headers.Length;i++) sheet.Cell(1,i+1).Value=d196Headers[i];
    string[] notes = { "一般", "含運費，詳總表", "數量合計含地下室", "測試股份有限公司", "分區小計見附件", "工程名稱另附", "總計含稅", "一般" };
    for (int i=0;i<notes.Length;i++)
    {
        int r=i+2;
        sheet.Cell(r,1).Value=i+1;
        sheet.Cell(r,2).Value=i==7 ? "小計" : "測試材料";
        sheet.Cell(r,3).Value=i==6 ? "式" : "M3";
        sheet.Cell(r,4).Value=r;
        sheet.Cell(r,5).Value=10;
        sheet.Cell(r,6).Value=r*10;
        sheet.Cell(r,7).Value=notes[i];
    }
    using var bytes=new MemoryStream();
    book.SaveAs(bytes);
    int errors=0;
    foreach(var manualMode in new[]{false,true})
    {
        var choice=new TenderColumnSelection { SheetName=sheet.Name, HeaderRow=1, CodeColumn=1, NameColumn=2,
            UnitColumn=3, QuantityColumn=4, PriceColumn=5, AmountColumn=6, NoteColumn=7 };
        var rows=new TenderExcelParser().Parse(new MemoryStream(bytes.ToArray()),"synthetic.xlsx",
            new[]{sheet.Name},columnSelections:manualMode ? new[]{choice}:null);
        Console.WriteLine($"D196 manual={manualMode}, rows={string.Join(",",rows.Select(x=>x.RowNumber))}");
        for(int r=2;r<=8;r++)
            if(rows.Count(x=>x.RowNumber==r && x.Qty==r && x.UnitPrice==10 && x.Amount==r*10 && x.ExplicitNote==notes[r-2])!=1) errors++;
        if(rows.Count!=7 || rows.Any(x=>x.RowNumber==9)) errors++;
    }
    if(errors>0) throw new Exception($"D196 failures={errors}");
    return;
}

if (args is ["--d114-draft-replay", var projectIdText])
{
    DraftLocationReplay.Run(int.Parse(projectIdText));
    return;
}
if (args is ["--frozen-identity-replay", var frozenInput, var frozenOutput])
{
    FrozenIdentityReplay.Run(frozenInput, frozenOutput);
    return;
}
if (args is ["--frozen-identity-contract"])
{
    FrozenIdentityReplay.Check();
    return;
}

if (args is ["--experimental-identity-contract"])
{
    ExperimentalIdentityChecks.Run();
    return;
}

if (args is ["--all-unit-postgres", var massMigration, var allUnitsMigration])
{
    MetricUnitPostgresChecks.Run(massMigration, allUnitsMigration);
    return;
}

if (args is ["--metric-unit-postgres", var migrationPath])
{
    MetricUnitPostgresChecks.Run(migrationPath);
    return;
}

if (args is ["--real-workbook-inventory", var directory, var inventoryOutput])
{
    RealWorkbookReplay.Inventory(directory, inventoryOutput);
    return;
}
if (args is ["--real-workbook-replay", var manifestPath, var replayOutput])
{
    RealWorkbookReplay.Run(manifestPath, replayOutput);
    return;
}

if (args is ["--range-boundary-postgres"])
{
    await RangeBoundaryChecks.RunAsync();
    return;
}

if (args is ["--core-acceptance"])
{
    await CoreAcceptance.RunAsync();
    return;
}

if (args is ["--material-replay", var input, var output])
{
    MaterialDictionaryChecks.Replay(input, output);
    return;
}
if (args is ["--material-postgres"])
{
    await MaterialDictionaryPostgres.RunAsync();
    return;
}

if (args.Length == 1 && args[0] == "--mapping-review-fixture") { MappingReviewFixture.Create(); return; }

if (args.Length == 2 && args[0] == "--candidate-fixture")
{
    using var fixture = new XLWorkbook();
    foreach (var sheet in new[]{"A","B"})
    {
        var ws = fixture.Worksheets.Add(sheet);
        string[] h = {"項次","工項名稱","規格","單位","數量","單價","複價","工程大項","備註"};
        for(int i=0;i<h.Length;i++) ws.Cell(1,i+1).Value=h[i];
        void Row(int row,string name,string unit,decimal qty,string note)
        {
            ws.Cell(row,1).Value=(row-1).ToString();
            ws.Cell(row,2).Value=name; ws.Cell(row,4).Value=unit; ws.Cell(row,5).Value=qty;
            ws.Cell(row,6).Value=50; ws.Cell(row,7).Value=qty*50;
            ws.Cell(row,8).Value="結構體工程"; ws.Cell(row,9).Value=note;
        }
        Row(2,"鋼筋材料費",sheet=="A"?"T":"KG",sheet=="A"?2:2000,"");
        if(sheet=="A") Row(3,"預拌混凝土","M3",3,"不含材料");
    }
    fixture.SaveAs(args[1]);
    return;
}

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception("FAIL: " + message);
    Console.WriteLine("PASS: " + message);
}

// Generic, invented fixtures only; no company workbook content.
using (var generic = new XLWorkbook())
{
    var ws = generic.Worksheets.Add("自訂總表明細");
    string[] h = { "項次", "名稱‧規格", "單位", "數量", "崴正數量", "單價", "複價(元)" };
    for (int i = 0; i < h.Length; i++) ws.Cell(1, i + 1).Value = h[i];
    for (int row = 2; row <= 3; row++)
    {
        ws.Cell(row, 1).Value = row - 1;
        ws.Cell(row, 2).Value = "測試材料";
        ws.Cell(row, 3).Value = "M3";
        ws.Cell(row, 4).Value = 10;
        ws.Cell(row, 5).Value = 12;
        ws.Cell(row, 6).Value = 20;
        ws.Cell(row, 7).FormulaA1 = row == 2 ? "E2*F2" : "D3*F3";
    }
    using var stream = new MemoryStream();
    generic.SaveAs(stream, new SaveOptions { EvaluateFormulasBeforeSaving = true });
    var parsed = new TenderExcelParser().Parse(new MemoryStream(stream.ToArray()), "generic.xlsx", new[] { ws.Name });
    Check(parsed.Count == 2 && parsed[0].Qty == 12m && parsed[1].Qty == 10m,
        "選定工作表不受名稱限制，逐列唯一複價公式決定數量欄");
    // Missing formula cache remains a hard rejection, even with an otherwise unambiguous formula.
    using var missingCache = new MemoryStream();
    generic.SaveAs(missingCache, new SaveOptions { EvaluateFormulasBeforeSaving = false });
    using var cacheBytes = new MemoryStream();
    cacheBytes.Write(missingCache.ToArray());
    cacheBytes.Position = 0;
    using (var zip = new System.IO.Compression.ZipArchive(cacheBytes, System.IO.Compression.ZipArchiveMode.Update, true))
    {
        var entry = zip.GetEntry("xl/worksheets/sheet1.xml")!;
        System.Xml.Linq.XDocument xml;
        using (var cacheInput = entry.Open()) xml = System.Xml.Linq.XDocument.Load(cacheInput);
        var ns = xml.Root!.Name.Namespace;
        var cell = xml.Descendants(ns + "c").Single(x => (string?)x.Attribute("r") == "G2");
        foreach (var valueElement in cell.Elements(ns + "v").ToList()) valueElement.Remove();
        entry.Delete();
        var replacement = zip.CreateEntry("xl/worksheets/sheet1.xml");
        using var cacheOutput = replacement.Open();
        xml.Save(cacheOutput);
    }
    bool missingRejected = false;
    try { new TenderExcelParser().Parse(new MemoryStream(cacheBytes.ToArray()), "missing-cache.xlsx", new[] { ws.Name }); }
    catch (InvalidDataException ex) { missingRejected = ex.Message.Contains("G2") && ex.Message.Contains("公式缺少數值結果"); }
    Check(missingRejected, "missing formula cache remains rejected at source cell");
    ws.Cell(2, 7).Value = 240;
    using var ambiguous = new MemoryStream();
    generic.SaveAs(ambiguous, new SaveOptions { EvaluateFormulasBeforeSaving = true });
    bool refused = false;
    try { new TenderExcelParser().Parse(new MemoryStream(ambiguous.ToArray()), "generic.xlsx", new[] { ws.Name }); }
    catch (InvalidDataException) { refused = true; }
    Check(refused, "多量價欄無唯一公式不得默認第一欄或最後一欄");
    var manual = new TenderColumnSelection { SheetName=ws.Name, HeaderRow=1, CodeColumn=1,
        NameColumn=2, UnitColumn=3, QuantityColumn=5, PriceColumn=6, AmountColumn=7 };
    var reviewed = new TenderExcelParser().Parse(new MemoryStream(ambiguous.ToArray()), "generic.xlsx",
        new[] { ws.Name }, columnSelections: new[] { manual });
    Check(reviewed.Count == 2 && reviewed.All(x => x.Qty == 12m),
        "人工明確指定數量欄後使用相同欄位，不依公式自動改選");
    manual.UnitColumn = manual.QuantityColumn;
    bool invalid = false;
    try { new TenderExcelParser().Parse(new MemoryStream(ambiguous.ToArray()), "generic.xlsx",
        new[] { ws.Name }, columnSelections: new[] { manual }); }
    catch (InvalidDataException) { invalid = true; }
    Check(invalid, "人工欄位重複必須拒絕");
}

// Legacy workbook header variant observed in real inventory; invented fixture only.
{
    using var legacyHeaderBook = new XLWorkbook();
    var sheet = legacyHeaderBook.Worksheets.Add("LegacyHeader");
    string[] legacyHeaders = { "項目", "名稱.規格", "單位", "崴正數量", "單價", "複價" };
    for (int i = 0; i < legacyHeaders.Length; i++) sheet.Cell(1,i+1).Value=legacyHeaders[i];
    sheet.Cell(2,1).Value=1;
    sheet.Cell(2,2).Value="測試工項";
    sheet.Cell(2,3).Value="kg";
    sheet.Cell(2,4).Value=3;
    sheet.Cell(2,5).Value=11;
    sheet.Cell(2,6).Value=33;
    using var legacyStream=new MemoryStream();
    legacyHeaderBook.SaveAs(legacyStream);
    var legacyRows=new TenderExcelParser().Parse(new MemoryStream(legacyStream.ToArray()),"legacy-converted.xlsx",new[]{sheet.Name});
    Check(legacyRows.Count==1 && legacyRows[0].ItemName=="測試工項" &&
        legacyRows[0].Qty==3m && legacyRows[0].UnitPrice==11m && legacyRows[0].Amount==33m,
        "legacy period-separated name/spec header preserves quantity price amount");
}

// Generic fixtures for alternate but structurally unique multiplication expressions.
{
    (int Count, decimal? First, decimal? Second) ParseFormulaFixture(string firstFormula="ROUND(+E2*F2,0)", bool addSecondQuote=false)
    {
        using var formulaWorkbook = new XLWorkbook();
        var ws = formulaWorkbook.Worksheets.Add("Formula");
        string[] formulaHeaders = { "項次", "工項名稱", "單位", "數量", "最終數量", "單價", "複價" };
        for (int i = 0; i < formulaHeaders.Length; i++) ws.Cell(1, i+1).Value = formulaHeaders[i];
        for (int r = 2; r <= 3; r++)
        {
            ws.Cell(r,1).Value=r-1; ws.Cell(r,2).Value="Fixture"; ws.Cell(r,3).Value="kg";
            ws.Cell(r,4).Value=4; ws.Cell(r,5).Value=7; ws.Cell(r,6).Value=11;
        }
        ws.Cell(2,7).FormulaA1=firstFormula;
        ws.Cell(3,7).FormulaA1="SUM(D3*F3)";
        if (addSecondQuote)
        {
            ws.Cell(1,8).Value="複價";
            ws.Cell(2,8).FormulaA1="SUM(D2*F2)";
        }
        using var stream = new MemoryStream();
        formulaWorkbook.SaveAs(stream, new SaveOptions { EvaluateFormulasBeforeSaving = true });
        var parsed = new TenderExcelParser().Parse(new MemoryStream(stream.ToArray()),"formula.xlsx",new[]{ws.Name});
        return (parsed.Count,parsed.FirstOrDefault()?.Qty,parsed.Skip(1).FirstOrDefault()?.Qty);
    }
    var rows=ParseFormulaFixture();
    Check(rows.Count==2 && rows.First==7m && rows.Second==4m,
        "unique ROUND with unary plus and single-expression SUM select referenced columns");
    foreach(var unsafeFormula in new[]{"SUM(D2*F2,E2*F2)","ROUND(E2*F2+1,0)","D2*F2+E2*F2","SUM(E2*F2,0)"})
    {
        bool formulaRejected=false;
        try { ParseFormulaFixture(unsafeFormula); } catch(InvalidDataException) { formulaRejected=true; }
        Check(formulaRejected,"ambiguous or modified formula remains rejected: "+unsafeFormula);
    }
    bool multiple=false;
    try { ParseFormulaFixture(addSecondQuote:true); } catch(InvalidDataException) { multiple=true; }
    Check(multiple,"multiple valid multiplication references do not authorize selecting a quotation");
}

// Combined-column parsing: auto detection may expose the same text as both fields;
// manual selection can leave Spec empty. Neither path invents a specification.
using (var combinedWorkbook = new XLWorkbook())
{
    var ws = combinedWorkbook.Worksheets.Add("合欄測試");
    string[] h = { "項次", "名稱及規格", "單位", "數量", "單價", "複價" };
    for (int i = 0; i < h.Length; i++) ws.Cell(1, i+1).Value = h[i];
    ws.Cell(2,1).Value = 1;
    ws.Cell(2,2).Value = "鋼筋 SD420 D25";
    ws.Cell(2,3).Value = "kg";
    ws.Cell(2,4).Value = 10;
    ws.Cell(2,5).Value = 20;
    ws.Cell(2,6).Value = 200;
    using var stream = new MemoryStream();
    combinedWorkbook.SaveAs(stream);
    var matcher = new SafeMaterialDictionary([], [new DictionaryMaterial("鋼筋", 51, 10, true)]);
    bool Unit(string? unit, int id) => unit == "kg" && id == 10;
    var selection = new TenderColumnSelection { SheetName=ws.Name, HeaderRow=1, CodeColumn=1,
        NameColumn=2, UnitColumn=3, QuantityColumn=4, PriceColumn=5, AmountColumn=6 };
    foreach (var manual in new[] { false, true })
    {
        var rows = new TenderExcelParser().Parse(new MemoryStream(stream.ToArray()), "combined-fixture.xlsx",
            new[] { ws.Name }, columnSelections: manual ? new[] { selection } : null);
        Check(rows.Count == 1 && rows[0].Qty == 10m && rows[0].UnitPrice == 20m,
            "combined field preserves source quantity and unit price");
        var row = rows[0];
        var decision = matcher.Decide(row.ItemName, row.Spec, row.Unit, row.Qty, Unit);
        Check(decision.Match?.MaterialId == 51 && SafeMaterialDictionary.IsIdentityOnly(decision.Match?.Keyword)
            && decision.Code == "QUANTITY_REVIEW_REQUIRED" && SafeMaterialDictionary.QualifiedKeyword(row.ItemName,row.Spec) is null,
            "combined workbook maps core identity without fabricating a qualified alias");
    }
}

MaterialDictionaryChecks.Run();
RealWorkbookReplay.Check();

using var wb = new XLWorkbook();
var work = wb.Worksheets.Add("建築工程-預算單");
string[] headers = { "項次", "工作項目", "單位", "自估數量", "自估單價", "自估複價", "廠商單價", "詢價單價", "比價單價" };
for (int i = 0; i < headers.Length; i++) work.Cell(1, i + 1).Value = headers[i];
work.Cell(2, 1).Value = "1";
work.Cell(2, 2).Value = "3000 PSI 預拌混凝土";
work.Cell(2, 3).Value = "M3";
work.Cell(2, 4).Value = 214;
work.Cell(2, 5).Value = 2350;
work.Cell(2, 6).Value = 502900;
work.Cell(2, 7).Value = 2100;
work.Cell(2, 8).Value = 2100;
work.Cell(2, 9).Value = 250;
// 未填工程量時，不可再使用供應商數字補上。
work.Cell(4, 1).Value = "2.01";
work.Cell(4, 2).Value = "編號含小數點的預拌混凝土";
work.Cell(4, 3).Value = "M3";
work.Cell(4, 4).Value = 214;
work.Cell(4, 5).Value = 2350;
work.Cell(4, 6).Value = 502900;
work.Cell(3, 1).Value = "2";
work.Cell(3, 2).Value = "待確認價款工項";
work.Cell(3, 3).Value = "M3";
work.Cell(3, 5).Value = 1500;
work.Cell(3, 7).Value = 9999;
var quote = wb.Worksheets.Add("比較表");
for (int i = 0; i < headers.Length; i++) quote.Cell(1, i + 1).Value = headers[i];
quote.Cell(2, 1).Value = "1";
quote.Cell(2, 2).Value = "比較表報價";
quote.Cell(2, 3).Value = "式";
quote.Cell(2, 4).Value = 1;
quote.Cell(2, 5).Value = 999;
quote.Cell(2, 6).Value = 999;
wb.Worksheets.Add("估價總表").Cell(1,1).Value = "總計";

using var file = new MemoryStream();
wb.SaveAs(file);
byte[] content = file.ToArray();
var parser = new TenderExcelParser();

bool blocked = false;
try
{
    parser.Parse(new MemoryStream(content), "test.xlsx");
}
catch (InvalidDataException) { blocked = true; }
Check(blocked, "多工作表且未選取時必須拒絕匯入");

var names = parser.GetSheetNames(new MemoryStream(content), "test.xlsx");
Check(names.Count == 3, "預覽保留全部工作表供確認");
var selected = parser.Parse(new MemoryStream(content), "test.xlsx", new[] { "建築工程-預算單" });
Check(selected.Count == 3, "只解析選定工作表的有效工程明細，含小數點項次");
Check(selected.Any(x => x.ItemCode == "2.01" && x.Qty == 214m && x.Amount == 502900m),
    "2.01 等小數點項次若有數量與價格，必須保留為工項而非細分類標題");
// 擬真標單常用右側「工種分類」逐列標示工程大項，不能忽略該欄。
var classifiedSheet = wb.Worksheets.Add("分類欄測試");
string[] classifiedHeaders = { "項次", "工項名稱", "規格／說明", "單位", "數量", "單價", "複價", "工種分類" };
for (int i = 0; i < classifiedHeaders.Length; i++) classifiedSheet.Cell(1, i + 1).Value = classifiedHeaders[i];
classifiedSheet.Cell(2, 1).Value = "2.01";
classifiedSheet.Cell(2, 2).Value = "預拌混凝土";
classifiedSheet.Cell(2, 4).Value = "M3";
classifiedSheet.Cell(2, 5).Value = 214;
classifiedSheet.Cell(2, 6).Value = 2350;
classifiedSheet.Cell(2, 7).Value = 502900;
classifiedSheet.Cell(2, 8).Value = "結構體工程";
using var classifiedStream = new MemoryStream();
wb.SaveAs(classifiedStream);
var classifiedRows = parser.Parse(new MemoryStream(classifiedStream.ToArray()), "test.xlsx", new[] { "分類欄測試" });
Check(classifiedRows.Count == 1 && classifiedRows[0].Category1 == "結構體工程",
    "逐列工種分類可正確成為工程大項，不再全部變成未分類");
Check(selected[0].Qty == 214, "混凝土數量應為214，不應取到廠商比較欄");
Check(selected[0].UnitPrice == 2350, "混凝土單價應為2350");
Check(selected[0].Amount == 502900, "混凝土複價應為502900");
Check(selected[0].SheetName == "建築工程-預算單" && selected[0].RowNumber == 2,
    "保留工作表與來源列號");
Check(selected[1].Qty == null && selected[1].UnitPrice == 1500,
    "數量空白必須保留空白，禁止從其他報價欄猜數量");

bool rejected = false;
try { parser.Parse(new MemoryStream(content), "test.xlsx", new[] { "不存在的工作表" }); }
catch (InvalidDataException) { rejected = true; }
Check(rejected, "無效工作表選擇必須拒絕");
// 唯讀候選量檢查：與實際歷史發布或相似案件偵錯完全隔離。
var inspection = TenderImportInspectionService.Build(new[]
{
    new 崴正.Models.TenderImportRowDto {
        SheetName = "建築工程-預算單", RowNumber = 70,
        Category1 = "結構體工程", ItemName = "SD280 鋼筋",
        Unit = "T", Qty = 501m
    },
    new 崴正.Models.TenderImportRowDto {
        SheetName = "建築工程-預算單", RowNumber = 71,
        Category1 = "結構體工程", ItemName = "鋼筋續接器",
        Unit = "個", Qty = 120m
    },
    new 崴正.Models.TenderImportRowDto {
        SheetName = "建築工程-預算單", RowNumber = 72,
        Category1 = "結構體工程", ItemName = "預拌混凝土 2000 PSI",
        Unit = "M3", Qty = 214m, UnitPrice = null
    },
    new 崴正.Models.TenderImportRowDto {
        SheetName = "建築工程-預算單", RowNumber = 73,
        Category1 = "結構體工程", ItemName = "預拌混凝土 3000 PSI",
        Unit = "坪", Qty = 9m
    },
    new 崴正.Models.TenderImportRowDto {
        SheetName = "建築工程-預算單", RowNumber = 74,
        Category1 = "結構體工程", ItemName = "SD420W 鋼筋",
        Unit = "T", Qty = null
    }
});
Check(inspection.TotalRows == 5, "預匯入保留來源五筆候選明細");
Check(inspection.Rows[0].RowNumber == 70, "預匯入保留 Excel 原始列號");
Check(inspection.QuantitySummaries.Single(x => x.CandidateType == "Rebar").CandidateQuantity == 501000m,
    "預匯入鋼筋噸數安全轉換為 kg");
Check(inspection.Rows[1].CandidateType == "Excluded" && inspection.Rows[1].StandardQuantity == null,
    "鋼筋續接器不得計入鋼筋重量");
Check(inspection.QuantitySummaries.Single(x => x.CandidateType == "Concrete").CandidateQuantity == 214m,
    "混凝土以 m³ 計，無單價不妨礙純數量預檢");
Check(inspection.Rows[3].StandardQuantity == null && inspection.Rows[3].Warnings.Length > 0,
    "未知混凝土單位不得自動轉換");
Check(inspection.Rows[4].StandardQuantity == null && inspection.Rows[4].Warnings.Length > 0,
    "空白鋼筋數量不允許推測填入");
Check(inspection.Notice.Contains("尚未驗證決標真實性"),
    "預匯入明示候選合計不等於異常判定或歷史基準");

Check(TenderImportInspectionService.ClassifyQuantityCandidate("鋼筋加工組立", "SD420W") == "Excluded",
    "鋼筋加工組立不可混入材料重量");
Check(TenderImportInspectionService.ClassifyQuantityCandidate("鋼筋綁紮工資", "") == "Excluded",
    "鋼筋綁紮工資不可混入材料重量");
Check(TenderImportInspectionService.ClassifyQuantityCandidate("預拌混凝土澆置人工", "") == "Excluded",
    "混凝土澆置人工不可混入混凝土體積");
Check(TenderImportInspectionService.ClassifyQuantityCandidate("混凝土試體試驗", "") == "Excluded",
    "混凝土試驗不可造成正式數量組換算失敗");
Check(TenderImportInspectionService.ClassifyQuantityCandidate("鋼筋材料", "SD420W") == "Rebar",
    "鋼筋材料應保留");
Check(TenderImportInspectionService.ClassifyQuantityCandidate("預拌混凝土", "3500 psi") == "Concrete",
    "預拌混凝土材料應保留");

// 永久防回歸：UI 標單的材料/勞務複合工項數量不得自動混入材料量。
// 預檢與正式 Quantity 前處理共用 ClassifyQuantityCandidate，分類需要人工審核。
var uiSmokeRows = new (string Name, string Spec, string Unit, decimal Qty, decimal Price, string Major)[]
{
    ("SD420W D19 鋼筋加工及組立", "D19", "kg", 42000m, 39m, "結構體工程"),
    ("SD420W D22 鋼筋加工及組立", "D22", "kg", 32000m, 40m, "結構體工程"),
    ("基礎鋼筋綁紮材料及工資", "D16", "kg", 18000m, 42m, "結構體工程"),
    ("柱梁主筋鋼筋施工", "D25", "kg", 38000m, 43m, "結構體工程"),
    ("預拌混凝土澆置", "280kgf/cm2", "m3", 1800m, 2600m, "結構體工程"),
    ("樓板混凝土泵送與搗實", "350kgf/cm2", "m3", 1450m, 2850m, "結構體工程"),
    ("基礎底版預拌混凝土", "280kgf/cm2", "m3", 1150m, 2750m, "結構體工程"),
    ("柱梁牆預拌混凝土", "350kgf/cm2", "m3", 1050m, 2900m, "結構體工程"),
    ("普通模板組立與拆除", "柱梁版", "m2", 10500m, 620m, "結構體工程"),
    ("樓板支撐系統租賃", "含安裝", "m2", 5400m, 450m, "結構體工程"),
    ("H型鋼構梁柱製作及吊裝", "H-300", "kg", 105000m, 91m, "鋼骨鋼構工程"),
    ("鋼骨接合板及現場組立", "SRC", "kg", 38000m, 98m, "鋼骨鋼構工程"),
    ("基礎土方開挖及外運", "一般土", "m3", 4300m, 320m, "土方及基礎工程"),
    ("地下室擋土支撐組立", "臨時支撐", "式", 2m, 175000m, "土方及基礎工程"),
    ("地下室防水塗膜施作", "PU", "m2", 2800m, 610m, "防水工程"),
};
var smokeInspection = TenderImportInspectionService.Build(
    uiSmokeRows.Select((line, index) => new 崴正.Models.TenderImportRowDto {
        SheetName = index < 12 ? "結構體明細" : "基礎及地下工程",
        RowNumber = 5 + index, Category1 = line.Major, ItemName = line.Name,
        Spec = line.Spec, Unit = line.Unit, Qty = line.Qty, UnitPrice = line.Price,
        Amount = line.Qty * line.Price
    }).ToArray());
Check(smokeInspection.TotalRows == 15 &&
    smokeInspection.Rows.Count(x => x.Warnings.Contains("疑似輔助工項，未納入鋼筋／混凝土候選用量")) == 4,
    "15 筆 UI 測試明細須正確保留四條複合工項排除提示");
Check(smokeInspection.Rows.Where(x => x.ItemName == "基礎底版預拌混凝土" || x.ItemName == "普通模板組立與拆除")
    .All(x => x.Warnings.Contains("標準工項施工範圍有歧義，請確認工程大項。")) &&
    smokeInspection.WarningRows == 6,
    "工程大項歧義警示與數量排除警示分開計數，共六列警示");
Check(smokeInspection.Rows.Count(x => x.CandidateType == "Excluded") == 4,
    "四筆鋼筋/混凝土複合工項不得混入材料候選數量");
Check(smokeInspection.QuantitySummaries.Single(x => x.CandidateType == "Rebar")
    .CandidateQuantity == 38000m,
    "UI smoke 鋼筋候選量 38,000 kg，非原始全部 130,000 kg");
Check(smokeInspection.QuantitySummaries.Single(x => x.CandidateType == "Concrete")
    .CandidateQuantity == 3650m,
    "UI smoke 混凝土候選量 3,650 m3，非原始全部 5,450 m3");
Check(uiSmokeRows.Where(x => x.Major == "結構體工程")
    .Sum(x => x.Qty * x.Price) == 29268000m,
    "結構體大項價格仍計入複合工項，合計 29,268,000，不受數量排除影響");
Check(smokeInspection.Rows.Where(x => x.CandidateType == "Excluded")
    .All(x => x.Warnings.Contains("疑似輔助工項，未納入鋼筋／混凝土候選用量")),
    "每筆排除的材料相關工項需保留理由供人工覆核");

// Conditional material patterns are specification calculations, not an
// extension of the historical anomaly scope or a generic engineering rate.
var curing = SpecificationQuantityService.Calculate(new 崴正.Models.MaterialSpecificationEstimateRequest {
    ProfileKey = "antisol-e", WorkAreaM2 = 1000m
});
Check(curing.LowerQuantity == 150m && curing.UpperQuantity == 200m && curing.Unit == "kg",
    "指定養護劑須依實際施工面積與kg/m2計算，不使用總樓地板面積");
var woodRelease = SpecificationQuantityService.Calculate(new 崴正.Models.MaterialSpecificationEstimateRequest {
    ProfileKey = "separol-wood", WorkAreaM2 = 273m
});
Check(woodRelease.LowerQuantity == 13m && woodRelease.UpperQuantity == 21m && woodRelease.Unit == "L",
    "覆蓋率m2/L必須反向除算上下界，不能當L/m2相乘");
var metalRelease = SpecificationQuantityService.Calculate(new 崴正.Models.MaterialSpecificationEstimateRequest {
    ProfileKey = "separol-metal-plastic", WorkAreaM2 = 1134m, ObservedQuantity = 100m
});
Check(metalRelease.LowerQuantity == 27m && metalRelease.UpperQuantity == 42m,
    "金屬塑膠模板使用獨立產品條件，不混用木模板覆蓋率");
Check(!metalRelease.FormalAnomalyEnabled && metalRelease.ReviewStatus == "ManualReviewRequired" &&
    curing.RangeKind == "ManufacturerTheoreticalRange" && !curing.FormalAnomalyEnabled,
    "超出產品理論範圍僅要求人工核對，不偽裝成歷史P15P85或正式異常紅燈");
foreach (var badRequest in new[] {
    new 崴正.Models.MaterialSpecificationEstimateRequest { ProfileKey = "unknown", WorkAreaM2 = 100m },
    new 崴正.Models.MaterialSpecificationEstimateRequest { ProfileKey = "antisol-e", WorkAreaM2 = 0m },
    new 崴正.Models.MaterialSpecificationEstimateRequest { ProfileKey = "antisol-e", WorkAreaM2 = 100m, ObservedQuantity = -1m }
}) {
    bool refused = false;
    try { SpecificationQuantityService.Calculate(badRequest); }
    catch (ArgumentException) { refused = true; }
    Check(refused, "未知產品、無效面積及負用量必須拒絕，不猜預設規格");
}
var materialEvidence = new[] { new 崴正.Models.MaterialCapabilityMaterial(1, "養護劑", "kg") };
var historicalEvidence = Enumerable.Range(1, 100)
    .Select(i => new 崴正.Models.MaterialCapabilityHistory(1, i, "SRC", "SYNTHETIC:sample"))
    .ToArray();
var candidateCapability = MaterialCapabilityService.Evaluate(
    MaterialCapabilityService.Definitions.Single(x => x.Key == "curing-compound"), materialEvidence,
    new[] { new 崴正.Models.MaterialCapabilityMapping(1, "混凝土養護劑", "結構體工程", "kg") }, historicalEvidence, 5);
Check(candidateCapability.HistoricalProjectCount == 100 && !candidateCapability.FormalAnomalyEnabled &&
    candidateCapability.SpecificationEstimateAvailable && candidateCapability.MissingEngineeringConditions.Length > 0,
    "即使100個歷史案且有材料對應，缺工程口徑的新增工項仍不得自動升格正式判異常");
var duplicateHistory = Enumerable.Range(1, 30)
    .Select(_ => new 崴正.Models.MaterialCapabilityHistory(2, 1, "SRC", "SYNTHETIC:same-project")).ToArray();
var duplicateCapability = MaterialCapabilityService.Evaluate(
    MaterialCapabilityService.Definitions.Single(x => x.Key == "rebar"),
    new[] { new 崴正.Models.MaterialCapabilityMaterial(2, "鋼筋", "kg") },
    new[] { new 崴正.Models.MaterialCapabilityMapping(2, "鋼筋", "結構體工程", "kg") }, duplicateHistory, 5);
Check(duplicateCapability.HistoricalProjectCount == 1 && !duplicateCapability.FormalAnomalyEnabled,
    "30筆交易仍只能計為1個獨立歷史建案，不得補足最低5案");
var wrongUnit = MaterialCapabilityService.Evaluate(
    MaterialCapabilityService.Definitions.Single(x => x.Key == "release-agent"),
    new[] { new 崴正.Models.MaterialCapabilityMaterial(3, "脫模劑", "kg") }, [], [], 5);
Check(wrongUnit.IncompatibleUnitMaterialCount == 1 && wrongUnit.HistoricalProjectCount == 0,
    "缺密度時不可將公斤換算公升作為脫模劑歷史基準");
Check(!TwoAScopePolicy.IsQuantityDetectionCategory("混凝土養護劑") &&
    !TwoAScopePolicy.IsQuantityDetectionCategory("模板脫模劑"),
    "規格試算不會偷偷放寬既有正式異常偵錯範圍");

BulkMaterialTests.Run();
if (args.Length == 2 && args[0] == "--bulk-snapshot") BulkMaterialTests.ReplaySnapshot(args[1]);
if (args.Length == 3 && args[0] == "--factory-workbook") FactoryWorkbookTests.Run(args[1], args[2]);
Console.WriteLine("WorkbookParserTests: all checks passed.");


static class UploadParity
{
    public static int Run()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var analysis = typeof(AnalysisCaseService).GetMethod("ParseUpload", flags)!;
        var final = typeof(FinalBidImportService).GetMethod("ParseFinalUpload", flags)!;
        foreach (string layout in new[]{"single","dual","formula"})
        foreach (bool priced in new[] {true,false})
        {
            bool dual=layout!="single";
            if(layout=="formula" && !priced) continue;
            using var book = new XLWorkbook();
            string[] names = {"甲區明細","乙區明細"};
            string[] titles = {"項次","工項名稱","單位","數量","單價","複價","備註"};
            string[] items = {"鋼筋材料SD420","鋼筋加工工資","鋼筋材料SD420W","預拌混凝土","小計"};
            string[] units = {"KG","KG","KG","M3","式"};
            string[] notes = {"詳總表","純工","連工帶料","總計含稅","一般"};
            int[] quantities = {1200,1200,800,32,9999};
            for (int s=0;s<2;s++)
            {
                var sheet=book.Worksheets.Add(names[s]);
                for (int j=0;j<titles.Length;j++) sheet.Cell(1,j+1).Value=titles[j];
                if (dual)
                {
                    sheet.Cell(1,4).Value="原數量";
                    sheet.Cell(1,8).Value="決標數量";
                }
                for (int j=0;j<items.Length;j++)
                {
                    int r=j+2, qty=quantities[j]*(s+1);
                    sheet.Cell(r,1).Value=j+1;
                    sheet.Cell(r,2).Value=items[j];
                    sheet.Cell(r,3).Value=units[j];
                    sheet.Cell(r,4).Value=dual ? qty+100 : qty;
                    if(dual) sheet.Cell(r,8).Value=qty;
                    if (priced)
                    {
                        sheet.Cell(r,5).Value=10;
                        if(layout=="formula") sheet.Cell(r,6).FormulaA1=$"H{r}*E{r}";
                        else sheet.Cell(r,6).Value=10*qty;
                    }
                    sheet.Cell(r,7).Value=notes[j];
                }
            }
            using var bytes=new MemoryStream();
            book.SaveAs(bytes, new SaveOptions { EvaluateFormulasBeforeSaving=true });
            var data=bytes.ToArray();
            foreach (bool manual in new[]{false,true})
            foreach (var selected in new[]{names,names[1..]})
            {
                var columns=manual ? selected.Select(n=>new TenderColumnSelection {
                    SheetName=n, HeaderRow=1, CodeColumn=1, NameColumn=2, UnitColumn=3,
                    QuantityColumn=dual ? 8 : 4, PriceColumn=5, AmountColumn=6, NoteColumn=7 }).ToArray() : null;
                const string file="D199.xlsx";
                var request=System.Text.Json.JsonSerializer.Deserialize(System.Text.Json.JsonSerializer.Serialize(new {
                    ExcelBytes=data, FileName=file, IncludedSheetNames=selected, ColumnSelections=columns
                }),final.GetParameters()[0].ParameterType);
                var tuple=(System.Runtime.CompilerServices.ITuple)analysis.Invoke(null,new object?[]{data,file,selected,columns})!;
                if(layout=="dual" && !manual)
                {
                    string reason=System.Text.Json.JsonSerializer.Serialize(tuple[2],new System.Text.Json.JsonSerializerOptions {
                        Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
                    try { final.Invoke(null,new[]{request}); }
                    catch(System.Reflection.TargetInvocationException ex) when(ex.InnerException is InvalidDataException err &&
                        err.Message.Contains("無唯一複價公式") && tuple[0] is false && reason.Contains("無唯一複價公式"))
                    {
                        Console.WriteLine($"D199 guarded priced={priced} sheets={selected.Length}");
                        continue;
                    }
                    throw new Exception("missing ambiguity guard: "+reason);
                }
                if (tuple[0] is not true) throw new Exception("analysis failed "+layout);
                var a=(List<崴正.Models.TenderImportRowDto>)tuple[1]!;
                var b=(List<崴正.Models.TenderImportRowDto>)final.Invoke(null,new[]{request})!;
                var validation=typeof(AnalysisCaseService).GetMethod("ValidateUploadStructure",flags)!.Invoke(null,new object[]{a});
                if(selected.Length==2 && !manual) Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(validation,new System.Text.Json.JsonSerializerOptions { Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
                var first=a.Single(x=>x.SheetName==selected[0] && x.RowNumber==2);
                Console.WriteLine($"D199 layout={layout} first={first.Qty} analysisStructureOK={validation==null} priced={priced} manual={manual} sheets={selected.Length} analysis={a.Count} final={b.Count}");
                foreach (var rows in new[]{a,b})
                {
                    if(rows.Count!=selected.Length*4) throw new Exception("count mismatch");
                    foreach(var n in selected)
                    for(int i=0;i<4;i++)
                    {
                        var x=rows.Single(r=>r.SheetName==n && r.RowNumber==i+2);
                        var q=quantities[i]*(Array.IndexOf(names,n)+1);
                        if(x.ItemName!=items[i] || x.Unit!=units[i] || x.Qty!=q || x.ExplicitNote!=notes[i]
                           || (priced ? x.UnitPrice!=10 || x.Amount!=10*q : x.UnitPrice!=null || x.Amount!=null))
                            throw new Exception($"unexpected {n} {i+2} {x.ItemName} {x.Unit} {x.Qty} {x.ExplicitNote} {x.UnitPrice} {x.Amount}");
                    }
                }
                if (System.Text.Json.JsonSerializer.Serialize(a)!=System.Text.Json.JsonSerializer.Serialize(b))
                    throw new Exception("DTO mismatch");
            }
        }
        return 0;
    }
}

static class ScopeAuditD200
{
    // Independent synthetic adjudication. Combined rows in this fixture are
    // the sole physical supply quantities for separate components.
    public static int Run()
    {
        const System.Reflection.BindingFlags priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        using var wb=new XLWorkbook();
        var ws=wb.Worksheets.Add("明細");
        string[] headers={"項次","工項名稱","規格","單位","數量","單價","複價","備註"};
        for(int j=0;j<headers.Length;j++) ws.Cell(1,j+1).Value=headers[j];
        (string Name,string Spec,string Unit,decimal Qty,string Note,string Family,string Major,bool Truth)[] cases={
            (Name:"鋼筋材料",Spec:"SD420",Unit:"KG",Qty:1200m,Note:"一般",Family:"鋼筋",Major:"結構體工程",Truth:true),
            ("鋼筋加工工資","SD420","KG",1200m,"純工","鋼筋","結構體工程",false),
            ("鋼筋材料","SD420W","KG",800m,"一般","鋼筋","結構體工程",true),
            ("預拌混凝土","3500 psi","M3",32m,"一般","混凝土","結構體工程",true),
            ("混凝土澆置人工","3500 psi","M3",32m,"純工","混凝土","結構體工程",false),
            ("鋼筋加工連工帶料","SD420W","KG",500m,"本構件唯一供料列","鋼筋","結構體工程",true),
            ("預拌混凝土連工帶料","3500 psi","M3",10m,"本構件唯一供料列","混凝土","結構體工程",true),
            ("鋼筋材料","SD420","KG",300m,"本列僅工資，材料另列","鋼筋","結構體工程",false),
            ("鋼筋材料","SD420","KG",700m,"基礎用","鋼筋","土方及基礎工程",false),
            ("預拌混凝土","3500 psi","M3",5m,"本列僅工資，材料另列","混凝土","結構體工程",false)
        };
        for(int n=0;n<cases.Length;n++)
        {
            var z=cases[n]; int r=n+2;
            ws.Cell(r,1).Value=n+1; ws.Cell(r,2).Value=z.Name; ws.Cell(r,3).Value=z.Spec;
            ws.Cell(r,4).Value=z.Unit; ws.Cell(r,5).Value=z.Qty;
            ws.Cell(r,6).Value=10; ws.Cell(r,7).Value=z.Qty*10; ws.Cell(r,8).Value=z.Note;
        }
        using var stream=new MemoryStream(); wb.SaveAs(stream); var data=stream.ToArray();
        List<崴正.Models.TenderImportRowDto> Read(TenderColumnSelection[]? choices=null) =>
            new TenderExcelParser().Parse(new MemoryStream(data),"D200.xlsx",new[]{"明細"},columnSelections:choices);
        var raw=Read();
        if(raw.Count!=cases.Length) throw new Exception("raw row count");
        var validate=typeof(AnalysisCaseService).GetMethod("ValidateUploadStructure",priv)!;
        if(validate.Invoke(null,new object[]{raw})==null) throw new Exception("expected unconfirmed major validation");
        var choice=new TenderColumnSelection{SheetName="明細",RowClassifications=raw.Select(r=>new TenderRowClassification{
            RowNumber=r.RowNumber,RowToken=TenderRowClassification.Token(r),MajorCategory=cases[r.RowNumber-2].Major}).ToList()};
        var confirmed=Read(new[]{choice});
        if(validate.Invoke(null,new object[]{confirmed})!=null) throw new Exception("confirmed category validation");
        var report=TenderImportInspectionService.Build(confirmed);
        var create=typeof(AnalysisCaseService).GetMethod("CreateUploadVersionEntity",priv)!;
        var version=(崴正.Models.AnalysisBidVersion)create.Invoke(null,new object?[]{1,1,data,"D200.xlsx",null,confirmed})!;
        var stored=version.Items.ToList();
        var toSource=typeof(AnalysisCaseService).GetMethod("ToPreprocessSourceItems",priv)!;
        var source=(System.Collections.IList)toSource.Invoke(null,new object[]{stored})!;
        var build=typeof(TwoAPreprocessService).GetMethod("BuildItem",priv)!;
        // No context is passed: test only the Manual history gate, never publish.
        var historyService=new FinalBidService(null!,null!,null!);
        var historyGate=typeof(FinalBidService).GetMethod("IsHistoryCandidate",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
        int targetWrong=0,historyWrong=0,blockedBundle=0;
        var sums=new Dictionary<string,decimal[]>();
        for(int n=0;n<cases.Length;n++)
        {
            var z=cases[n]; var row=confirmed[n]; var snapshot=stored[n]; var inspected=report.Rows[n];
            if(row.ItemName!=z.Name || row.Spec!=z.Spec || row.Qty!=z.Qty || row.ExplicitNote!=z.Note ||
                snapshot.Quantity!=z.Qty || snapshot.Amount!=z.Qty*10 || snapshot.MajorCategory!=z.Major)
                throw new Exception("independent source check "+n);
            var effective=TargetQuantityReview.Effective(snapshot.ItemName,snapshot.Spec,snapshot.Unit,snapshot.Quantity,snapshot.SourceEvidenceJson);
            var item=build.Invoke(null,new[]{source[n],effective})!;
            string status=(string)item.GetType().GetProperty("Status")!.GetValue(item)!;
            bool target=status=="Included";
            var bid=new 崴正.Models.FinalBidItem{ItemName=row.ItemName,Spec=row.Spec,Qty=row.Qty,Unit=row.Unit,
                Note=row.Note,MajorCategoryOverride=row.ConfirmedMajorCategory,MaterialId=1,
                Material=new 崴正.Models.MaterialMaster{MaterialId=1,MaterialName=z.Family},MappingStatus="Manual"};
            bool legacy=(bool)historyGate.Invoke(historyService,new object[]{bid})!;
            bid.SourceEvidenceJson=TargetQuantityReview.WithNote(null,row.ExplicitNote);
            bool history=(bool)historyGate.Invoke(historyService,new object[]{bid})!;
            bool bundle=z.Name.Contains("連工帶料");
            bool expectedBeforeReview=z.Truth&&!bundle;
            if(target!=expectedBeforeReview || history!=expectedBeforeReview)
                throw new Exception($"D208 unexpected unreviewed scope row {n+2}: target={target}, history={history}, expected={expectedBeforeReview}");
            if(bundle && status!="Pending") throw new Exception("unreviewed bundle must remain pending");
            if(bundle && legacy) throw new Exception("legacy bundle unexpectedly included");
            if(n is 7 or 9 && !legacy) throw new Exception("legacy no-note behavior changed without migration");
            bool permitted=TargetQuantityReview.IsAllowed(row,z.Family=="鋼筋"?"Rebar":"Concrete");
            if(z.Name.Contains("連工帶料") && !permitted) blockedBundle++;
            if(target!=z.Truth)targetWrong++;
            if(history!=z.Truth)historyWrong++;
            if(!sums.TryGetValue(z.Family,out var sum))sums[z.Family]=sum=new decimal[3];
            if(z.Truth)sum[0]+=z.Qty;
            if(target)sum[1]+=z.Qty;
            if(history)sum[2]+=z.Qty;
            Console.WriteLine($"D200 row={n+2} {z.Name} {z.Note} expected={z.Truth} candidate={inspected.CandidateType} target={status} reviewInclude={permitted} historyManualGate={history}");
        }
        foreach(var (family,sum) in sums) Console.WriteLine($"D200 totals {family} approved={sum[0]} target={sum[1]} manualHistory={sum[2]}");
        Console.WriteLine($"D200 targetWrong={targetWrong} historyWrong={historyWrong} blockedBundle={blockedBundle}");
        if(targetWrong!=2 || historyWrong!=2 || blockedBundle!=0)
            throw new Exception("unexpected baseline; review evidence");
        // The two ambiguous note-only rows can be corrected at the existing target review gate.
        foreach(var confirm in choice.RowClassifications!.Where(x=>x.RowNumber is 9 or 11))
            confirm.QuantityDecision="Exclude";
        var reviewed=Read(new[]{choice});
        var reviewedVersion=(崴正.Models.AnalysisBidVersion)create.Invoke(null,new object?[]{1,2,data,"D200.xlsx",null,reviewed})!;
        var reviewedStored=reviewedVersion.Items.ToList();
        var reviewedSource=(System.Collections.IList)toSource.Invoke(null,new object[]{reviewedStored})!;
        for(int n=0;n<reviewedStored.Count;n++)
        {
            var snap=reviewedStored[n];
            string? decision=TargetQuantityReview.Read(snap.SourceEvidenceJson);
            if(snap.Quantity!=stored[n].Quantity || snap.Amount!=stored[n].Amount || snap.UnitPrice!=stored[n].UnitPrice)
                throw new Exception("quantity review modified source values");
            if(snap.RowNumber is 9 or 11)
            {
                if(decision!="Exclude") throw new Exception("target review evidence lost");
                var item=build.Invoke(null,new[]{reviewedSource[n],decision})!;
                if((string)item.GetType().GetProperty("Status")!.GetValue(item)!="Excluded")
                    throw new Exception("note-only labor not excluded");
            }
        }
        var bundled=choice.RowClassifications.Single(r=>r.RowNumber==7);
        bundled.QuantityDecision="Rebar";
        choice.RowClassifications.Single(r=>r.RowNumber==8).QuantityDecision="Concrete";
        var bundleReviewed=Read(new[]{choice});
        var bundleVersion=(崴正.Models.AnalysisBidVersion)create.Invoke(null,new object?[]{1,3,data,"D200.xlsx",null,bundleReviewed})!;
        var bundleStored=bundleVersion.Items.ToList();
        var bundleSource=(System.Collections.IList)toSource.Invoke(null,new object[]{bundleStored})!;
        for(int n=0;n<cases.Length;n++)
        {
            var snap=bundleStored[n]; var z=cases[n];
            var decision=TargetQuantityReview.Effective(snap.ItemName,snap.Spec,snap.Unit,snap.Quantity,snap.SourceEvidenceJson);
            var item=build.Invoke(null,new[]{bundleSource[n],decision})!;
            bool included=(string)item.GetType().GetProperty("Status")!.GetValue(item)! == "Included";
            if(included!=z.Truth) throw new Exception("reviewed target truth mismatch "+(n+2));
            if(snap.Quantity!=stored[n].Quantity||snap.Amount!=stored[n].Amount||snap.UnitPrice!=stored[n].UnitPrice) throw new Exception("source changed");
        }
        bundled.QuantityDecision="Concrete";
        try { Read(new[]{choice}); throw new Exception("wrong family unexpectedly allowed"); }
        catch(InvalidDataException ex) when(ex.Message.Contains("人工材料量確認")) { }
        bundled.QuantityDecision="Rebar";
        choice.RowClassifications[0].RowToken="STALE";
        try { Read(new[]{choice}); throw new Exception("stale row token unexpectedly allowed"); }
        catch(InvalidDataException ex) when(ex.Message.Contains("人工工程大項確認")) { }
        foreach(var edge in new[]{
            (Name:"鋼筋材料",Note:"本列僅工資，材料另列",Expected:"labor"),
            (Name:"鋼筋材料",Note:"材料另列",Expected:"unknown"),
            (Name:"鋼筋材料費",Note:"本列僅工資，材料另列",Expected:"unknown"),
            (Name:"鋼筋連工帶料",Note:"本列僅工資，材料另列",Expected:"unknown"),
            (Name:"鋼筋材料",Note:"變更後本列僅工資，材料另列",Expected:"unknown"),
            (Name:"鋼筋材料",Note:"本列僅工資，材料另列或另議",Expected:"unknown")
        })
        {
            var actual=TenderChargeEvidence.Classify(edge.Name,"SD420",edge.Note,"KG",300);
            if(actual.Charge!=edge.Expected) throw new Exception("D208 charge boundary "+edge.Note+" "+actual);
        }
        Console.WriteLine("D208 D200 successor: note-only labor excluded, bundles reviewed, source values retained, wrong family and stale token rejected");
        return 0;
    }
}

static class D202Replay
{
    public static void Run(string path)
    {
        var expected=File.ReadAllLines(path).Skip(1).Select(l=>l.Split('\t')).ToArray();
        if(expected.Length!=48)throw new Exception("D202 fixture count");
        using var wb=new XLWorkbook();
        string[] headers={"項次","工項名稱","規格","單位","數量","單價","複價","備註"};
        foreach(var group in expected.GroupBy(r=>r[0]))
        {
            var ws=wb.Worksheets.Add(group.Key);
            for(int j=0;j<headers.Length;j++) ws.Cell(1,j+1).Value=headers[j];
            foreach(var z in group)
            {
                int i=int.Parse(z[1]), r=i+1;
                decimal q=decimal.Parse(z[7],System.Globalization.CultureInfo.InvariantCulture);
                ws.Cell(r,1).Value=i; ws.Cell(r,2).Value=z[3]; ws.Cell(r,3).Value=z[4];
                ws.Cell(r,4).Value=z[6]; ws.Cell(r,5).Value=q; ws.Cell(r,6).Value=10;
                ws.Cell(r,7).Value=q*10; ws.Cell(r,8).Value=z[5];
            }
        }
        using var bytes=new MemoryStream(); wb.SaveAs(bytes);
        var names=expected.Select(z=>z[0]).Distinct().ToArray();
        var parser=new TenderExcelParser();
        var preview=parser.Parse(new MemoryStream(bytes.ToArray()),"D202.xlsx",names,allowUnresolvedDetailReview:true);
        var pending=preview.Where(r=>r.RequiresDetailReview).ToArray();
        if(pending.Length!=1 || pending[0].SheetName!="A" || pending[0].RowNumber!=8 || pending[0].Qty!=22)
            throw new Exception("D202 ambiguous source mismatch");
        try { parser.Parse(new MemoryStream(bytes.ToArray()),"D202.xlsx",names); throw new Exception("unreviewed import accepted"); }
        catch(InvalidDataException ex) when(ex.Message.Contains("可能是工程明細或摘要")) {}
        var rows=parser.Parse(new MemoryStream(bytes.ToArray()),"D202.xlsx",names,columnSelections:new[]{
            new TenderColumnSelection{SheetName="A",RowClassifications=new(){new TenderRowClassification{
                RowNumber=8,RowToken=TenderRowClassification.Token(pending[0]),DetailDecision="Include"}}}
        });
        var index=rows.ToDictionary(x=>(x.SheetName,x.RowNumber));
        int wrong=0, missing=0, mismatched=0, identified=0;
        foreach(var z in expected)
        {
            if(!index.TryGetValue((z[0],int.Parse(z[1])+1),out var row))
            {
                missing++; Console.WriteLine($"D202 missing {z[0]}/{z[1]}"); continue;
            }
            decimal q=decimal.Parse(z[7],System.Globalization.CultureInfo.InvariantCulture);
            bool same=row.ItemName==z[3] && row.Spec==z[4] && row.ExplicitNote==z[5] &&
                row.Unit==z[6] && row.Qty==q && row.UnitPrice==10 && row.Amount==q*10;
            if(!same) mismatched++;
            var candidate=TenderImportInspectionService.ClassifyQuantityCandidate(row.ItemName,row.Spec);
            bool matchedFamily=candidate==(z[2]=="rebar"?"Rebar":"Concrete");
            if(matchedFamily) identified++;
            if(matchedFamily!=(z[10]=="1")) wrong++;
            Console.WriteLine($"D202 row {z[0]}/{z[1]} values={same} candidate={candidate} approved={z[10]}");
        }
        var extra=rows.Count-expected.Length+missing;
        Console.WriteLine($"D202 replay rows={rows.Count} missing={missing} extra={extra} valueMismatch={mismatched} candidateMatches={identified} candidateVsPhysicalTruthMismatch={wrong}");
        // This is a diagnostic, not a claim that all candidate quantities are valid.
        if(extra!=0 || missing!=0 || mismatched!=0) throw new Exception("D202 parser source fidelity");
    }
}

static class D203Review
{
    public static void Run()
    {
        using var wb=new XLWorkbook();
        var ws=wb.Worksheets.Add("明細");
        string[] heads={"項次","工項名稱","規格","單位","數量","單價","複價","備註"};
        for(int i=0;i<heads.Length;i++) ws.Cell(1,i+1).Value=heads[i];
        string[] titles={"預拌混凝土","混凝土工料合計","混凝土合計","小計","預拌混凝土"};
        int[] qty={10,22,32,1,5};
        for(int i=0;i<titles.Length;i++)
        {
            int row=i+2;
            ws.Cell(row,1).Value=i+1; ws.Cell(row,2).Value=titles[i]; ws.Cell(row,3).Value="3500psi";
            ws.Cell(row,4).Value=i==3?"式":"M3"; ws.Cell(row,5).Value=qty[i]; ws.Cell(row,6).Value=10;
            ws.Cell(row,7).Value=qty[i]*10; ws.Cell(row,8).Value=i==4?"含運費，詳總表":"一般";
        }
        ws.Cell(4,5).FormulaA1="SUM(E2:E3)"; ws.Cell(4,7).FormulaA1="SUM(G2:G3)";
        using var stream=new MemoryStream(); wb.SaveAs(stream,new SaveOptions{EvaluateFormulasBeforeSaving=true});
        var bytes=stream.ToArray();
        var parser=new TenderExcelParser();
        foreach(bool manual in new[]{false,true})
        {
            var settings=manual?new TenderColumnSelection{SheetName="明細",HeaderRow=1,CodeColumn=1,NameColumn=2,SpecColumn=3,UnitColumn=4,QuantityColumn=5,PriceColumn=6,AmountColumn=7,NoteColumn=8}:new TenderColumnSelection{SheetName="明細"};
            List<崴正.Models.TenderImportRowDto> Read(bool preview=false) => parser.Parse(new MemoryStream(bytes),"D203.xlsx",new[]{"明細"},
                columnSelections:new[]{settings},allowUnresolvedDetailReview:preview);
            var rows=Read(true);
            if(!rows.Select(r=>r.RowNumber).SequenceEqual(new[]{2,3,4,6}))throw new Exception("summary preview rows");
            if(!rows.Where(r=>r.RequiresDetailReview).Select(r=>r.RowNumber).SequenceEqual(new[]{3,4}))throw new Exception("review flags");
            var report=TenderImportInspectionService.Build(rows);
            if(report.Rows.Where(r=>r.RequiresDetailReview).Any(r=>r.StandardQuantity!=null || r.Warnings.Length==0))
                throw new Exception("unresolved quantity counted");
            try { Read(); throw new Exception("unresolved import accepted"); }
            catch(InvalidDataException e) when(e.Message.Contains("可能是工程明細或摘要")){}
            settings.RowClassifications=rows.Where(r=>r.RequiresDetailReview).Select(r=>new TenderRowClassification{
                RowNumber=r.RowNumber,RowToken=TenderRowClassification.Token(r),DetailDecision=r.RowNumber==3?"Include":"Exclude"}).ToList();
            var importer=typeof(FinalBidImportService).GetMethod("ParseFinalUpload",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
            var analysis=typeof(AnalysisCaseService).GetMethod("ParseUpload",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
            const string filename="D203.xlsx";
            var request=System.Text.Json.JsonSerializer.Deserialize(System.Text.Json.JsonSerializer.Serialize(new{
                ExcelBytes=bytes,FileName=filename,IncludedSheetNames=new[]{"明細"},ColumnSelections=new[]{settings}
            }),importer.GetParameters()[0].ParameterType);
            var reviewedChoices=settings.RowClassifications;
            settings.RowClassifications=null;
            var blankRequest=System.Text.Json.JsonSerializer.Deserialize(System.Text.Json.JsonSerializer.Serialize(new{
                ExcelBytes=bytes,FileName=filename,IncludedSheetNames=new[]{"明細"},ColumnSelections=new[]{settings}
            }),importer.GetParameters()[0].ParameterType);
            var blocked=(System.Runtime.CompilerServices.ITuple)analysis.Invoke(null,new object?[]{bytes,filename,new[]{"明細"},new[]{settings}})!;
            if(blocked[0] is not false)throw new Exception("analysis accepted unresolved");
            try { importer.Invoke(null,new[]{blankRequest}); throw new Exception("final accepted unresolved"); }
            catch(System.Reflection.TargetInvocationException e) when(e.InnerException is InvalidDataException err && err.Message.Contains("可能是工程明細或摘要")){}
            settings.RowClassifications=reviewedChoices;
            var a=(System.Runtime.CompilerServices.ITuple)analysis.Invoke(null,new object?[]{bytes,filename,new[]{"明細"},new[]{settings}})!;
            if(a[0] is not true)throw new Exception("analysis parse failed");
            var ar=(List<崴正.Models.TenderImportRowDto>)a[1]!;
            var b=(List<崴正.Models.TenderImportRowDto>)importer.Invoke(null,new[]{request})!;
            foreach(var output in new[]{Read(),ar,b})
            {
                if(!output.Select(r=>r.RowNumber).SequenceEqual(new[]{2,3,6}) || output.Sum(r=>r.Amount)!=370)
                    throw new Exception("summary counted or legitimate row lost");
                var detail=output.Single(r=>r.RowNumber==3);
                if(detail.Qty!=22 || detail.ConfirmedDetailDecision!="Include" ||
                    TenderImportInspectionService.ClassifyQuantityCandidate(detail.ItemName,detail.Spec)!="Excluded")
                    throw new Exception("combined quantity auto admitted");
            }
            var after=Read(true);
            if(after.Single(r=>r.RowNumber==4).ConfirmedDetailDecision!="Exclude")throw new Exception("excluded preview lost");
            settings.RowClassifications[0].RowToken="STALE";
            try { Read(); throw new Exception("stale decision accepted"); }
            catch(InvalidDataException e) when(e.Message.Contains("與目前明細不符")){}
            Console.WriteLine($"D203 manual={manual} preview=4 unresolved=2 final=3 price=370 combinedQuantityExcluded=true staleRejected=true");
        }
    }
}

static class D204Parity
{
    public static void Run(string path)
    {
        int count=0;
        foreach(var raw in File.ReadLines(path).Skip(1))
        {
            var r=raw.Split('\t');
            if(r.Length!=11)throw new Exception("D204 parity format");
            decimal qty=decimal.Parse(r[6],System.Globalization.CultureInfo.InvariantCulture);
            var d=TenderChargeEvidence.Classify(r[2],r[3],r[4],r[5],qty,r[7]=="1");
            if(d.Charge!=r[8] || d.Reason!=r[9] || d.Action!=r[10])
                throw new Exception($"D204 parity mismatch {r[0]}/{r[1]} {d} expected {r[8]}/{r[9]}/{r[10]}");
            count++;
        }
        if(count!=124)throw new Exception("D204 parity count");
        // Source note affects only the new read-only hypothesis, not legacy quantity or price.
        var row=new 崴正.Models.TenderImportRowDto{SheetName="明細",RowNumber=2,ItemName="鋼筋材料",Spec="SD420W",
            ExplicitNote="非業主供料，由包商購料",Unit="KG",Qty=2200,UnitPrice=10,Amount=22000};
        var before=TenderImportInspectionService.ClassifyQuantityCandidate(row.ItemName,row.Spec);
        var inspected=TenderImportInspectionService.Build(new[]{row}).Rows.Single();
        if(inspected.ChargeCandidate!="material"||inspected.ChargeReason!="material_charge_evidence"||
            inspected.CandidateType!=before||inspected.Qty!=2200||inspected.Amount!=22000)
            throw new Exception("D204 preview must preserve legacy fields");
        Console.WriteLine($"D204 C# parity rows={count}, preview candidate={inspected.ChargeCandidate}, legacy={before}, unchanged amount=22000");
    }
}
