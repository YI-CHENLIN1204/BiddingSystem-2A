using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Diagnostic, not a fix or engineering accuracy test. Dedicated disposable CI DB.
const string conn = "Host=127.0.0.1;Port=5432;Database=e02_asof_fixture;Username=e02_asof_fixture;Password=e02_asof_fixture";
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
async Task<int> Add(string label,DateTime start,DateTime? approved,decimal quantity)
{
    var project=new ProjectMaster{ProjectName=label,ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,StartDate=start,HistoryStatus="Approved",HistoryApprovedAt=approved};
    db.Add(project); await db.SaveChangesAsync();
    var line=new FinalBidItem{ProjectMasterId=project.ProjectId,SourceFileName="synthetic.xlsx",ItemName="鋼筋材料",Category1="結構體工程",Qty=quantity,Unit="kg",UnitPrice=30,Amount=quantity*30,MaterialId=material.MaterialId,CreatedAt=approved??now,UpdatedAt=approved??now};
    db.Add(line); await db.SaveChangesAsync();
    db.Add(new HistoricalTransaction{ProjectMasterId=project.ProjectId,MaterialId=material.MaterialId,FinalBidItemId=line.FinalBidItemId,ActualQuantity=quantity,TransactionDate=approved??now});
    db.Add(new FinalBidItem{ProjectMasterId=project.ProjectId,SourceFileName="synthetic.xlsx",ItemName="鋼筋綁紮工資",Category1="結構體工程",Qty=quantity,Unit="kg",UnitPrice=8,Amount=quantity*8,CreatedAt=approved??now,UpdatedAt=approved??now});
    await db.SaveChangesAsync();
    return project.ProjectId;
}
var prior=new List<int>();
for(int i=0;i<5;i++) prior.Add(await Add("prior-"+i,now.AddYears(-1),now.AddMonths(-6),1000));
int future=await Add("future-start",now.AddYears(1),now.AddYears(2),9000);
int late=await Add("prior-start-late-approval",now.AddYears(-1),now.AddMonths(1),9000);
int unknown=await Add("unknown-approval",now.AddYears(-1),null,9000);
db.ChangeTracker.Clear();
var settings=new EstimationSettingsService(db,new AuditLogService(db));
var similarity=new ProjectSimilarityService(db,settings);
var units=new UnitConversionService(db);
var quantityService=new DetectionCategoryRangeService(db,similarity,settings,units);
var priceService=new MajorCategoryPriceRangeService(db,similarity,settings);
var target=new ProjectSimilarityTargetDto{ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=now};
async Task<(DetectionCategoryRangeResultDto Q,MajorCategoryPriceRangeResultDto P)> Read()
{
    var qr=await quantityService.EstimateAsync(category.DetectionCategoryId,new DetectionCategoryRangeRequest{Target=target,TopCount=8});
    var pr=await priceService.EstimateAsync(new MajorCategoryPriceRangeRequest{Target=target,MajorCategory="結構體工程",TopCount=8});
    if(!qr.Success || qr.Data is not DetectionCategoryRangeResultDto q || !pr.Success || pr.Data is not MajorCategoryPriceRangeResultDto p)
        throw new InvalidOperationException("Service response failed");
    return (q,p);
}
var mixed=await Read();
var all=prior.Concat(new[]{future,late,unknown}).ToHashSet();
Check(mixed.Q.HasEnoughSamples && mixed.Q.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(all),"quantity current reference set includes all eight");
Check(mixed.P.HasEnoughSamples && mixed.P.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(all),"price current reference set includes all eight");
foreach(var (id,label) in new[]{(future,"future start"),(late,"late approval"),(unknown,"unknown approval")})
{
    Check(mixed.Q.References.Any(x=>x.ProjectId==id),"quantity observed inclusion: "+label);
    Check(mixed.P.References.Any(x=>x.ProjectId==id),"price observed inclusion: "+label);
}
Check(mixed.Q.UpperQuantity==9000m,"quantity upper endpoint affected by as-of-ineligible references");
Check(mixed.P.UpperAmount==342000m,"price upper endpoint includes material and labor of as-of-ineligible references");
// Counterfactual removal of the three projects by draft status, only in this disposable DB.
// This is NOT a time-policy implementation; it isolates the numerical effect of eligibility.
var excluded=new[]{future,late,unknown};
await db.ProjectMasters.Where(x=>excluded.Contains(x.ProjectId)).ExecuteUpdateAsync(x=>x.SetProperty(p=>p.HistoryStatus,"Draft"));
var clean=await Read();
Check(clean.Q.ReferenceProjectCount==5 && clean.Q.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(prior),"quantity counterfactual exact reference set");
Check(clean.P.ReferenceProjectCount==5 && clean.P.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(prior),"price counterfactual exact reference set");
Check(clean.Q.LowerQuantity==1000m && clean.Q.MedianQuantity==1000m && clean.Q.UpperQuantity==1000m,"quantity counterfactual known endpoints");
Check(clean.P.LowerAmount==38000m && clean.P.MedianAmount==38000m && clean.P.UpperAmount==38000m,"price counterfactual known endpoints including labor");
Console.WriteLine($"ASOF_DIAGNOSTIC: quantity {mixed.Q.LowerQuantity}/{mixed.Q.MedianQuantity}/{mixed.Q.UpperQuantity} -> {clean.Q.LowerQuantity}/{clean.Q.MedianQuantity}/{clean.Q.UpperQuantity}; price {mixed.P.LowerAmount}/{mixed.P.MedianAmount}/{mixed.P.UpperAmount} -> {clean.P.LowerAmount}/{clean.P.MedianAmount}/{clean.P.UpperAmount}");
Console.WriteLine($"DIAGNOSTIC CHECKS PASS {checks}; strict as-of eligibility NOT satisfied by current services; no product fix.");
