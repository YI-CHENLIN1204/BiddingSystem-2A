using System.Globalization;
using ClosedXML.Excel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=d208_fixture;Username=d208_fixture;Password=d208_fixture";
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

var lines=new[]{
 ("竹節鋼筋","SD420","kg",1000m,30m,"純材料費"),
 ("鋼筋綁紮工資","","kg",1000m,8m,""),
 ("預拌混凝土","3000psi","m3",100m,2500m,"材料費"),
 ("預拌混凝土","3000psi","m3",100m,600m,"業主供料，僅計工資"),
 ("鋼筋連工帶料","","kg",200m,40m,""),
 ("竹節鋼筋","SD420","kg",1000m,30m,"另區獨立材料")
};
byte[] Workbook(string tag){
 using var book=new XLWorkbook();var sheet=book.Worksheets.Add("結構體工程");
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項","備註"];
 for(int i=0;i<headers.Length;i++)sheet.Cell(1,i+1).Value=headers[i];
 for(int i=0;i<lines.Length;i++){
    var(n,s,u,q,p,note)=lines[i];int row=i+2;
    sheet.Cell(row,1).Value=(i+1).ToString();sheet.Cell(row,2).Value=n;sheet.Cell(row,3).Value=s;sheet.Cell(row,4).Value=u;sheet.Cell(row,5).Value=q;sheet.Cell(row,6).Value=p;sheet.Cell(row,7).Value=q*p;sheet.Cell(row,8).Value="結構體工程";sheet.Cell(row,9).Value=note;
 }
 book.Worksheets.Add("fixture metadata").Cell(1,1).Value=tag;
 using var ms=new MemoryStream();book.SaveAs(ms);return ms.ToArray();
}
var today=HistoricalCloseDatePolicy.TodayTaiwan;
var expectedPrice=lines.Sum(x=>x.Item4*x.Item5);
foreach(string tag in new[]{"ordinary","reviewed","duplicate"}){
 var req=new FinalBidImportRequest{ExcelBytes=Workbook(tag),FileName=tag+".xlsx",ProjectName=tag,ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
 var res=importer.Import(req,"fixture");Check(res.Success,"history upload "+tag+" "+res.ErrorMessage);
 var p=await db.ProjectMasters.SingleAsync(x=>x.ProjectName==tag);int id=p.ProjectId;
 var rows=await db.FinalBidItems.Where(x=>x.ProjectMasterId==id).OrderBy(x=>x.RowNumber).ToListAsync();
 var queryService=new FinalBidQueryService(db,units);
 JsonElement QueryRows(){
   var result=queryService.GetMappingItems(id,"All",null,null,null,null,null,1,50);
   Check(result.Success,"mapping UI query "+tag);
   return JsonSerializer.SerializeToElement(result.Data,new JsonSerializerOptions(JsonSerializerDefaults.Web)).GetProperty("items");
 }
 JsonElement ByRow(JsonElement rs,int row)=>rs.EnumerateArray().Single(x=>x.GetProperty("rowNumber").GetInt32()==row);
 var before=QueryRows();
 Check(ByRow(before,6).GetProperty("bundleQuantityReview").GetBoolean()&&ByRow(before,6).GetProperty("quantityReviewPending").GetBoolean(),"bundle exposed for UI review");
 Check(!ByRow(before,5).GetProperty("contributesQuantityHistory").GetBoolean()&&ByRow(before,5).GetProperty("explicitNote").GetString()==lines[3].Item6,"note labor UI does not advertise quantity");
 Check(rows.Count==6&&rows.Sum(x=>x.Amount)==expectedPrice,"source rows and price "+tag);
 Check(rows[3].Note?.Contains(lines[3].Item6)==true,"persisted row text contains note "+tag);
 Console.WriteLine("D208 NOTE "+rows[3].Note);
 foreach(var row in rows){
   int index=row.RowNumber!.Value-2;
   if(tag=="duplicate" && index==4){
      var e=final.ExcludeQuantityHistory(row.FinalBidItemId,"fixture");Check(e.Success,"explicit exclusion row "+row.RowNumber+" "+e.ErrorMessage);continue;
   }
   var m=row.ItemName.Contains("鋼筋")?material:concrete;
   var r=mapping.UpdateMaterialMapping(row.FinalBidItemId,m.MaterialId,"fixture");
   Console.WriteLine($"D208 MAP {tag} row={row.RowNumber} success={r.Success} error={r.ErrorMessage}");
   if(index is 1 or 3){Check(!r.Success,"pure labor ordinary mapping rejected");continue;}
   if(index==4){
     Check(!r.Success,"bundle ordinary mapping rejected");
     if(tag=="reviewed"){
       var wrong=mapping.UpdateMaterialMapping(row.FinalBidItemId,concrete.MaterialId,"fixture",true);
       Check(!wrong.Success,"wrong bundle material blocked");
       Check(mapping.UpdateMaterialMapping(row.FinalBidItemId,m.MaterialId,"fixture",true).Success,"independent bundle confirmed");
       var after=ByRow(QueryRows(),6);
       Check(!after.GetProperty("quantityReviewPending").GetBoolean()&&after.GetProperty("contributesQuantityHistory").GetBoolean()&&after.GetProperty("confirmedQuantityDecision").GetString()=="Rebar","UI query reflects confirmation");
     }
     continue;
   }
   if(!r.Success && index is 0 or 2 or 5){
     r=mapping.UpdateMaterialMapping(row.FinalBidItemId,m.MaterialId,"fixture",true);
     Check(r.Success,"explicit core confirmation row "+row.RowNumber+" "+r.ErrorMessage);
   }
 }
 Check(!await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted),"no Draft quantity transactions "+tag);
 if(tag=="ordinary"){
    var blockedPublish=await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid());
    Check(!blockedPublish.Success,"unconfirmed bundle blocks history publish");
    Check(!await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted),"blocked publish no quantity transactions");
    Check(final.ExcludeQuantityHistory(rows[4].FinalBidItemId,"fixture").Success,"explicit price-only decision resolves pending");
 }
 var operation=Guid.NewGuid();var publish=await manager.PublishHistoryAsync(id,"fixture",operation);
 Check(publish.Success,"publish "+tag+" "+publish.ErrorMessage);
 db.ChangeTracker.Clear();
 var persisted=await db.FinalBidItems.Where(x=>x.ProjectMasterId==id).OrderBy(x=>x.RowNumber).ToListAsync();
 var tx=await db.HistoricalTransactions.Where(x=>x.ProjectMasterId==id&&!x.IsDeleted).ToListAsync();
 var byRow=persisted.Select(x=>new {row=x.RowNumber,status=x.MappingStatus,qty=x.Qty,amount=x.Amount,history=tx.Where(t=>t.FinalBidItemId==x.FinalBidItemId).Sum(t=>t.ActualQuantity)}).ToArray();
 Console.WriteLine("D208 HISTORY "+tag+" "+JsonSerializer.Serialize(byRow));
 Check(persisted.Count==6&&persisted.Sum(x=>x.Amount)==expectedPrice&&persisted.All(x=>!x.IsIgnored),"source price retained "+tag);
 Check(byRow[0].history==1000&&byRow[2].history==100&&byRow[5].history==1000,"independent material rows preserved "+tag);
 Check(byRow[4].history==(tag=="reviewed"?200:0),"bundle quantity "+tag);
 Check(byRow[1].history==0&&byRow[3].history==0&&tx.Count==(tag=="reviewed"?4:3),"labor excluded and exact history "+tag);
 var replay=await manager.PublishHistoryAsync(id,"fixture",operation);Check(replay.Success,"idempotent publish "+tag);
 Check(await db.HistoricalTransactions.CountAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted)==tx.Count,"no replay duplicates "+tag);
 if(tag=="reviewed"){
   Check((await manager.ReopenHistoryReviewAsync(id,"fixture",Guid.NewGuid())).Success,"reopen reviewed history");
   Check(!await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted),"reopen removes active historical quantities");
   Check((await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid())).Success,"republish retained confirmation");
   Check(await db.HistoricalTransactions.Where(x=>x.ProjectMasterId==id&&!x.IsDeleted&&x.MaterialId==material.MaterialId).SumAsync(x=>x.ActualQuantity)==2200,"republish retained 2200kg");
   var existing=await db.FinalBidItems.SingleAsync(x=>x.FinalBidItemId==persisted[4].FinalBidItemId);
   long bundleId=existing.FinalBidItemId;
   Check(!final.UpdateBidItemData(bundleId,existing.ItemName,250,existing.UnitPrice,existing.Unit,"fixture").Success,"approved bundle cannot change quantity without reopening");
   Check((await manager.ReopenHistoryReviewAsync(id,"fixture",Guid.NewGuid())).Success,"reopen for quantity correction");
   Check(final.UpdateBidItemData(bundleId,existing.ItemName,250,existing.UnitPrice,existing.Unit,"fixture").Success,"edit bundle quantity 200 to 250");
   db.ChangeTracker.Clear();
   var edited=await db.FinalBidItems.SingleAsync(x=>x.FinalBidItemId==bundleId);
   Check(edited.Qty==250 && TargetQuantityReview.Read(edited.SourceEvidenceJson)==null && TargetQuantityReview.Note(edited.SourceEvidenceJson)!=null,"editing clears positive decision but retains original explicit note");
   Check(TargetQuantityReview.HistoryPending(edited),"edited bundle is pending again");
   Check(!(await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid())).Success,"edited unconfirmed bundle blocks republish");
   Check(!await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted),"blocked edited publish leaves no active history");
   Check(mapping.UpdateMaterialMapping(bundleId,material.MaterialId,"fixture",true).Success,"reconfirm edited independent bundle");
   Check((await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid())).Success,"republish edited confirmed bundle");
   Check(await db.HistoricalTransactions.Where(x=>x.ProjectMasterId==id&&!x.IsDeleted&&x.MaterialId==material.MaterialId).SumAsync(x=>x.ActualQuantity)==2250,"edited quantity reflected once");
   Check((await manager.ReopenHistoryReviewAsync(id,"fixture",Guid.NewGuid())).Success,"reopen to restore original quantity");
   Check(final.UpdateBidItemData(bundleId,edited.ItemName,200,edited.UnitPrice,edited.Unit,"fixture").Success,"restore source quantity in fixture");

   Check(final.ExcludeQuantityHistory(persisted[4].FinalBidItemId,"fixture").Success,"exclude confirmed bundle after reopening");
   Check((await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid())).Success,"republish after duplicate correction");
   Check(await db.HistoricalTransactions.Where(x=>x.ProjectMasterId==id&&!x.IsDeleted&&x.MaterialId==material.MaterialId).SumAsync(x=>x.ActualQuantity)==2000,"duplicate correction 2000kg");
   Check(await db.FinalBidItems.Where(x=>x.ProjectMasterId==id).SumAsync(x=>x.Amount)==expectedPrice,"reopen retains price");
 }
}
var metadata=new AnalysisCaseMetadataRequest{CaseName="target",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today};
var created=await analysis.CreateFromUploadAsync(metadata,Workbook("target"),"target.xlsx",null,"fixture",CancellationToken.None,["結構體工程"]);
Check(created.Success,"target Excel service upload "+created.ErrorMessage);
var ac=await db.AnalysisCases.SingleAsync();var v=await db.AnalysisBidVersions.SingleAsync();
var scope=await analysis.GetVersionQuantityScopeAsync(ac.AnalysisCaseId,v.AnalysisBidVersionId);
Check(scope.Success,"target scope service");
var options=new JsonSerializerOptions(JsonSerializerDefaults.Web);
JsonElement TargetRows(object? data)=>JsonSerializer.SerializeToElement(data,options).GetProperty("items");
decimal Total(JsonElement rows,string family)=>rows.EnumerateArray().Where(x=>x.GetProperty("status").GetString()=="Included"&&x.GetProperty("detectionCategory").GetString()==family).Sum(x=>x.GetProperty("normalizedQuantity").GetDecimal());
var targetRows=TargetRows(scope.Data);
Console.WriteLine("D208 TARGET "+targetRows);
Check(Total(targetRows,"鋼筋")==2000&&Total(targetRows,"混凝土")==100,"unconfirmed target quantity");
Check(targetRows[4].GetProperty("status").GetString()=="Pending","unconfirmed bundle pending");
Check(JsonSerializer.SerializeToElement(scope.Data,options).GetProperty("unresolvedBundleCount").GetInt32()==1,"UI unresolved count");
var rejected=await analysis.RunQuantityAnalysisAsync(ac.AnalysisCaseId,v.AnalysisBidVersionId,null);
Check(!rejected.Success&&!await db.AnalysisRuns.AnyAsync(),"quantity run blocked and no partial run saved");
var price=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,v.AnalysisBidVersionId,"結構體工程",null);
Check(price.Success,"independent price run allowed "+price.ErrorMessage);
Check(await db.AnalysisBidItems.CountAsync()==6&&await db.AnalysisBidItems.SumAsync(x=>x.Amount)==expectedPrice,"target source price intact");
var reviewedBytes=Workbook("target-reviewed");
var raw=new TenderExcelParser().Parse(new MemoryStream(reviewedBytes),"target-reviewed.xlsx",new[]{"結構體工程"});
Check(raw.Count==6&&raw[3].ExplicitNote==lines[3].Item6,"explicit note parsed independently");
var choice=new TenderColumnSelection{SheetName="結構體工程",RowClassifications=raw.Select(r=>new TenderRowClassification{RowNumber=r.RowNumber,RowToken=TenderRowClassification.Token(r),MajorCategory="結構體工程",QuantityDecision=r.RowNumber==6?"Rebar":r.RowNumber is 3 or 5?"Exclude":null}).ToList()};
var newVersion=await analysis.AddVersionFromUploadAsync(ac.AnalysisCaseId,reviewedBytes,"target-reviewed.xlsx",null,"fixture",CancellationToken.None,["結構體工程"],[choice]);
Check(newVersion.Success,"target reviewed version "+newVersion.ErrorMessage);
var v2=await db.AnalysisBidVersions.SingleAsync(x=>x.IsCurrent);
var scope2=await analysis.GetVersionQuantityScopeAsync(ac.AnalysisCaseId,v2.AnalysisBidVersionId);
Check(scope2.Success,"target reviewed scope");
var targetReviewed=TargetRows(scope2.Data);
Console.WriteLine("D208 TARGET REVIEWED "+targetReviewed);
Check(Total(targetReviewed,"鋼筋")==2200&&Total(targetReviewed,"混凝土")==100,"confirmed target quantity");
Check(JsonSerializer.SerializeToElement(scope2.Data,options).GetProperty("unresolvedBundleCount").GetInt32()==0,"UI gate cleared");
var allowedRun=await analysis.RunQuantityAnalysisAsync(ac.AnalysisCaseId,v2.AnalysisBidVersionId,null);
Check(allowedRun.Success,"confirmed quantity run allowed "+allowedRun.ErrorMessage);
Check(await db.AnalysisRuns.CountAsync(x=>x.RunType=="Quantity")==1,"exact one quantity run saved");
Check(targetReviewed[1].GetProperty("status").GetString()=="Excluded"&&targetReviewed[3].GetProperty("status").GetString()=="Excluded","target pure labor excluded");
Check(await db.AnalysisBidItems.CountAsync()==12&&await db.AnalysisBidItems.Where(x=>x.AnalysisBidVersionId==v2.AnalysisBidVersionId).SumAsync(x=>x.Amount)==expectedPrice,"reviewed target price intact");
choice.RowClassifications.Single(x=>x.RowNumber==6).QuantityDecision="Exclude";
var duplicateVersion=await analysis.AddVersionFromUploadAsync(ac.AnalysisCaseId,Workbook("target-duplicate"),"target-duplicate.xlsx",null,"fixture",CancellationToken.None,["結構體工程"],[choice]);
Check(duplicateVersion.Success,"target duplicate exclusion version "+duplicateVersion.ErrorMessage);
var v3=await db.AnalysisBidVersions.SingleAsync(x=>x.IsCurrent);
var scope3=await analysis.GetVersionQuantityScopeAsync(ac.AnalysisCaseId,v3.AnalysisBidVersionId);
Check(scope3.Success,"target duplicate scope");
Check(Total(TargetRows(scope3.Data),"鋼筋")==2000&&Total(TargetRows(scope3.Data),"混凝土")==100,"target duplicate quantity excluded");
Check(await db.AnalysisBidItems.CountAsync()==18&&await db.AnalysisBidItems.Where(x=>x.AnalysisBidVersionId==v3.AnalysisBidVersionId).SumAsync(x=>x.Amount)==expectedPrice,"target duplicate original price and versions retained");
Console.WriteLine($"D208 CHARACTERIZATION PASS {checks}; synthetic service calls on disposable PostgreSQL; independent bundle included only after confirmation.");
