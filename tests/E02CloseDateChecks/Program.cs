using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=e02_close_fixture;Username=e02_close_fixture;Password=e02_close_fixture";
using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException("FAIL: " + name);
    checks++;
    Console.WriteLine("PASS: " + name);
}
Check(await db.Database.EnsureCreatedAsync(), "fresh isolated database");
var now = new DateTime(2025,1,1,0,0,0,DateTimeKind.Utc);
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
for(int i=0;i<5;i++)
    prior.Add(await Add("prior-"+i,i==0?null:now.AddYears(-10-i),now.AddYears(-1),now.AddMonths(-6),1000));
int self=await Add("target-self",now.AddYears(-2),now.AddMonths(-3),now.AddMonths(-2),9000);
int future=await Add("future-close",now.AddYears(-4),now.AddDays(1),now.AddMonths(-1),9000);
int same=await Add("same-day-close",now.AddYears(-3),now,now.AddMonths(-1),9000);
int late=await Add("late-approval",now.AddYears(-2),now.AddMonths(-2),now.AddMonths(1),9000);
int unknown=await Add("unknown-close",now.AddYears(-3),null,now.AddMonths(-1),9000);
int unknownApproval=await Add("unknown-approval",now.AddYears(-3),now.AddMonths(-2),null,9000);
int draft=await Add("draft",now.AddYears(-3),now.AddMonths(-2),now.AddMonths(-1),9000,"Draft");
int deleted=await Add("deleted",now.AddYears(-3),now.AddMonths(-2),now.AddMonths(-1),9000,deleted:true);
int sameDayApproval=await Add("Taiwan midnight approval",now.AddYears(-3),now.AddMonths(-2),now.AddHours(-8),9000);
db.ChangeTracker.Clear();
var settings=new EstimationSettingsService(db,new AuditLogService(db));
var similarity=new ProjectSimilarityService(db,settings);
var units=new UnitConversionService(db);
var quantityService=new DetectionCategoryRangeService(db,similarity,settings,units);
var priceService=new MajorCategoryPriceRangeService(db,similarity,settings);
var target=new ProjectSimilarityTargetDto{ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=now,UseCloseDate=true,ExcludeProjectId=self};
var scored=await similarity.GetScoredCandidateProjectsAsync(target);
Check(scored.Select(x=>x.ProjectId).ToHashSet().SetEquals(prior),"exact closure eligible set");
Check(scored.All(x=>x.ProjectYear==2024),"year score uses close year even when start missing");
Check(scored.Select(x=>x.SimilarityScore).Distinct().Count()==1,"start date does not affect score");
Check(scored.All(x=>Math.Abs(x.YearScore-9.5)<0.000001),"one-year score exact");
async Task<(DetectionCategoryRangeResultDto Q,MajorCategoryPriceRangeResultDto P)> Read()
{
    var qr=await quantityService.EstimateAsync(category.DetectionCategoryId,new DetectionCategoryRangeRequest{Target=target,TopCount=8});
    var pr=await priceService.EstimateAsync(new MajorCategoryPriceRangeRequest{Target=target,MajorCategory="結構體工程",TopCount=8});
    if(!qr.Success || qr.Data is not DetectionCategoryRangeResultDto q || !pr.Success || pr.Data is not MajorCategoryPriceRangeResultDto p)
        throw new InvalidOperationException("Service response failed");
    return (q,p);
}
var clean=await Read();
Check(clean.Q.HasEnoughSamples && clean.Q.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(prior),"quantity exact eligible cohort");
Check(clean.P.HasEnoughSamples && clean.P.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(prior),"price exact eligible cohort");
Check(clean.Q.LowerQuantity==1000m && clean.Q.MedianQuantity==1000m && clean.Q.UpperQuantity==1000m,"quantity known endpoints");
Check(clean.P.LowerAmount==38000m && clean.P.MedianAmount==38000m && clean.P.UpperAmount==38000m,"price known endpoints incl labor");
Check(clean.Q.References.All(x=>x.ProjectDate.Date==now.AddYears(-1).Date),"quantity reference date is closure date");
Check(clean.P.References.All(x=>x.ProjectDate.Date==now.AddYears(-1).Date),"price reference date is closure date");
double weight=Math.Pow(.5,366.0/365.2425/3);
Check(clean.Q.References.All(x=>Math.Abs((double)x.TimeWeight-weight)<0.0001),"quantity time weight uses closure");
Check(clean.P.References.All(x=>Math.Abs((double)x.TimeWeight-weight)<0.0001),"price time weight uses closure");
await db.ProjectMasters.Where(x=>x.ProjectId==prior[0]).ExecuteUpdateAsync(x=>x.SetProperty(p=>p.CloseDate,(DateTime?)null));
var limited=await Read();
Check(!limited.Q.HasEnoughSamples && limited.Q.ReferenceProjectCount==4 && limited.Q.MedianQuantity==null,"quantity missing date abstains");
Check(!limited.P.HasEnoughSamples && limited.P.ReferenceProjectCount==4 && limited.P.MedianAmount==null,"price missing date abstains");
// Operational mode: approved final bids without closure dates remain usable.
target.UseCloseDate=false;
target.ProjectDate=HistoricalCloseDatePolicy.TodayTaiwan;
var dailyScored=await similarity.GetScoredCandidateProjectsAsync(target);
Check(dailyScored.Any(x=>x.ProjectId==unknown),"daily includes approved unknown closure");
Check(dailyScored.All(x=>x.ProjectId!=draft && x.ProjectId!=deleted && x.ProjectId!=self),"daily excludes draft/deleted/self");
Check(HistoricalCloseDatePolicy.ReferenceDate(target,now.AddYears(-3),null)==now.AddYears(-3),"daily reference remains start date, not fabricated closure");
var daily=await Read();
Check(daily.Q.HasEnoughSamples && daily.P.HasEnoughSamples,"daily quantity and price estimates available");
Check(daily.Q.References.All(x=>x.ProjectId!=draft && x.ProjectId!=deleted && x.ProjectId!=self),"daily quantity excludes draft/deleted/self");
Check(daily.P.References.All(x=>x.ProjectId!=draft && x.ProjectId!=deleted && x.ProjectId!=self),"daily price excludes draft/deleted/self");
Console.WriteLine($"CLOSE DATE ACCEPTANCE PASS {checks}; opt-in research mode only; no historical version reconstruction.");
