using System.Globalization;
using ClosedXML.Excel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=e04_showcase_fixture;Username=e04_showcase_fixture;Password=e04_showcase_fixture";
using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException("FAIL: " + name);
    checks++;
    Console.WriteLine("PASS: " + name);
}
Check(await db.Database.EnsureCreatedAsync(), "fresh isolated database");
// Simulate pre-migration schema only in disposable DB, then run exact migration twice.
await db.Database.ExecuteSqlRawAsync("ALTER TABLE final_bid_item DROP COLUMN source_evidence_json; ALTER TABLE analysis_bid_item DROP COLUMN source_evidence_json;");
var sql=File.ReadAllText("scripts/migrations/20261203_research_source_evidence.sql");
await db.Database.ExecuteSqlRawAsync(sql);
await db.Database.ExecuteSqlRawAsync(sql);
Check(true,"additive migration and idempotent retry");
var now = new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
var kg = new UnitMaster { UnitName="kg",UnitCategory=new UnitCategory {CategoryName="重量",AllowConversion=true},IsBaseUnit=true,ToBaseFactor=1,IsActive=true };
var material = new MaterialMaster {MaterialName="鋼筋",UnitMaster=kg,MaterialCategory=new MaterialCategory{CategoryName="結構體工程"},IsActive=true};
var category = new DetectionCategory {MajorCategoryName="結構體工程",DetectionCategoryName="鋼筋",UnitMaster=kg};
db.AddRange(material,category);
db.EstimationSettings.Add(new EstimationSetting { SettingsId=1,TopK=8,MinimumSampleCount=5,LowerQuantile=.15m,MedianQuantile=.5m,UpperQuantile=.85m,SimilarityExponent=1,TimeHalfLifeYears=3,
    MinimumSimilarityScore=0,StructureWeight=25,AreaWeight=30,SiteAreaWeight=10,FloorWeight=15,YearWeight=10,CityWeight=10,AreaDifferenceCutoffRatio=1,SiteAreaDifferenceCutoffRatio=1,GroundFloorPenaltyRatio=.1m,BasementFloorPenaltyRatio=.15m,YearDifferenceCutoffYears=20,UpdatedAt=now });
await db.SaveChangesAsync();
db.Add(new DetectionCategoryMaterialMap {MaterialId=material.MaterialId,DetectionCategoryId=category.DetectionCategoryId,CreatedAt=now,UpdatedAt=now});

var m3=new UnitMaster{UnitName="m3",UnitCategory=new UnitCategory{CategoryName="體積",AllowConversion=true},ToBaseFactor=1,IsBaseUnit=true,IsActive=true};
var concrete=new MaterialMaster{MaterialName="混凝土",UnitMaster=m3,MaterialCategory=material.MaterialCategory,IsActive=true};
var cc=new DetectionCategory{MajorCategoryName="結構體工程",DetectionCategoryName="混凝土",UnitMaster=m3,IsActive=true};
db.AddRange(concrete,cc);await db.SaveChangesAsync();
db.Add(new DetectionCategoryMaterialMap{MaterialId=concrete.MaterialId,DetectionCategoryId=cc.DetectionCategoryId,CreatedAt=now,UpdatedAt=now});

await db.SaveChangesAsync();
var audit=new AuditLogService(db);var units=new UnitConversionService(db);
var final=new FinalBidService(db,units,audit);var importer=new FinalBidImportService(db,final,audit);
var mapping=new MaterialMappingService(db,final,audit);var manager=new ProjectManagementService(db,audit,final);
var settings=new EstimationSettingsService(db,audit);var sim=new ProjectSimilarityService(db,settings);
var qs=new DetectionCategoryRangeService(db,sim,settings,units);var ps=new MajorCategoryPriceRangeService(db,sim,settings);
var analysis=new AnalysisCaseService(db,null!,new TwoAPreprocessService(units),new TwoAQuantityAnalysisService(db,qs,units),ps,audit);
// Intentionally includes both provably inconsistent fixed numeric rows and legal
// formula/discount/rounding cases. Expected behavior is current-code observation,
// regression for explicit amount provenance; no automatic semantic approval.
var fixture=new (string Name,string Unit,decimal? Qty,decimal? Rate,decimal? Amount,string? Formula,string? Format,string Note,decimal? ParsedQty,decimal? ParsedRate,decimal? ParsedAmount,decimal Resolved)[]{
 ("一般乘積","kg",10,3,30,null,null,"",10,3,30,30),
 ("固定複價不一致","kg",10,3,25,null,null,"",10,3,25,25),
 ("一般公式","kg",10,3,null,"E4*F4",null,"",10,3,30,30),
 ("整元四捨五入","kg",1.23m,3.21m,null,"ROUND(E5*F5,0)",null,"整元",1.23m,3.21m,4,4),
 ("公式折讓","kg",10,3,null,"E6*F6*0.9",null,"九折",10,3,27,27),
 ("固定總價工項","式",1,1000,800,null,null,"議定總價",1,1000,800,800),
 ("折讓調整","式",null,null,-10,null,null,"折讓",null,null,-10,-10),
 ("零金額工項","kg",10,3,0,null,null,"零元",10,3,0,0),
 ("缺少金額","kg",10,3,null,null,null,"",10,3,null,30),
 ("顯示精度","kg",1.234m,10.123m,null,"E11*F11","0.00","",1.234m,10.123m,12.491782m,12.491782m),
 ("負金額含正量價","kg",10,3,-5,null,null,"調整",10,3,-5,-5),
 ("僅金額總價","式",null,null,123,null,null,"固定總價",null,null,123,123),
};
byte[] Workbook(){
 using var book=new XLWorkbook();var ws=book.Worksheets.Add("結構體工程");
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項","備註"];
 for(int i=0;i<headers.Length;i++)ws.Cell(1,i+1).Value=headers[i];
 for(int i=0;i<fixture.Length;i++){
  var f=fixture[i];int row=i+2;
  ws.Cell(row,1).Value=(i+1).ToString();ws.Cell(row,2).Value=f.Name;ws.Cell(row,4).Value=f.Unit;
  if(f.Qty.HasValue)ws.Cell(row,5).Value=f.Qty.Value;
  if(f.Rate.HasValue)ws.Cell(row,6).Value=f.Rate.Value;
  if(f.Amount.HasValue)ws.Cell(row,7).Value=f.Amount.Value;
  if(f.Formula!=null)ws.Cell(row,7).FormulaA1=f.Formula;
  if(f.Format!=null)for(int col=5;col<=7;col++)ws.Cell(row,col).Style.NumberFormat.Format=f.Format;
  ws.Cell(row,8).Value="結構體工程";ws.Cell(row,9).Value=f.Note;
 }
 ws.Cell(14,1).Value="13";ws.Cell(14,2).Value="小計";ws.Cell(14,4).Value="式";ws.Cell(14,7).FormulaA1="SUM(G2:G13)";
 using var ms=new MemoryStream();book.SaveAs(ms,new SaveOptions{EvaluateFormulasBeforeSaving=true});return ms.ToArray();
}
var bytes=Workbook();var parser=new TenderExcelParser();
var parsed=parser.Parse(new MemoryStream(bytes),"arithmetic.xlsx",["結構體工程"]);
Check(parsed.Count==12,"12 detail rows retained, subtotal excluded");
var today=HistoricalCloseDatePolicy.TodayTaiwan;
var req=new FinalBidImportRequest{ExcelBytes=bytes,FileName="arithmetic.xlsx",ProjectName="arithmetic history fixture",ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
var imported=importer.Import(req,"fixture");Check(imported.Success,"actual historical draft import "+imported.ErrorMessage);
var metadata=new AnalysisCaseMetadataRequest{CaseName="arithmetic analysis fixture",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today};
var created=await analysis.CreateFromUploadAsync(metadata,bytes,"arithmetic.xlsx",null,"fixture",CancellationToken.None,["結構體工程"]);
Check(created.Success,"actual analysis target upload "+created.ErrorMessage);
db.ChangeTracker.Clear();
var history=await db.FinalBidItems.AsNoTracking().ToListAsync();var target=await db.AnalysisBidItems.AsNoTracking().ToListAsync();
Check(history.Count==12&&target.Count==12,"all detail rows persisted in both stores");
var observedResolver=typeof(AnalysisCaseService).GetMethod("ResolveLineAmount",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
var historicalResolver=typeof(MajorCategoryPriceRangeService).GetMethod("ResolveLineAmount",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
var observations=new List<object>();
foreach(var f in fixture){
 var p=parsed.Single(x=>x.ItemName==f.Name);var h=history.Single(x=>x.ItemName==f.Name);var a=target.Single(x=>x.ItemName==f.Name);
 Check((p.Qty,p.UnitPrice,p.Amount)==(f.ParsedQty,f.ParsedRate,f.ParsedAmount),"parser behavior "+f.Name);
 Check((h.Qty,h.UnitPrice,h.Amount)==(p.Qty,p.UnitPrice,p.Amount),"historical storage "+f.Name);
 Check((a.Quantity,a.UnitPrice,a.Amount)==(p.Qty,p.UnitPrice,p.Amount),"analysis storage "+f.Name);
 Check(p.SourceEvidenceJson!=null && h.SourceEvidenceJson==p.SourceEvidenceJson && a.SourceEvidenceJson==p.SourceEvidenceJson,"evidence persisted "+f.Name);
 using(var ev=JsonDocument.Parse(p.SourceEvidenceJson!)){
  var e=ev.RootElement.GetProperty("Amount");
  Check(e.GetProperty("Kind").GetString()==(f.Formula!=null?"FormulaCachedNumber":f.Amount.HasValue?"Number":"Blank"),"amount origin "+f.Name);
  Check(e.GetProperty("Formula").GetString()==f.Formula,"formula snapshot "+f.Name);
 }
 Check(h.RowNumber==p.RowNumber&&a.RowNumber==p.RowNumber&&h.SheetName==p.SheetName&&a.SheetName==p.SheetName,"source row provenance "+f.Name);
 var ah=(decimal)historicalResolver.Invoke(null,new object?[]{h.Amount,h.Qty,h.UnitPrice})!;
 var aa=(decimal)observedResolver.Invoke(null,new object?[]{a})!;
 Check(ah==f.Resolved&&aa==f.Resolved,"actual private price resolvers "+f.Name);
 observations.Add(new{f.Name,Source=new{f.Qty,f.Rate,f.Amount,f.Formula,f.Format,f.Note},Parsed=new{p.Qty,p.UnitPrice,p.Amount,p.ExplicitNote,p.Note},History=new{h.Qty,h.UnitPrice,h.Amount,h.DataIssueCode,h.DataIssueMessage},Analysis=new{a.Quantity,a.UnitPrice,a.Amount},HistoricalResolved=ah,AnalysisResolved=aa});
}
Check(!await db.HistoricalTransactions.AnyAsync(),"draft and analysis do not write material history");
var ac=await db.AnalysisCases.SingleAsync();var v=await db.AnalysisBidVersions.SingleAsync();
var price=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,v.AnalysisBidVersionId,"結構體工程",null);
Check(price.Success,"actual analysis price run "+price.ErrorMessage);
var run=await db.AnalysisRuns.AsNoTracking().SingleAsync();
using var result=JsonDocument.Parse(run.ResultJson);
var sum=fixture.Sum(x=>x.Resolved);
Check(sum==1066.491782m && parsed.Sum(x=>x.Amount)==1036.491782m,"signed source amounts plus exactly 30 missing fallback");
Check(BidLineAmountPolicy.Resolve(null,null,null)==null,"missing all is unresolved");
Check(BidLineAmountPolicy.Resolve(null,0,30)==null,"invalid fallback remains unresolved");
Check(BidLineAmountPolicy.Resolve(0,null,null)==0,"explicit zero without quantity retained");
Check(BidLineAmountPolicy.Resolve(-10,null,null)==-10,"explicit signed adjustment retained");
Check(BidLineAmountPolicy.Resolve(25,10,3)==25,"explicit positive mismatch not silently overwritten");
Check(BidLineAmountPolicy.Resolve(null,10,3)==30,"only absent amount uses positive multiplication");
var importJson=JsonSerializer.SerializeToElement(imported.Data);
Check(importJson.GetProperty("structuralAmount").GetDecimal()==Math.Round(sum,2) && importJson.GetProperty("structuralPricedItemCount").GetInt32()==12,"actual import summary signed amount and coverage");
var draft=await db.ProjectMasters.AsNoTracking().SingleAsync();
var summary=await manager.GetTwoASummaryAsync(draft.ProjectId);
Check(summary.Success,"actual project summary");
var summaryJson=JsonSerializer.SerializeToElement(summary.Data,new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase});
Check(summaryJson.GetProperty("structuralAmount").GetDecimal()==Math.Round(sum,2) && summaryJson.GetProperty("structuralPricedItemCount").GetInt32()==12,"actual project summary matches signed amount");

Check(result.RootElement.GetProperty("observedAmount").GetDecimal()==sum,"actual observed amount equals resolver sum");
Check(result.RootElement.GetProperty("trafficLight").GetString()=="Gray","no approved history: Gray");
// Seed five separate eligible approved histories in disposable database only.
// This checks actual aggregation and estimator without repeating earlier Publish contracts.
for(int ix=0;ix<5;ix++){
 var h=new ProjectMaster{ProjectName="signed history "+ix,ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,CloseDate=today.AddYears(-1),HistoryStatus="Approved",HistoryApprovedAt=HistoricalCloseDatePolicy.ApprovalCutoffUtc(today).AddDays(-1)};
 db.Add(h);await db.SaveChangesAsync();
 foreach(var row in history)db.Add(new FinalBidItem{ProjectMasterId=h.ProjectId,SourceFileName="signed fixture.xlsx",Category1="結構體工程",ItemName=row.ItemName,Unit=row.Unit,Qty=row.Qty,UnitPrice=row.UnitPrice,Amount=row.Amount,CreatedAt=now,UpdatedAt=now});
 await db.SaveChangesAsync();
}
db.ChangeTracker.Clear();
var estimate=await ps.EstimateAsync(new MajorCategoryPriceRangeRequest{Target=new ProjectSimilarityTargetDto{ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today,UseCloseDate=true},MajorCategory="結構體工程",ObservedAmount=Math.Round(sum,2),TopCount=8});
Check(estimate.Success && estimate.Data is MajorCategoryPriceRangeResultDto,"actual historical estimator");
var estimated=(MajorCategoryPriceRangeResultDto)estimate.Data!;
Check(estimated.References.Count==5 && estimated.References.All(x=>x.TotalAmount==Math.Round(sum,2)),"five references use exact signed aggregation");
Check(estimated.MedianAmount==Math.Round(sum,2) && estimated.TrafficLight=="Green","same signed target and reference produce Green");
Check(await db.HistoricalTransactions.CountAsync()==0,"amount-only fixtures do not mutate material history");

Check(await db.FinalBidItems.CountAsync(x=>x.SourceEvidenceJson==null)==60,"legacy rows remain unknown, no backfill");
byte[] Mutate(string kind){
 using var ms=new MemoryStream();ms.Write(bytes);ms.Position=0;
 using(var zip=new System.IO.Compression.ZipArchive(ms,System.IO.Compression.ZipArchiveMode.Update,true)){
  var entry=zip.GetEntry("xl/worksheets/sheet1.xml")!;
  System.Xml.Linq.XDocument xml;using(var sr=entry.Open())xml=System.Xml.Linq.XDocument.Load(sr);
  var ns=xml.Root!.Name.Namespace;
  var cell=xml.Descendants(ns+"c").Single(c=>(string?)c.Attribute("r")=="G4");
  foreach(var value in cell.Elements(ns+"v").ToList())value.Remove();
  if(kind=="stale")cell.Add(new System.Xml.Linq.XElement(ns+"v","25"));
  entry.Delete();var e=zip.CreateEntry("xl/worksheets/sheet1.xml");using var dest=e.Open();xml.Save(dest);
 }
 return ms.ToArray();
}
var stale=parser.Parse(new MemoryStream(Mutate("stale")),"stale.xlsx",["結構體工程"]);
Check(stale.Single(x=>x.ItemName=="一般公式").Amount==25,"stored formula result not silently recalculated");
var bad=Mutate("missing");
bool rejected=false;
try{parser.Parse(new MemoryStream(bad),"missing.xlsx",["結構體工程"]);}catch(InvalidDataException ex){rejected=ex.Message.Contains("G4");}
Check(rejected,"missing formula cache rejected with cell location");
var badImport=importer.Import(new FinalBidImportRequest{ExcelBytes=bad,FileName="missing.xlsx",ProjectName="invalid evidence",ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]},"fixture");
Check(!badImport.Success && !await db.ProjectMasters.AnyAsync(x=>x.ProjectName=="invalid evidence"),"missing cache historical import rejected without writes");
var badAnalysis=await analysis.CreateFromUploadAsync(new AnalysisCaseMetadataRequest{CaseName="invalid evidence",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today},bad,"missing.xlsx",null,"fixture",CancellationToken.None,["結構體工程"]);
Check(!badAnalysis.Success && await db.AnalysisCases.CountAsync()==1,"missing cache analysis upload rejected without writes");
using(var book=new XLWorkbook()){
 var sheet=book.Worksheets.Add("one");
 string[] heads=["項次","工項名稱","單位","數量","單價","複價"];
 for(int i=0;i<heads.Length;i++)sheet.Cell(1,i+1).Value=heads[i];
 sheet.Cell(2,1).Value=1;sheet.Cell(2,2).Value="測試明細";sheet.Cell(2,3).Value="kg";sheet.Cell(2,4).Value="1,234.567";sheet.Cell(2,5).Value=2;sheet.Cell(2,6).Value="未定";
 using var b=new MemoryStream();book.SaveAs(b);b.Position=0;bool invalid=false;
 try{parser.Parse(b,"text.xlsx");}catch(InvalidDataException ex){invalid=ex.Message.Contains("F2");}
 Check(invalid,"nonempty nonnumeric amount not treated as blank");
 sheet.Cell(2,6).Clear();using var b2=new MemoryStream();book.SaveAs(b2);b2.Position=0;
 var row=parser.Parse(b2,"blank.xlsx").Single();
 Check(row.Qty==1234.567m && row.Amount==null && BidLineAmountPolicy.Resolve(row.Amount,row.Qty,row.UnitPrice)==2469.134m,"numeric text and genuine blank fallback");
}
File.WriteAllText("e03-r09-source-evidence.json",JsonSerializer.Serialize(new{checks,parsedSum=parsed.Sum(x=>x.Amount),resolvedSum=sum,observations},new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine("R09 "+JsonSerializer.Serialize(new{checks,parsedSum=parsed.Sum(x=>x.Amount),resolvedSum=sum,observations}));
Console.WriteLine("R09 COMPLETE: source precision and formula evidence regression; research branch only");
