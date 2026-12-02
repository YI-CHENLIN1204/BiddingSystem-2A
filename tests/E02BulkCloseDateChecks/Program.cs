using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=e02_bulk_close_fixture;Username=e02_bulk_close_fixture;Password=e02_bulk_close_fixture";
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
var material = new MaterialMaster {MaterialName="結構鋼骨",UnitMaster=kg,MaterialCategory=new MaterialCategory{CategoryName="結構體工程"},IsActive=true};
db.Add(material);
db.EstimationSettings.Add(new EstimationSetting { SettingsId=1,TopK=8,MinimumSampleCount=5,LowerQuantile=.15m,MedianQuantile=.5m,UpperQuantile=.85m,SimilarityExponent=1,TimeHalfLifeYears=3,
    MinimumSimilarityScore=0,StructureWeight=25,AreaWeight=30,SiteAreaWeight=10,FloorWeight=15,YearWeight=10,CityWeight=10,AreaDifferenceCutoffRatio=1,SiteAreaDifferenceCutoffRatio=1,GroundFloorPenaltyRatio=.1m,BasementFloorPenaltyRatio=.15m,YearDifferenceCutoffYears=20,UpdatedAt=now });
await db.SaveChangesAsync();


if (args.Length != 1) throw new ArgumentException("Migration SQL path required");
var old = new ProjectMaster { ProjectName="legacy-preserved",ProjectType="住宅",StructureType="SC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=1,StartDate=now.AddYears(-4),HistoryStatus="Approved",HistoryApprovedAt=now.AddYears(-2) };
db.Add(old); await db.SaveChangesAsync(); int oldId=old.ProjectId;
db.ChangeTracker.Clear();
// Reconstruct the prior schema in the disposable database: only close_date differs.
await db.Database.ExecuteSqlRawAsync("ALTER TABLE public.project_master DROP COLUMN close_date");
var migration=File.ReadAllText(args[0]);
await db.Database.ExecuteSqlRawAsync(migration);
var preserved=await db.ProjectMasters.AsNoTracking().SingleAsync(x=>x.ProjectId==oldId);
Check(preserved.CloseDate==null && preserved.StartDate!.Value.Date==now.AddYears(-4).Date && preserved.ProjectName=="legacy-preserved" && preserved.TotalFloorArea==1000m && preserved.HistoryStatus=="Approved" && preserved.HistoryApprovedAt==now.AddYears(-2),"migration preserves legacy metadata without guessed close date");
await db.ProjectMasters.Where(x=>x.ProjectId==oldId).ExecuteUpdateAsync(x=>x.SetProperty(p=>p.CloseDate,now.AddYears(-1)));
await db.Database.ExecuteSqlRawAsync(migration);
Check((await db.ProjectMasters.AsNoTracking().SingleAsync(x=>x.ProjectId==oldId)).CloseDate!.Value.Date==now.AddYears(-1).Date,"migration idempotence preserves verified date");
await db.ProjectMasters.Where(x=>x.ProjectId==oldId).ExecuteUpdateAsync(x=>x.SetProperty(p=>p.CloseDate,(DateTime?)null));

async Task<int> Add(string label, DateTime? close, DateTime? approved, decimal qty, bool withHistory=true)
{
    var p=new ProjectMaster{ProjectName=label,ProjectType="住宅",StructureType="SC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=1,StartDate=now.AddYears(-3),CloseDate=close,HistoryStatus="Approved",HistoryApprovedAt=approved};
    db.Add(p); await db.SaveChangesAsync();
    var line=new FinalBidItem{ProjectMasterId=p.ProjectId,SourceFileName="synthetic.xlsx",ItemName="結構鋼骨",Category1="結構體工程",Qty=qty/1000,Unit="T",UnitPrice=30000,Amount=qty*30,MaterialId=material.MaterialId,MappingStatus="Manual",CreatedAt=approved??now,UpdatedAt=approved??now};
    db.Add(line); await db.SaveChangesAsync();
    if(withHistory) db.Add(new HistoricalTransaction{ProjectMasterId=p.ProjectId,MaterialId=material.MaterialId,FinalBidItemId=line.FinalBidItemId,ActualQuantity=qty,TransactionDate=approved??now});
    await db.SaveChangesAsync();
    return p.ProjectId;
}
var prior=new List<int>();
for(int i=0;i<5;i++) prior.Add(await Add("prior-"+i,now.AddYears(-1),now.AddMonths(-6),1000,withHistory:i!=0));
int self=await Add("self",now.AddMonths(-2),now.AddMonths(-1),9000);
int future=await Add("future",now.AddDays(1),now.AddMonths(-1),9000);
int late=await Add("late-approval",now.AddMonths(-2),now.AddDays(1),9000);
int unknown=await Add("unknown-close",null,now.AddMonths(-1),9000);
db.ChangeTracker.Clear();
var settings=new EstimationSettingsService(db,new AuditLogService(db));
var similarity=new ProjectSimilarityService(db,settings);
var bulk=new BulkMaterialEstimateService(db,similarity,settings);
var target=new ProjectSimilarityTargetDto{ProjectType="住宅",StructureType="SC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=1,ProjectDate=now,UseCloseDate=true,ExcludeProjectId=self};
var req=new BulkMaterialEstimateRequest{Target=target,ProfileKey="structural-steel",MaterialId=material.MaterialId,TopCount=20,ExcludeProjectId=self};
var result=await bulk.EstimateAsync(req,default);
Check(result.HasEnoughSamples && result.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(prior),"bulk closure mode exact reference set");
Check(result.LowerQuantity==1000m && result.MedianQuantity==1000m && result.UpperQuantity==1000m,"bulk exact quantiles from compatible tonne/kg sources");
Check(result.References.Sum(x=>x.FinalBidOnlyRowCount)==1,"bulk approved final-bid-only fallback preserved");
Check(result.References.All(x=>x.ProjectDate.Date==now.AddYears(-1).Date),"bulk reference date uses close date");
double expected=.995*Math.Pow(.5,366.0/365.2425/3);
Check(result.References.All(x=>Math.Abs((double)x.FinalWeight-expected)<0.0001),"bulk weight uses close year and age");
target.UseCloseDate=false;
var legacy=await bulk.EstimateAsync(req,default);
Check(legacy.HasEnoughSamples && legacy.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(prior.Concat(new[]{future,late,unknown})),"legacy mode retains old reference eligibility after nullable migration");
Check(legacy.References.All(x=>x.ProjectDate.Date==now.AddYears(-3).Date),"legacy mode retains start-date reference");
target.UseCloseDate=true;
await db.ProjectMasters.Where(x=>x.ProjectId==prior[0]).ExecuteUpdateAsync(x=>x.SetProperty(p=>p.CloseDate,(DateTime?)null));
var limited=await bulk.EstimateAsync(req,default);
Check(!limited.HasEnoughSamples && limited.ReferenceProjectCount==4 && limited.MedianQuantity==null,"bulk missing date does not fall back to start date");
Console.WriteLine($"BULK CLOSE MIGRATION PASS {checks}; synthetic database only.");
