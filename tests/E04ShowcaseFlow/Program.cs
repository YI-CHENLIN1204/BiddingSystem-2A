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
byte[] Workbook(string tag,decimal factor)
{
 using var book=new XLWorkbook();
 var sheet=book.Worksheets.Add("結構體工程");
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
 for(int i=0;i<headers.Length;i++)sheet.Cell(1,i+1).Value=headers[i];
 var lines=new[]{("竹節鋼筋","SD420","kg",1000m,30m),("鋼筋綁紮工資","","kg",1000m,8m),("預拌混凝土","3000psi","m3",100m,2500m),("混凝土澆置工資","","m3",100m,600m)};
 for(int i=0;i<lines.Length;i++){
   var (name,spec,unit,qty,rate)=lines[i];int row=i+2;
   sheet.Cell(row,1).Value=(i+1).ToString();sheet.Cell(row,2).Value=name;sheet.Cell(row,3).Value=spec;
   sheet.Cell(row,4).Value=unit;sheet.Cell(row,5).Value=qty*factor;sheet.Cell(row,6).Value=rate;
   sheet.Cell(row,7).Value=qty*factor*rate;sheet.Cell(row,8).Value="結構體工程";
 }
 book.Worksheets.Add("fixture metadata").Cell(1,1).Value=tag;
 using var ms=new MemoryStream();book.SaveAs(ms);return ms.ToArray();
}
var today=HistoricalCloseDatePolicy.TodayTaiwan;
var refs=new List<int>();
for(int i=0;i<5;i++){
 var req=new FinalBidImportRequest{ExcelBytes=Workbook("history-"+i,1),FileName="history-"+i+".xlsx",ProjectName="history-"+i,ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
 var res=importer.Import(req,"fixture");Check(res.Success,"history Excel import "+i+": "+res.ErrorMessage);
 var p=await db.ProjectMasters.SingleAsync(x=>x.ProjectName==req.ProjectName);refs.Add(p.ProjectId);
 Check(p.HistoryStatus=="Draft"&&p.StartDate==null&&p.CloseDate==today.AddYears(-1),"draft metadata "+i);
}
Check(await db.FinalBidItems.CountAsync()==20&&!await db.HistoricalTransactions.AnyAsync(),"20 imported lines, no draft quantity history");
foreach(var id in refs){
 var rows=await db.FinalBidItems.Where(x=>x.ProjectMasterId==id).ToListAsync();
 Check(rows.Count==4&&rows.Sum(x=>x.Amount)==348000m,"source amount conservation "+id);
 foreach(var row in rows){
  if(row.ItemName.Contains("工資")){
    var exclude=final.ExcludeQuantityHistory(row.FinalBidItemId,"fixture");Check(exclude.Success,"labor quantity exclusion "+row.FinalBidItemId+": "+exclude.ErrorMessage);
  }else{
    var m=row.ItemName.Contains("鋼筋")?material:concrete;
    var map=mapping.UpdateMaterialMapping(row.FinalBidItemId,m.MaterialId,"fixture");Check(map.Success,"manual material "+row.FinalBidItemId+": "+map.ErrorMessage);
  }
 }
 Check(!await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted),"manual Draft not yet history "+id);
 var publish=await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid());Check(publish.Success,"actual publish "+id+": "+publish.ErrorMessage);
 var tx=await db.HistoricalTransactions.Where(x=>x.ProjectMasterId==id&&!x.IsDeleted).ToListAsync();
 Check(tx.Count==2&&tx.Single(x=>x.MaterialId==material.MaterialId).ActualQuantity==1000m&&tx.Single(x=>x.MaterialId==concrete.MaterialId).ActualQuantity==100m,"published quantities exact, no labor "+id);
}
Check(await db.ProjectMasters.CountAsync(x=>x.HistoryStatus=="Approved")==5&&await db.FinalBidItems.CountAsync(x=>x.MappingStatus=="Manual")==10,"five approved, ten manual lines");
var metadata=new AnalysisCaseMetadataRequest{CaseName="showcase fixture",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today};
var created=await analysis.CreateFromUploadAsync(metadata,Workbook("target-normal",1),"target-normal.xlsx",null,"fixture",CancellationToken.None,["結構體工程"]);
Check(created.Success,"actual target Excel upload: "+created.ErrorMessage);
var ac=await db.AnalysisCases.SingleAsync();var v=await db.AnalysisBidVersions.SingleAsync();
Check(await db.AnalysisBidItems.CountAsync()==4&&await db.HistoricalTransactions.CountAsync(x=>!x.IsDeleted)==10,"target isolated from history");
async Task<(JsonElement q,JsonElement p)> Run(long versionId){
 var qr=await analysis.RunQuantityAnalysisAsync(ac.AnalysisCaseId,versionId,null);
 Check(qr.Success,"actual quantity run "+versionId+": "+qr.ErrorMessage);
 var pr=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,versionId,"結構體工程",null);
 Check(pr.Success,"actual price run "+versionId+": "+pr.ErrorMessage);
 var runs=await db.AnalysisRuns.AsNoTracking().Where(x=>x.AnalysisBidVersionId==versionId).OrderByDescending(x=>x.AnalysisRunId).Take(2).ToListAsync();
 return (JsonDocument.Parse(runs.Single(x=>x.RunType=="Quantity").ResultJson).RootElement.Clone(),JsonDocument.Parse(runs.Single(x=>x.RunType=="MajorPrice"||x.RunType=="Price").ResultJson).RootElement.Clone());
}
var gray=await Run(v.AnalysisBidVersionId);
Check(gray.q.GetProperty("items").EnumerateArray().Count()==2&&gray.q.GetProperty("items").EnumerateArray().All(x=>x.GetProperty("trafficLight").GetString()=="Gray")&&gray.p.GetProperty("trafficLight").GetString()=="Gray","same-day approval excluded; gray");
var grayRuns=await db.AnalysisRuns.AsNoTracking().ToDictionaryAsync(x=>x.AnalysisRunId,x=>x.ResultJson);
// Simulate the next day's eligibility by moving only approval timestamps in the disposable DB.
// Actual publish was performed above and the same-day gray behavior was verified first.
await db.ProjectMasters.ExecuteUpdateAsync(x=>x.SetProperty(y=>y.HistoryApprovedAt,HistoricalCloseDatePolicy.ApprovalCutoffUtc(today).AddDays(-1)));
db.ChangeTracker.Clear();
var normal=await Run(v.AnalysisBidVersionId);
void Validate((JsonElement q,JsonElement p) result,decimal factor,string light){
 var items=result.q.GetProperty("items").EnumerateArray().ToArray();
 Check(items.Length==2,"two quantity scopes");
 foreach(var item in items){
  var name=item.GetProperty("detectionCategoryName").GetString();decimal expected=name=="鋼筋"?1000m:name=="混凝土"?100m:throw new Exception("unknown scope");
  var range=item.GetProperty("range");
  Check(item.GetProperty("observedQuantity").GetDecimal()==expected*factor&&range.GetProperty("medianQuantity").GetDecimal()==expected&&item.GetProperty("trafficLight").GetString()==light,"quantity "+name+" "+light);
  Check(range.GetProperty("references").EnumerateArray().Select(x=>x.GetProperty("projectId").GetInt32()).ToHashSet().SetEquals(refs),"quantity references "+name);
 }
 Check(result.p.GetProperty("observedAmount").GetDecimal()==348000m*factor&&result.p.GetProperty("medianAmount").GetDecimal()==348000m&&result.p.GetProperty("trafficLight").GetString()==light,"price incl labor "+light);
 Check(result.p.GetProperty("references").EnumerateArray().Select(x=>x.GetProperty("projectId").GetInt32()).ToHashSet().SetEquals(refs),"price references");
}
Validate(normal,1,"Green");
var added=await analysis.AddVersionFromUploadAsync(ac.AnalysisCaseId,Workbook("target-high",1.5m),"target-high.xlsx",null,"fixture",CancellationToken.None,["結構體工程"]);
Check(added.Success,"actual revised Excel upload: "+added.ErrorMessage);
var latest=await db.AnalysisBidVersions.SingleAsync(x=>x.IsCurrent);
Check(latest.VersionNo==2&&latest.AnalysisBidVersionId!=v.AnalysisBidVersionId&&await db.AnalysisBidItems.CountAsync()==8,"old version retained");
Validate(await Run(latest.AnalysisBidVersionId),1.5m,"Red");
var oldRuns=await db.AnalysisRuns.AsNoTracking().ToDictionaryAsync(x=>x.AnalysisRunId,x=>x.ResultJson);
Check(oldRuns.Count==6&&grayRuns.All(x=>oldRuns[x.Key]==x.Value),"six persisted runs including unchanged original gray");
Check(await db.ProjectMasters.CountAsync()==5&&await db.FinalBidItems.CountAsync()==20&&await db.HistoricalTransactions.CountAsync(x=>!x.IsDeleted)==10,"no target leakage or history mutation by estimates");
Console.WriteLine($"E04 SHOWCASE SERVICE FLOW PASS {checks}; synthetic XLSX, actual service methods, simulated prior approval timestamps, not HTTP/UI or real accuracy");
