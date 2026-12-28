using System.Globalization;
using ClosedXML.Excel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=d209_fixture;Username=d209_fixture;Password=d209_fixture";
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
 ("鋼筋材料","SD420","kg",1000m,8m,"本列僅工資，材料另列"),
 ("預拌混凝土","3000psi","m3",100m,2500m,"材料費"),
 ("預拌混凝土","3000psi","m3",100m,600m,"本列僅工資，材料另列"),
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

byte[] original=Workbook("legacy");
var req=new FinalBidImportRequest{ExcelBytes=original,FileName="legacy.xlsx",ProjectName="legacy",ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
Check(importer.Import(req,"fixture").Success,"original historical import");
var project=await db.ProjectMasters.SingleAsync();
int id=project.ProjectId;
var rows=await db.FinalBidItems.Where(x=>x.ProjectMasterId==id).OrderBy(x=>x.RowNumber).ToListAsync();
// Emulate old rows with missing independent note, not an actual production snapshot.
// Legacy manual mappings are fixture setup only; no production API bypass is provided.
foreach(var row in rows){
    var json=System.Text.Json.Nodes.JsonNode.Parse(row.SourceEvidenceJson!)!.AsObject();
    json.Remove("ExplicitNote");
    json.Remove("TargetQuantityDecision");
    row.SourceEvidenceJson=json.ToJsonString();
    row.MaterialId=row.ItemName.Contains("鋼筋")?material.MaterialId:concrete.MaterialId;
    row.MappingStatus="Manual";
    row.MappingIssueCode=null;
    row.MappingIssueMessage=null;
}
await db.SaveChangesAsync();db.ChangeTracker.Clear();
project=await db.ProjectMasters.SingleAsync();
rows=await db.FinalBidItems.Include(x=>x.Material).Where(x=>x.ProjectMasterId==id).OrderBy(x=>x.RowNumber).ToListAsync();
Check((await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid())).Success,"legacy fixture approved");
async Task<(decimal Rebar,decimal Concrete)> Totals(){
 var rebar=await db.HistoricalTransactions.Where(x=>x.ProjectMasterId==id&&!x.IsDeleted&&x.MaterialId==material.MaterialId).SumAsync(x=>x.ActualQuantity);
 var cement=await db.HistoricalTransactions.Where(x=>x.ProjectMasterId==id&&!x.IsDeleted&&x.MaterialId==concrete.MaterialId).SumAsync(x=>x.ActualQuantity);
 return (rebar,cement);
}
var legacy=await Totals();Console.WriteLine($"D209 BEFORE {legacy}");
Check(legacy==(3000m,200m),"legacy overcounts note-only labor and excludes bundle");
db.ChangeTracker.Clear();project=await db.ProjectMasters.SingleAsync();
rows=await db.FinalBidItems.Where(x=>x.ProjectMasterId==id).OrderBy(x=>x.RowNumber).ToListAsync();
string[] sheets=["結構體工程"];
string Snapshot()=>JsonSerializer.Serialize(rows.Select(x=>new{x.FinalBidItemId,x.SourceEvidenceJson,x.Note,x.Qty,x.UnitPrice,x.Amount,x.MappingStatus,x.MaterialId,x.IsIgnored}));
string snapshot=Snapshot();
var report=LegacyHistoryReplay.Inspect(project,rows,original,sheets);
Check(report.Status=="CandidatesOnly"&&report.Rows.Count==6,"hash and row roster verified");
var states=report.Rows.Select(x=>x.Status).ToArray();
Console.WriteLine("D209 ADVISORY "+string.Join(",",states));
Check(states[1]=="ReviewExclude"&&states[3]=="ReviewExclude"&&states[4]=="ReviewBundle","two labor candidates and bundle surfaced separately");
Check(states[0]=="ReviewMaterial"&&states[2]=="ReviewMaterial","material review candidates");
Check(Snapshot()==snapshot&&await Totals()==legacy&&project.HistoryStatus=="Approved"&&!db.ChangeTracker.HasChanges(),"preview never mutates historical snapshot or transactions");
Check(!await db.FinalBidItems.AnyAsync(x=>x.SourceEvidenceJson!.Contains("ExplicitNote")),"no independent note persisted by replay");
Check(LegacyHistoryReplay.Inspect(project,rows,null,sheets).Status=="OriginalUnavailable","missing original blocked");
Check(LegacyHistoryReplay.Inspect(project,rows,Workbook("wrong"),sheets).Status=="SourceHashMismatch","different original blocked");
var hash=project.SourceFileHash;project.SourceFileHash=null;
Check(LegacyHistoryReplay.Inspect(project,rows,original,sheets).Status=="MissingSourceHash","missing hash blocked");project.SourceFileHash=hash;
Check(LegacyHistoryReplay.Inspect(project,rows,original,["fixture metadata"]).Status=="SheetSelectionUnverified","wrong sheet blocked");
Check(LegacyHistoryReplay.Inspect(project,rows,original,sheets,[new TenderColumnSelection{SheetName=sheets[0],RowClassifications=[new TenderRowClassification{RowNumber=2}]}]).Status=="ReviewSelectionsNotSourceEvidence","prior manual decisions not source evidence");
Check(LegacyHistoryReplay.Inspect(project,rows.Skip(1).ToList(),original,sheets).Status=="RowRosterMismatch","partial roster blocked");
Check(LegacyHistoryReplay.Inspect(project,rows.Concat([rows[0]]).ToList(),original,sheets).Status=="DuplicateStoredCoordinates","duplicate coordinates blocked");
var number=rows[0].RowNumber;rows[0].RowNumber=null;
Check(LegacyHistoryReplay.Inspect(project,rows,original,sheets).Status=="MissingSourceCoordinates","missing coordinates blocked");rows[0].RowNumber=number;
var qty=rows[0].Qty;rows[0].Qty=qty+1;
Check(LegacyHistoryReplay.Inspect(project,rows,original,sheets).Status=="StoredRowDiffers","changed numeric value blocked");rows[0].Qty=qty;
var note=rows[0].Note;rows[0].Note="本列僅工資，材料另列";
Check(LegacyHistoryReplay.Inspect(project,rows,original,sheets).Rows[0].Status=="ReviewMaterial","concatenated legacy note not trusted");rows[0].Note=note;
var ev=rows[0].SourceEvidenceJson;rows[0].SourceEvidenceJson=TargetQuantityReview.Save(ev,"Exclude");
Check(LegacyHistoryReplay.Inspect(project,rows,original,sheets).Rows[0].Status=="ExistingDecisionReview","existing decision requires human review");rows[0].SourceEvidenceJson=ev;
rows[0].SourceEvidenceJson=TargetQuantityReview.WithNote(ev,"");
Check(LegacyHistoryReplay.Inspect(project,rows,original,sheets).Rows[0].Status=="AlreadyHasIndependentNote","known empty note is not missing");rows[0].SourceEvidenceJson=ev;
Check(Snapshot()==snapshot&&!db.ChangeTracker.HasChanges(),"boundary fixtures restored and still read-only");
// Explicitly approved fixture-only correction, NOT an API, automatic backfill or migration.
Check((await manager.ReopenHistoryReviewAsync(id,"fixture",Guid.NewGuid())).Success,"human reopens legacy reference");
Check(await Totals()==(0m,0m),"reopen invalidates active reference");
var parsed=new TenderExcelParser().Parse(new MemoryStream(original),"legacy.xlsx",sheets);
foreach(var row in rows){
 var source=parsed.Single(x=>x.RowNumber==row.RowNumber);
 row.SourceEvidenceJson=TargetQuantityReview.WithNote(row.SourceEvidenceJson,source.ExplicitNote);
}
await db.SaveChangesAsync();
Check(!(await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid())).Success,"unreviewed bundle blocks corrected history");
Check(await Totals()==(0m,0m),"no partial corrected history");
Check(mapping.UpdateMaterialMapping(rows[4].FinalBidItemId,material.MaterialId,"fixture",true).Success,"human confirms independent bundle");
Check((await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid())).Success,"republish reviewed corrected fixture");
var corrected=await Totals();Console.WriteLine($"D209 AFTER {corrected}");
Check(corrected==(2200m,100m),"corrected synthetic quantity");
Check(await db.FinalBidItems.Where(x=>x.ProjectMasterId==id).SumAsync(x=>x.Amount)==expectedPrice,"all source prices retained");
Check(await db.HistoricalTransactions.CountAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted)==4,"four independent material transactions");
Console.WriteLine($"D209 LEGACY REPLAY PASS {checks}; fixture-only PostgreSQL; no automatic backfill.");
