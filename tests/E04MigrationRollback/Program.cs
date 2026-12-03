using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;

const string conn="Host=127.0.0.1;Port=5432;Database=e04_migration_fixture;Username=e04_migration_fixture;Password=e04_migration_fixture";
using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
void Check(bool ok,string label){if(!ok)throw new Exception("FAIL: "+label);Console.WriteLine("PASS: "+label);}
var now=new DateTime(2025,1,1,0,0,0,DateTimeKind.Utc);
var mode=args.Single();
if(mode=="seed"){
 Check(await db.Database.EnsureCreatedAsync(),"actual frozen legacy EF schema");
 var kg=new UnitMaster{UnitName="kg",UnitCategory=new UnitCategory{CategoryName="重量",AllowConversion=true},IsBaseUnit=true,ToBaseFactor=1,IsActive=true};
 var m=new MaterialMaster{MaterialName="鋼筋",UnitMaster=kg,MaterialCategory=new MaterialCategory{CategoryName="結構體工程"},IsActive=true};
 var category=new DetectionCategory{MajorCategoryName="結構體工程",DetectionCategoryName="鋼筋",UnitMaster=kg,IsActive=true};
 db.AddRange(m,category);
 db.EstimationSettings.Add(new EstimationSetting{SettingsId=1,TopK=8,MinimumSampleCount=5,LowerQuantile=.15m,MedianQuantile=.5m,UpperQuantile=.85m,SimilarityExponent=1,TimeHalfLifeYears=3,MinimumSimilarityScore=0,StructureWeight=25,AreaWeight=30,SiteAreaWeight=10,FloorWeight=15,YearWeight=10,CityWeight=10,AreaDifferenceCutoffRatio=1,SiteAreaDifferenceCutoffRatio=1,GroundFloorPenaltyRatio=.1m,BasementFloorPenaltyRatio=.15m,YearDifferenceCutoffYears=20,UpdatedAt=now});
 await db.SaveChangesAsync();
 db.Add(new DetectionCategoryMaterialMap{MaterialId=m.MaterialId,DetectionCategoryId=category.DetectionCategoryId,IsActive=true,CreatedAt=now,UpdatedAt=now});
 for(int i=0;i<6;i++){
  var p=new ProjectMaster{ProjectName="migration-"+i,ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,StartDate=now.AddYears(-2),HistoryStatus=i<5?"Approved":"Draft",HistoryApprovedAt=i<5?now:null,HistoryApprovedBy=i<5?"fixture":null};
  db.Add(p);await db.SaveChangesAsync();
  var row=new FinalBidItem{ProjectMasterId=p.ProjectId,SourceFileName="fixture.xlsx",SheetName="fixture",RowNumber=2,Category1="結構體工程",ItemName="鋼筋",Qty=1000,Unit="kg",UnitPrice=30,Amount=30000,MaterialId=m.MaterialId,MappingStatus="Manual",CreatedAt=now,UpdatedAt=now};
  db.Add(row);await db.SaveChangesAsync();
  if(i<5)db.Add(new HistoricalTransaction{ProjectMasterId=p.ProjectId,FinalBidItemId=row.FinalBidItemId,MaterialId=m.MaterialId,ActualQuantity=1000,TransactionDate=now});
 }
 var ac=new AnalysisCase{CaseName="migration-analysis",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,ProjectDate=now,CreatedAt=now,UpdatedAt=now};
 db.Add(ac);await db.SaveChangesAsync();
 for(int i=1;i<=2;i++){
  var v=new AnalysisBidVersion{AnalysisCaseId=ac.AnalysisCaseId,VersionNo=i,SourceType="Excel",SourceFileName="fixture.xlsx",SourceFileHash="fixture-"+i,IsCurrent=i==2,CreatedAt=now};
  db.Add(v);await db.SaveChangesAsync();
  db.Add(new AnalysisBidItem{AnalysisBidVersionId=v.AnalysisBidVersionId,ItemName="鋼筋",MajorCategory="結構體工程",Unit="kg",Quantity=i*1000,UnitPrice=30,Amount=i*30000,SheetName="fixture",RowNumber=2});
  db.Add(new AnalysisRun{AnalysisBidVersionId=v.AnalysisBidVersionId,RunType="Price",Status="Completed",ResultJson="{\"fixture\":"+i+"}",CreatedAt=now});
 }
 await db.SaveChangesAsync();
}
db.ChangeTracker.Clear();
Check(await db.ProjectMasters.CountAsync()==6 && await db.ProjectMasters.CountAsync(x=>x.HistoryStatus=="Approved")==5,"6 projects, 5 Approved");
Check(await db.FinalBidItems.CountAsync()==6 && await db.FinalBidItems.SumAsync(x=>x.Amount)==180000 && await db.HistoricalTransactions.CountAsync()==5,"6 bid rows, 180000 amount, 5 transactions");
Check(await db.AnalysisBidVersions.CountAsync()==2 && await db.AnalysisBidVersions.CountAsync(x=>x.IsCurrent)==1 && await db.AnalysisBidItems.CountAsync()==2 && await db.AnalysisRuns.CountAsync()==2,"2 versions, 2 items, 2 runs, one current");
var close=typeof(ProjectMaster).GetProperty("CloseDate");
var finalEvidence=typeof(FinalBidItem).GetProperty("SourceEvidenceJson");
var analysisEvidence=typeof(AnalysisBidItem).GetProperty("SourceEvidenceJson");
if(mode=="null" || mode=="enrich" || mode=="verify"){
 Check(close!=null&&finalEvidence!=null&&analysisEvidence!=null,"new EF model fields");
 var projects=await db.ProjectMasters.OrderBy(x=>x.ProjectId).ToListAsync();
 var final=await db.FinalBidItems.OrderBy(x=>x.FinalBidItemId).ToListAsync();
 var items=await db.AnalysisBidItems.OrderBy(x=>x.AnalysisBidItemId).ToListAsync();
 const string evidence="{\"fixture\":true}";
 if(mode=="null"||mode=="enrich"){
  Check(projects.All(x=>close!.GetValue(x)==null)&&final.All(x=>finalEvidence!.GetValue(x)==null)&&items.All(x=>analysisEvidence!.GetValue(x)==null),"legacy unknowns remain NULL");
  if(mode=="enrich"){
   foreach(var p in projects.Where(x=>x.HistoryStatus=="Approved"))close!.SetValue(p,now.AddDays(-1));
   finalEvidence!.SetValue(final[0],evidence);analysisEvidence!.SetValue(items[0],evidence);
   await db.SaveChangesAsync();
  }
 }else{
  Check(projects.Where(x=>x.HistoryStatus=="Approved").All(x=>((DateTime?)close!.GetValue(x))?.Date==now.AddDays(-1).Date)&&projects.Where(x=>x.HistoryStatus=="Draft").All(x=>close!.GetValue(x)==null),"verified fixture dates retained");
  Check((string?)finalEvidence!.GetValue(final[0])==evidence&&(string?)analysisEvidence!.GetValue(items[0])==evidence&&final.Skip(1).All(x=>finalEvidence.GetValue(x)==null)&&items.Skip(1).All(x=>analysisEvidence.GetValue(x)==null),"new evidence retained exactly");
 }
}else{
 Check(close==null&&finalEvidence==null&&analysisEvidence==null,"frozen legacy model has no new properties");
 if(mode=="rollback-write"){
  var p=await db.ProjectMasters.SingleAsync(x=>x.ProjectName=="migration-0");
  p.City="臺南市";await db.SaveChangesAsync();
  Check(await db.ProjectMasters.AnyAsync(x=>x.ProjectName=="migration-0"&&x.City=="臺南市"),"legacy EF update succeeds on expanded schema");
 }
}
Console.WriteLine("E04 R06 "+mode+" PASS");
