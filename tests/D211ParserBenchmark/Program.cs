using System.Globalization;
using ClosedXML.Excel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=d211_fixture;Username=d211_fixture;Password=d211_fixture";
if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") throw new InvalidOperationException("Disposable CI fixture only");
using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException("FAIL: " + name);
    checks++;
    Console.WriteLine("PASS: " + name);
}
Check(await db.Database.EnsureCreatedAsync(), "fresh isolated database");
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


var panel=File.ReadAllLines(args[0]).Skip(1).Where(s=>!string.IsNullOrWhiteSpace(s)).Select(s=>s.Split('\t')).ToArray();
Check(panel.Length==48&&panel.GroupBy(x=>x[0]).Count()==6&&panel.All(x=>x.Length==11),"frozen 48 rows / six cases");
var results=new List<object>();
var options=new JsonSerializerOptions(JsonSerializerDefaults.Web);
decimal Num(string s)=>decimal.Parse(s,CultureInfo.InvariantCulture);
foreach(var group in panel.GroupBy(x=>x[0])){
 var cases=group.ToArray();
 using var book=new XLWorkbook();
 var sheet=book.Worksheets.Add("結構體工程");
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項","備註"];
 // Three distinct column layouts, deliberately no manual column selection.
 int[] columns=group.Key switch {"H" or "K"=>[1,3,4,2,6,5,7,9,8],"I" or "L"=>[2,1,3,4,5,7,6,8,9],_=>[1,2,3,4,5,6,7,8,9]};
 for(int j=0;j<headers.Length;j++)sheet.Cell(1,columns[j]).Value=headers[j];
 foreach(var x in cases){
   int r=int.Parse(x[1])+1;string[] texts=[x[1],x[3],x[4],x[6],"","","","結構體工程",x[5]];
   for(int j=0;j<texts.Length;j++)sheet.Cell(r,columns[j]).Value=texts[j];
   sheet.Cell(r,columns[4]).Value=Num(x[7]);sheet.Cell(r,columns[5]).Value=Num(x[8]);sheet.Cell(r,columns[6]).Value=Num(x[7])*Num(x[8]);
 }
 using var ms=new MemoryStream();book.SaveAs(ms);byte[] bytes=ms.ToArray();
 string tag="D211-"+group.Key, file=tag+".xlsx";
 List<TenderImportRowDto> parsed=[];
 string? fail=null;
 try{parsed=new TenderExcelParser().Parse(new MemoryStream(bytes),file,["結構體工程"]);}catch(InvalidDataException ex){fail=ex.Message;}
 var metadata=new AnalysisCaseMetadataRequest{CaseName=tag,ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=HistoricalCloseDatePolicy.TodayTaiwan};
 var created=await analysis.CreateFromUploadAsync(metadata,bytes,file,null,"fixture",CancellationToken.None,["結構體工程"]);
 JsonElement scoped=default;
 if(created.Success){
   var ac=await db.AnalysisCases.SingleAsync(x=>x.CaseName==tag);
   var v=await db.AnalysisBidVersions.SingleAsync(x=>x.AnalysisCaseId==ac.AnalysisCaseId);
   var scope=await analysis.GetVersionQuantityScopeAsync(ac.AnalysisCaseId,v.AnalysisBidVersionId);
   Check(scope.Success,"actual target service scope "+tag);
   scoped=JsonSerializer.SerializeToElement(scope.Data,options).GetProperty("items");
 }
 else fail=created.ErrorMessage;
 Console.WriteLine($"D211 CASE {group.Key} parsed={parsed.Count} upload={created.Success} failure={fail}");
 foreach(var x in cases){
   int row=int.Parse(x[1])+1;
   var found=parsed.Where(r=>r.RowNumber==row&&r.SheetName=="結構體工程").ToList();
   var actual=found.Count==1?found[0]:null;
   bool[] fields=actual==null?new bool[7]:[actual.ItemName==x[3],actual.Spec==x[4],actual.Unit==x[6],actual.Qty==Num(x[7]),actual.UnitPrice==Num(x[8]),actual.Amount==Num(x[7])*Num(x[8]),actual.ExplicitNote==x[5]];
   var pred=actual==null?null:TenderChargeEvidence.Classify(actual.ItemName,actual.Spec,actual.ExplicitNote,actual.Unit,actual.Qty);
   JsonElement sc=default;
   if(scoped.ValueKind==JsonValueKind.Array)sc=scoped.EnumerateArray().SingleOrDefault(z=>z.GetProperty("rowNumber").GetInt32()==row);
   string? Value(string k)=>sc.ValueKind==JsonValueKind.Object&&sc.TryGetProperty(k,out var t)&&t.ValueKind==JsonValueKind.String?t.GetString():null;
   decimal? n=sc.ValueKind==JsonValueKind.Object&&sc.GetProperty("normalizedQuantity").ValueKind==JsonValueKind.Number?sc.GetProperty("normalizedQuantity").GetDecimal():null;
   results.Add(new {Case=x[0],Line=x[1],Family=x[2],Name=x[3],Spec=x[4],Note=x[5],Unit=x[6],Qty=Num(x[7]),Rate=Num(x[8]),Charge=x[9],Truth=x[10],
       Fields=fields,Found=actual!=null,PredCharge=pred?.Charge,Reason=pred?.Reason,PreviewCandidate=actual==null?null:TenderImportInspectionService.ClassifyQuantityCandidate(actual.ItemName,actual.Spec),ReviewOptions=actual==null?Array.Empty<string>():TargetQuantityReview.Options(actual),Status=Value("status")??"Blocked",Detection=Value("detectionCategory"),Normalized=n,UnitStatus=Value("unitNormalizationStatus")});
 }
}
Check(results.Count==48,"all frozen rows counted including failures");
Check(!await db.AnalysisRuns.AnyAsync(),"benchmark never invokes estimator");
File.WriteAllText(args[1],JsonSerializer.Serialize(results,options));
Console.WriteLine("D211 BENCHMARK EXECUTED "+checks);
