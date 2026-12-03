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
// Public-budget-only fixture. Never send private company prices to CI.
var records=JsonDocument.Parse(File.ReadAllText(args.Single())).RootElement;
var parser=new TenderExcelParser();
decimal D(JsonElement e,string k)=>decimal.Parse(e.GetProperty(k).GetString()!,CultureInfo.InvariantCulture);
string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
var cases=records.GetProperty("projects").EnumerateArray().ToArray();
Check(cases.Length==96,"96 frozen public scenarios");
var results=new List<object>();
var today=HistoricalCloseDatePolicy.TodayTaiwan;
int parsedCount=0, persistedCount=0, runCount=0;
foreach(var p in cases){
 string pid=S(p,"project_id");
 var source=records.GetProperty("boq").EnumerateArray().Where(x=>S(x,"project_id")==pid).ToArray();
 var truth=records.GetProperty("truth").EnumerateArray().Single(x=>S(x,"project_id")==pid);
 var expectConcrete=D(truth,"concrete_m3");var expectRebar=D(truth,"rebar_kg");var expectAmount=D(truth,"selected_direct_amount");
 Check(source.Length==28,"frozen rows "+pid);
 byte[] Build(bool combined){
  using var book=new XLWorkbook();var sh=book.Worksheets.Add("結構體工程");
  string[] header=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
  for(int i=0;i<header.Length;i++)sh.Cell(1,i+1).Value=header[i];
  int row=2;
  foreach(var x in source){
   var kind=S(x,"item");var spec=S(x,"spec");var scope=S(x,"scope");bool d13=spec=="SD280 D13";
   if(combined&&d13&&scope=="installation_and_auxiliary")continue;
   string name=kind=="concrete"?(scope=="material_charge"?"預拌混凝土材料":"混凝土澆置工資及輔助費"):kind=="rebar"?(scope=="material_charge"?"竹節鋼筋材料":"鋼筋綁紮工資及輔助費"):"普通模板組立拆除";
   decimal qty=D(x,"quantity"),rate=D(x,"unit_price_ntd");
   if(combined&&d13){name="SD280鋼筋材料及綁紮";rate+=source.Where(y=>S(y,"component_id")==S(x,"component_id")&&S(y,"scope")=="installation_and_auxiliary").Select(y=>D(y,"unit_price_ntd")).Single();}
   sh.Cell(row,1).Value=S(x,"line_id");sh.Cell(row,2).Value=name;sh.Cell(row,3).Value=spec+" "+S(x,"part");sh.Cell(row,4).Value=S(x,"unit");
   sh.Cell(row,5).Value=qty;sh.Cell(row,6).Value=rate;sh.Cell(row,7).Value=Math.Round(qty*rate,2,MidpointRounding.AwayFromZero);sh.Cell(row,8).Value="結構體工程";row++;
  }
  // Never include missing-price schedules in selectable import sheets.
  using var ms=new MemoryStream();book.SaveAs(ms);return ms.ToArray();
 }
 var bytes=Build(false);var parsed=parser.Parse(new MemoryStream(bytes),pid+".xlsx",["結構體工程"]);
 Check(parsed.Count==28 && parsed.Sum(x=>x.Amount)==expectAmount,"actual Excel parse and all priced amount "+pid);
 Check(parsed.All(x=>x.SourceEvidenceJson!=null&&x.Qty>0&&x.UnitPrice>0&&x.Amount>0),"raw evidence and positive values "+pid);
 parsedCount+=parsed.Count;
 // Two representative complete service cases: one residential, one factory.
 if(pid!="RC-001"&&pid!="RC-049")continue;
 var metadata=new AnalysisCaseMetadataRequest{CaseName=pid,ProjectType=S(p,"use"),StructureType="RC",City="臺南市",TotalFloorArea=D(p,"total_floor_area_m2"),SiteArea=D(p,"total_floor_area_m2")/int.Parse(S(p,"floors")),FloorCount=int.Parse(S(p,"floors")),BasementFloorCount=0,ProjectDate=today};
 var created=await analysis.CreateFromUploadAsync(metadata,bytes,pid+".xlsx",null,"fixture",CancellationToken.None,["結構體工程"]);
 Check(created.Success,"actual upload "+pid+" "+created.ErrorMessage);
 var ac=await db.AnalysisCases.SingleAsync(x=>x.CaseName==pid);
 var v=await db.AnalysisBidVersions.SingleAsync(x=>x.AnalysisCaseId==ac.AnalysisCaseId&&x.IsCurrent);
 async Task<(decimal steel,decimal concrete,decimal price)> Observe(long vid,decimal eq,decimal ep,int count){
  var items=await db.AnalysisBidItems.Where(x=>x.AnalysisBidVersionId==vid).ToListAsync();
  Check(items.Count==count&&items.Sum(x=>x.Amount)==ep,"actual persisted amount "+pid+" "+vid);persistedCount+=items.Count;
  var qr=await analysis.RunQuantityAnalysisAsync(ac.AnalysisCaseId,vid,null);Check(qr.Success,"quantity run "+vid+" "+qr.ErrorMessage);
  var pr=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,vid,"結構體工程",null);Check(pr.Success,"price run "+vid+" "+pr.ErrorMessage);
  var rs=await db.AnalysisRuns.Where(x=>x.AnalysisBidVersionId==vid).ToListAsync();
  var q=JsonDocument.Parse(rs.Single(x=>x.RunType=="Quantity").ResultJson).RootElement.GetProperty("items").EnumerateArray().ToArray();
  var price=JsonDocument.Parse(rs.Single(x=>x.RunType=="MajorPrice:結構體工程").ResultJson).RootElement;
  decimal steel=q.Single(x=>x.GetProperty("detectionCategoryName").GetString()=="鋼筋").GetProperty("observedQuantity").GetDecimal();
  decimal concrete=q.Single(x=>x.GetProperty("detectionCategoryName").GetString()=="混凝土").GetProperty("observedQuantity").GetDecimal();
  Check(steel==eq&&concrete==expectConcrete,"physical quantity scope "+vid);
  Check(price.GetProperty("observedAmount").GetDecimal()==ep,"structural price including labor and template "+vid);
  Check(q.All(x=>x.GetProperty("trafficLight").GetString()=="Gray")&&price.GetProperty("trafficLight").GetString()=="Gray","no eligible history not a normal classification "+vid);
  runCount+=2;return (steel,concrete,ep);
 }
 var normal=await Observe(v.AnalysisBidVersionId,expectRebar,expectAmount,28);
 var combinedBytes=Build(true);
 var combinedParsed=parser.Parse(new MemoryStream(combinedBytes),pid+"-combined.xlsx",["結構體工程"]);
 decimal combinedTotal=combinedParsed.Sum(x=>x.Amount??0);
 decimal d13=source.Where(x=>S(x,"spec")=="SD280 D13"&&S(x,"scope")=="material_charge").Sum(x=>D(x,"quantity"));
 Check(combinedParsed.Count==23 && Math.Abs(combinedTotal-expectAmount)<=.05m,"combined price counted once; cent rounding difference only "+pid);
 var added=await analysis.AddVersionFromUploadAsync(ac.AnalysisCaseId,combinedBytes,pid+"-combined.xlsx",null,"fixture",CancellationToken.None,["結構體工程"]);
 Check(added.Success,"combined target upload "+pid+" "+added.ErrorMessage);
 var v2=await db.AnalysisBidVersions.SingleAsync(x=>x.AnalysisCaseId==ac.AnalysisCaseId&&x.IsCurrent);
 var combined=await Observe(v2.AnalysisBidVersionId,expectRebar-d13,combinedTotal,23);
 results.Add(new{pid,normal=new{normal.steel,normal.concrete,normal.price},combined=new{combined.steel,combined.concrete,combined.price},excludedD13=d13,interpretation="combined price counted, D13 quantity deliberately excluded by existing conservative product policy; not complete rebar truth"});
}
Check(parsedCount==2688&&persistedCount==102&&runCount==8,"all parsed and two representative dual-version runs");
Check(!await db.ProjectMasters.AnyAsync()&&!await db.HistoricalTransactions.AnyAsync(),"no history created, no approval or fake dates");
var report=new{checks,parsedCount,persistedCount,runCount,results};
File.WriteAllText("d066-contract.json",JsonSerializer.Serialize(report));Console.WriteLine("D066 CONTRACT "+JsonSerializer.Serialize(report));
