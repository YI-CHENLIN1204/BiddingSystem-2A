using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=d080_fixture;Username=d080_fixture;Password=d080_fixture";
if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") throw new Exception("Disposable CI only");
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
var today=HistoricalCloseDatePolicy.TodayTaiwan;
var approved=HistoricalCloseDatePolicy.ApprovalCutoffUtc(today).AddDays(-2);
var fixture=new (string Name,decimal? Amount,decimal? Qty,decimal? Rate)[]{
 ("explicit",100,10,10),("explicit zero",0,10,30),("signed", -10,null,null),("fallback",null,10,2)
};
var missing=(Name:"unpriced",Amount:(decimal?)null,Qty:(decimal?)10,Rate:(decimal?)null);
var histories=new List<ProjectMaster>();
for(int i=0;i<6;i++){
 var h=new ProjectMaster{ProjectName="D080 synthetic "+i,ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,CloseDate=today.AddYears(-1),HistoryStatus="Approved",HistoryApprovedAt=approved};
 db.Add(h);await db.SaveChangesAsync();histories.Add(h);
 foreach(var f in fixture)db.Add(new FinalBidItem{ProjectMasterId=h.ProjectId,SourceFileName="synthetic",Category1="結構體工程",ItemName=f.Name,Amount=f.Amount,Qty=f.Qty,UnitPrice=f.Rate,CreatedAt=now,UpdatedAt=now});
 // A missing price in ignored or unrelated rows must not invalidate this scope.
 db.Add(new FinalBidItem{ProjectMasterId=h.ProjectId,SourceFileName="synthetic",Category1="結構體工程",ItemName="ignored",IsIgnored=true,CreatedAt=now,UpdatedAt=now});
 db.Add(new FinalBidItem{ProjectMasterId=h.ProjectId,SourceFileName="synthetic",Category1="門窗工程",ItemName="unrelated",CreatedAt=now,UpdatedAt=now});
 if(i==5)db.Add(new FinalBidItem{ProjectMasterId=h.ProjectId,SourceFileName="synthetic",Category1="結構體工程",ItemName=missing.Name,Qty=missing.Qty,CreatedAt=now,UpdatedAt=now});
 await db.SaveChangesAsync();
}
var target=new ProjectSimilarityTargetDto{ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today,UseCloseDate=true};
async Task<MajorCategoryPriceRangeResultDto> Estimate(){
 var x=await ps.EstimateAsync(new MajorCategoryPriceRangeRequest{Target=target,MajorCategory="結構體工程",ObservedAmount=110,TopCount=8});
 Check(x.Success&&x.Data is MajorCategoryPriceRangeResultDto,"estimator response");
 return (MajorCategoryPriceRangeResultDto)x.Data!;
}
async Task<int> Ready(){
 var x=await ps.GetReadinessAsync();Check(x.Success,"readiness response");
 return JsonSerializer.SerializeToElement(x.Data).GetProperty("availableProjectCount").GetInt32();
}
Check(await Ready()==5,"readiness excludes incomplete sixth history");
var estimate=await Estimate();
Check(estimate.AvailableProjectCount==5&&estimate.References.Count==5&&!estimate.References.Any(x=>x.ProjectId==histories[5].ProjectId),"reference excludes incomplete sixth history");
Check(estimate.References.All(x=>x.TotalAmount==110)&&estimate.MedianAmount==110&&estimate.TrafficLight=="Green","signed zero and fallback retained");
var ac=new AnalysisCase{CaseName="D080 target",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today,CreatedAt=now,UpdatedAt=now};
db.Add(ac);await db.SaveChangesAsync();
var version=new AnalysisBidVersion{AnalysisCaseId=ac.AnalysisCaseId,VersionNo=1,SourceType="Excel",IsCurrent=true,CreatedAt=now};
db.Add(version);await db.SaveChangesAsync();
foreach(var f in fixture)db.Add(new AnalysisBidItem{AnalysisBidVersionId=version.AnalysisBidVersionId,MajorCategory="結構體工程",ItemName=f.Name,Amount=f.Amount,Quantity=f.Qty,UnitPrice=f.Rate});
db.Add(new AnalysisBidItem{AnalysisBidVersionId=version.AnalysisBidVersionId,MajorCategory="門窗工程",ItemName="unrelated"});
await db.SaveChangesAsync();
var ok=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,version.AnalysisBidVersionId,"結構體工程",8);
Check(ok.Success,"complete target run");
var saved=await db.AnalysisRuns.AsNoTracking().SingleAsync();
using var json=JsonDocument.Parse(saved.ResultJson);
Check(json.RootElement.GetProperty("observedAmount").GetDecimal()==110&&json.RootElement.GetProperty("trafficLight").GetString()=="Green","saved complete run price 110 green");
var unpriced=new AnalysisBidItem{AnalysisBidVersionId=version.AnalysisBidVersionId,MajorCategory="結構體工程",ItemName=missing.Name,Quantity=missing.Qty};
db.Add(unpriced);await db.SaveChangesAsync();db.ChangeTracker.Clear();
var bad=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,version.AnalysisBidVersionId,"結構體工程",8);
Check(!bad.Success&&bad.ErrorMessage!.Contains("1 筆明細缺少可採計金額"),"partial target rejected with explicit missing count");
Check(await db.AnalysisRuns.CountAsync()==1,"no false completed run");
Check((await db.AnalysisRuns.AsNoTracking().SingleAsync()).ResultJson==saved.ResultJson,"prior run snapshot unchanged");
var row=await db.AnalysisBidItems.SingleAsync(x=>x.AnalysisBidItemId==unpriced.AnalysisBidItemId);row.UnitPrice=1;await db.SaveChangesAsync();db.ChangeTracker.Clear();
var restored=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,version.AnalysisBidVersionId,"結構體工程",8);
Check(restored.Success&&await db.AnalysisRuns.CountAsync()==2,"resolved target permits new run");
var after=await db.AnalysisRuns.AsNoTracking().OrderByDescending(x=>x.AnalysisRunId).FirstAsync();using var json2=JsonDocument.Parse(after.ResultJson);
Check(json2.RootElement.GetProperty("observedAmount").GetDecimal()==120,"restored target fallback total");
db.Add(new FinalBidItem{ProjectMasterId=histories[0].ProjectId,SourceFileName="synthetic",Category1="結構體工程",ItemName="new missing",CreatedAt=now,UpdatedAt=now});await db.SaveChangesAsync();db.ChangeTracker.Clear();
Check(await Ready()==4,"readiness reflects four complete histories");
var insufficient=await Estimate();
Check(insufficient.AvailableProjectCount==4&&insufficient.TrafficLight=="Gray"&&!insufficient.HasEnoughSamples,"four references cannot classify");
Check(await db.HistoricalTransactions.CountAsync()==0,"price changes do not write material transactions");
Console.WriteLine("D080 PASS "+checks);
