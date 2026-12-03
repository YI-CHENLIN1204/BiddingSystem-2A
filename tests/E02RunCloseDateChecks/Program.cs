using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=e02_run_close_fixture;Username=e02_run_close_fixture;Password=e02_run_close_fixture";
using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException("FAIL: " + name);
    checks++;
    Console.WriteLine("PASS: " + name);
}
Check(await db.Database.EnsureCreatedAsync(), "fresh isolated database");
var now = DateTime.SpecifyKind(HistoricalCloseDatePolicy.TodayTaiwan,DateTimeKind.Utc);
var kg = new UnitMaster { UnitName="kg",UnitCategory=new UnitCategory {CategoryName="重量",AllowConversion=true},IsBaseUnit=true,ToBaseFactor=1,IsActive=true };
var material = new MaterialMaster {MaterialName="鋼筋",UnitMaster=kg,MaterialCategory=new MaterialCategory{CategoryName="結構體工程"},IsActive=true};
var category = new DetectionCategory {MajorCategoryName="結構體工程",DetectionCategoryName="鋼筋",UnitMaster=kg};
db.AddRange(material,category);
db.EstimationSettings.Add(new EstimationSetting { SettingsId=1,TopK=8,MinimumSampleCount=5,LowerQuantile=.15m,MedianQuantile=.5m,UpperQuantile=.85m,SimilarityExponent=1,TimeHalfLifeYears=3,
    MinimumSimilarityScore=0,StructureWeight=25,AreaWeight=30,SiteAreaWeight=10,FloorWeight=15,YearWeight=10,CityWeight=10,AreaDifferenceCutoffRatio=1,SiteAreaDifferenceCutoffRatio=1,GroundFloorPenaltyRatio=.1m,BasementFloorPenaltyRatio=.15m,YearDifferenceCutoffYears=20,UpdatedAt=now });
await db.SaveChangesAsync();
db.Add(new DetectionCategoryMaterialMap {MaterialId=material.MaterialId,DetectionCategoryId=category.DetectionCategoryId,CreatedAt=now,UpdatedAt=now});
async Task<int> Add(string label,DateTime? start,DateTime? close,DateTime? approved,decimal quantity,string status="Approved",bool deleted=false)
{
    var project=new ProjectMaster{ProjectName=label,ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,StartDate=start,CloseDate=close,HistoryStatus=status,HistoryApprovedAt=approved,IsDeleted=deleted};
    db.Add(project); await db.SaveChangesAsync();
    var line=new FinalBidItem{ProjectMasterId=project.ProjectId,SourceFileName="synthetic.xlsx",ItemName="鋼筋材料",Category1="結構體工程",Qty=quantity,Unit="kg",UnitPrice=30,Amount=quantity*30,MaterialId=material.MaterialId,CreatedAt=approved??now,UpdatedAt=approved??now};
    db.Add(line); await db.SaveChangesAsync();
    db.Add(new HistoricalTransaction{ProjectMasterId=project.ProjectId,MaterialId=material.MaterialId,FinalBidItemId=line.FinalBidItemId,ActualQuantity=quantity,TransactionDate=approved??now});
    db.Add(new FinalBidItem{ProjectMasterId=project.ProjectId,SourceFileName="synthetic.xlsx",ItemName="鋼筋綁紮工資",Category1="結構體工程",Qty=quantity,Unit="kg",UnitPrice=8,Amount=quantity*8,CreatedAt=approved??now,UpdatedAt=approved??now});
    await db.SaveChangesAsync();
    return project.ProjectId;
}

var prior=new List<int>();
for(int i=0;i<5;i++) prior.Add(await Add("prior-"+i,null,now.AddYears(-1),now.AddMonths(-6),1000));
prior.Add(await Add("unknown-close",now.AddYears(-4),null,now.AddMonths(-6),1000));
await Add("late",now.AddYears(-4),now.AddYears(-1),now.AddDays(1),9000);
var ac=new AnalysisCase{CaseName="fixture",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=new DateTime(2000,1,1),CreatedAt=now,UpdatedAt=now};
var version=new AnalysisBidVersion{AnalysisCase=ac,VersionNo=1,SourceType="Upload",IsCurrent=true,CreatedAt=now};
version.Items.Add(new AnalysisBidItem{ItemName="竹節鋼筋 SD420",MajorCategory="結構體工程",SourceCategory1="結構體工程",Unit="kg",Quantity=1000,UnitPrice=30,Amount=30000});
version.Items.Add(new AnalysisBidItem{ItemName="鋼筋綁紮工資",MajorCategory="結構體工程",SourceCategory1="結構體工程",Unit="kg",Quantity=1000,UnitPrice=8,Amount=8000});
db.Add(version);await db.SaveChangesAsync();
var saved=new AnalysisRun{AnalysisBidVersionId=version.AnalysisBidVersionId,RunType="Quantity",Status="Completed",ResultJson="{\"legacyFixture\":true}",CreatedAt=now.AddDays(-1)};
db.Add(saved);await db.SaveChangesAsync();
var audit=new AuditLogService(db);var settings=new EstimationSettingsService(db,audit);
var sim=new ProjectSimilarityService(db,settings);var units=new UnitConversionService(db);
var q=new DetectionCategoryRangeService(db,sim,settings,units);var p=new MajorCategoryPriceRangeService(db,sim,settings);
var service=new AnalysisCaseService(db,null!,new TwoAPreprocessService(units),new TwoAQuantityAnalysisService(db,q,units),p,audit);
var qr=await service.RunQuantityAnalysisAsync(ac.AnalysisCaseId,version.AnalysisBidVersionId,null);
Check(qr.Success,"new quantity run");
var pr=await service.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,version.AnalysisBidVersionId,"結構體工程",null);
Check(pr.Success,"new price run");
var js=System.Text.Json.JsonSerializer.SerializeToElement(qr.Data,new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
Check(js.GetProperty("asOfDate").GetDateTime().Date==now.Date,"quantity response as-of matches Taiwan today");
var runs=await db.AnalysisRuns.AsNoTracking().OrderBy(x=>x.AnalysisRunId).ToListAsync();
Check(runs.Count==3&&System.Text.Json.JsonDocument.Parse(runs[0].ResultJson).RootElement.GetProperty("legacyFixture").GetBoolean(),"old run preserved and two new runs saved");
var qdoc=System.Text.Json.JsonDocument.Parse(runs[1].ResultJson);
var item=qdoc.RootElement.GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("detectionCategoryName").GetString()=="鋼筋");
var range=item.GetProperty("range");
Check(item.GetProperty("observedQuantity").GetDecimal()==1000m && range.GetProperty("medianQuantity").GetDecimal()==1000m,"quantity run excludes labor and uses current approved history");
Check(range.GetProperty("references").EnumerateArray().Select(x=>x.GetProperty("projectId").GetInt32()).ToHashSet().SetEquals(prior),"quantity saved references exact six");
var pdoc=System.Text.Json.JsonDocument.Parse(runs[2].ResultJson);
Check(pdoc.RootElement.GetProperty("observedAmount").GetDecimal()==38000m&&pdoc.RootElement.GetProperty("medianAmount").GetDecimal()==38000m,"price run includes labor and uses current approved history");
Check(pdoc.RootElement.GetProperty("references").EnumerateArray().Select(x=>x.GetProperty("projectId").GetInt32()).ToHashSet().SetEquals(prior),"price saved references exact six");
Check((await db.AnalysisCases.AsNoTracking().SingleAsync()).ProjectDate==new DateTime(2000,1,1),"original case date not rewritten");
Console.WriteLine($"ANALYSIS RUN CLOSE DATE PASS {checks}");
