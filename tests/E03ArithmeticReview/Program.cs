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
// Prespecified synthetic cohort: 60 rows/group, distinct observed cases but not independent real projects.
// 60 valid formula, 60 stale stored amount, 60 coherent changed values, 60 unsupported pricing.
var cases=new List<(string Name,decimal Qty,decimal Rate,string? Formula,decimal? FixedAmount,string Unit,string Expected)>();
for(int i=0;i<240;i++){
 int row=i+2,group=i/60,j=i%60;
 decimal qty=10+j*.125m,rate=3+j*.23m;
 string expr=j%2==0?$"E{row}*F{row}":$"$F${row}*$E${row}";
 string formula=j%3==0?$"ROUND({expr},0)":j%3==1?$"ROUND({expr},2)":expr;
 if(group==2)qty*=1.5m;
 string? f=group==3?(j%3==0?null:j%3==1?$"E{row}*F{row}*0.9":formula):formula;
 string unit=group==3&&j%3==2?"式":"kg";
 cases.Add(("測試工項"+i,qty,rate,f,f==null?25m:null,unit,group==1?"NeedsReview":group==3?"NotEvaluated":"Consistent"));
}
byte[] Workbook(){
 using var book=new XLWorkbook();var ws=book.Worksheets.Add("結構體工程");
 string[] heads=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
 for(int i=0;i<heads.Length;i++)ws.Cell(1,i+1).Value=heads[i];
 for(int i=0;i<cases.Count;i++){
  var c=cases[i];int r=i+2;ws.Cell(r,1).Value=(i+1).ToString();ws.Cell(r,2).Value=c.Name;ws.Cell(r,4).Value=c.Unit;
  ws.Cell(r,5).Value=c.Qty;ws.Cell(r,6).Value=c.Rate;
  if(c.Formula!=null)ws.Cell(r,7).FormulaA1=c.Formula;else ws.Cell(r,7).Value=c.FixedAmount!.Value;
  ws.Cell(r,8).Value="結構體工程";
 }
 using var ms=new MemoryStream();book.SaveAs(ms,new SaveOptions{EvaluateFormulasBeforeSaving=true});
 ms.Position=0;
 using(var zip=new System.IO.Compression.ZipArchive(ms,System.IO.Compression.ZipArchiveMode.Update,true)){
  var e=zip.GetEntry("xl/worksheets/sheet1.xml")!;
  System.Xml.Linq.XDocument xml;using(var sr=e.Open())xml=System.Xml.Linq.XDocument.Load(sr);
  var ns=xml.Root!.Name.Namespace;
  for(int i=60;i<120;i++){
   var c=xml.Descendants(ns+"c").Single(x=>(string?)x.Attribute("r")=="G"+(i+2));var v=c.Element(ns+"v")!;
   v.Value=(decimal.Parse(v.Value,CultureInfo.InvariantCulture)+10m).ToString(CultureInfo.InvariantCulture);
  }
  e.Delete();var ne=zip.CreateEntry("xl/worksheets/sheet1.xml");using var dest=ne.Open();xml.Save(dest);
 }
 return ms.ToArray();
}
var bytes=Workbook();var today=HistoricalCloseDatePolicy.TodayTaiwan;
var imported=importer.Import(new FinalBidImportRequest{ExcelBytes=bytes,FileName="r11.xlsx",ProjectName="arithmetic history",ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]},"fixture");
Check(imported.Success,"actual historical import "+imported.ErrorMessage);
var created=await analysis.CreateFromUploadAsync(new AnalysisCaseMetadataRequest{CaseName="arithmetic target",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today},bytes,"r11.xlsx",null,"fixture",CancellationToken.None,["結構體工程"]);
Check(created.Success,"actual target import "+created.ErrorMessage);
db.ChangeTracker.Clear();
var project=await db.ProjectMasters.SingleAsync();var ac=await db.AnalysisCases.SingleAsync();var ver=await db.AnalysisBidVersions.SingleAsync();
var detail=await analysis.GetVersionAsync(ac.AnalysisCaseId,ver.AnalysisBidVersionId);
Check(detail.Success&&detail.Data is AnalysisVersionDetailDto,"actual version read");
var rows=((AnalysisVersionDetailDto)detail.Data!).Items;
Check(rows.Count==240,"all 240 rows");
var query=new FinalBidQueryService(db,units);
var hd=new List<JsonElement>();
for(int page=1;page<=2;page++){
 var r=query.GetMappingItems(project.ProjectId,"All",null,null,null,null,null,page,200);
 Check(r.Success,"actual historical row read page "+page);
 hd.AddRange(JsonSerializer.SerializeToElement(r.Data,new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase}).GetProperty("items").EnumerateArray().Select(x=>x.Clone()));
}
Check(hd.Count==240,"all 240 historical rows");
var counts=new Dictionary<string,int>();
foreach(var c in cases){
 var a=rows.Single(x=>x.ItemName==c.Name).ArithmeticReview!;
 var h=hd.Single(x=>x.GetProperty("itemName").GetString()==c.Name).GetProperty("arithmeticReview").GetProperty("status").GetString();
 Check(a.Status==c.Expected&&h==c.Expected,"both read paths "+c.Name);
 counts[c.Expected]=counts.GetValueOrDefault(c.Expected)+1;
}
var first=await db.FinalBidItems.SingleAsync(x=>x.ItemName=="測試工項0");
var old=first.SourceEvidenceJson;
var update=final.UpdateBidItemData(first.FinalBidItemId,first.ItemName,first.Qty+1,first.UnitPrice,first.Unit,"fixture");
Check(update.Success,"actual manual change "+update.ErrorMessage);
db.ChangeTracker.Clear();first=await db.FinalBidItems.SingleAsync(x=>x.FinalBidItemId==first.FinalBidItemId);
Check(first.SourceEvidenceJson==old&&BidArithmeticReview.Evaluate(old,first.RowNumber,first.Unit,first.Qty,first.UnitPrice,first.Amount).Reason=="ValuesChangedSinceImport","manual edit preserves snapshot and abstains");
Check(BidArithmeticReview.Evaluate(null,2,"kg",1,1,1).Reason=="MissingEvidence","legacy unknown");
Check(BidArithmeticReview.Evaluate("{}",2,"kg",1,1,1).Reason=="InvalidEvidence","invalid evidence");
Check(BidArithmeticReview.Evaluate(old,999,"kg",10,3,30).Status=="NotEvaluated","different row not evaluated");
using(var doc=JsonDocument.Parse(old!)){
 var converted=old!.Replace("WorkbookCells","ConvertedValuesOnly");
 Check(BidArithmeticReview.Evaluate(converted,2,"kg",10,3,30).Reason=="UnsupportedSource","converted values not formula proof");
}
Check(await db.HistoricalTransactions.CountAsync()==0&&await db.AnalysisRuns.CountAsync()==0,"read-only arithmetic review no history or analysis-run writes");
var result=new{checks,counts,eligible=180,unsupported=60,staleDetected=60,staleTotal=60,validFalseFlags=0,validTotal=120,coherentNotDetected=60};
File.WriteAllText("e03-r11-arithmetic-review.json",JsonSerializer.Serialize(result));
Console.WriteLine("R11 COMPLETE "+JsonSerializer.Serialize(result));
