using System.Globalization;
using ClosedXML.Excel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=e05_traceable_fixture;Username=e05_traceable_fixture;Password=e05_traceable_fixture";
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
// Same frozen D067 partition and geometry, but historical data enters via Excel, review and Publish.
var data=JsonDocument.Parse(File.ReadAllText(args[0])).RootElement;
var all=JsonDocument.Parse(File.ReadAllText(args[1])).RootElement;
var dir=args[2];Directory.CreateDirectory(dir);
string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
decimal D(JsonElement x,string k)=>decimal.Parse(S(x,k),CultureInfo.InvariantCulture);
int I(JsonElement x,string k)=>int.Parse(S(x,k),CultureInfo.InvariantCulture);
decimal Site(JsonElement x)=>((I(x,"nx")*I(x,"span_mm")+I(x,"column_mm"))/1000m+6)*((I(x,"ny")*I(x,"span_mm")+I(x,"column_mm"))/1000m+6);
var train=data.GetProperty("train").EnumerateArray().ToArray();
var test=data.GetProperty("test").EnumerateArray().ToArray();
Check(train.Length==24&&test.Length==24&&!train.Select(x=>S(x,"group")).Intersect(test.Select(x=>S(x,"group"))).Any(),"frozen D067 partition, disjoint geometry");
var boq=all.GetProperty("boq").EnumerateArray().GroupBy(x=>S(x,"project_id")).ToDictionary(g=>g.Key,g=>g.ToArray());
var truth=all.GetProperty("truth").EnumerateArray().ToDictionary(x=>S(x,"project_id"));
byte[] Build(JsonElement[] source){
 using var book=new XLWorkbook();var sh=book.Worksheets.Add("結構體工程");
 string[] header=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
 for(int i=0;i<header.Length;i++)sh.Cell(1,i+1).Value=header[i];
 int row=2;
 foreach(var x in source){
  var kind=S(x,"item");var spec=S(x,"spec");var scope=S(x,"scope");
  string name=kind=="concrete"?(scope=="material_charge"?"預拌混凝土材料":"混凝土澆置工資及輔助費"):kind=="rebar"?(scope=="material_charge"?"竹節鋼筋材料":"鋼筋綁紮工資及輔助費"):"普通模板組立拆除";
  sh.Cell(row,1).Value=S(x,"line_id");sh.Cell(row,2).Value=name;sh.Cell(row,3).Value=spec+" "+S(x,"part");sh.Cell(row,4).Value=S(x,"unit");
  sh.Cell(row,5).Value=D(x,"quantity");sh.Cell(row,6).Value=D(x,"unit_price_ntd");sh.Cell(row,7).Value=D(x,"amount_ntd");sh.Cell(row,8).Value="結構體工程";row++;
 }
 using var ms=new MemoryStream();book.SaveAs(ms);return ms.ToArray();
}
var ids=new Dictionary<int,string>();
foreach(var x in train){
 var pid=S(x,"project_id");var lines=boq[pid];var y=truth[pid];
 var req=new FinalBidImportRequest{ExcelBytes=Build(lines),FileName=pid+".xlsx",ProjectName=pid,ProjectType=S(x,"use"),StructureType="RC",City="臺南市",ProjectMonth="",CloseDate="2026-01-22",TotalFloorArea=D(x,"total_floor_area_m2"),SiteArea=Site(x),FloorCount=I(x,"floors"),BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
 var result=importer.Import(req,"synthetic-E05");Check(result.Success,"actual historical import "+pid+" "+result.ErrorMessage);
 var p=await db.ProjectMasters.SingleAsync(z=>z.ProjectName==pid);ids[p.ProjectId]=pid;
 var rows=await db.FinalBidItems.Where(z=>z.ProjectMasterId==p.ProjectId).OrderBy(z=>z.RowNumber).ToListAsync();
 Check(rows.Count==28&&rows.Sum(z=>z.Amount)==D(y,"selected_direct_amount")&&p.HistoryStatus=="Draft"&&rows.All(z=>z.SourceEvidenceJson!=null),"all 28 prices and source evidence "+pid);
 for(int i=0;i<rows.Count;i++){
  var row=rows[i];var src=lines[i];Check(row.RowNumber==i+2&&row.Qty==D(src,"quantity")&&row.Amount==D(src,"amount_ntd"),"source row "+pid+" "+i);
  var physical=S(src,"count_in_core_material_quantity")=="True";
  var res=physical?mapping.UpdateMaterialMapping(row.FinalBidItemId,S(src,"unit")=="kg"?material.MaterialId:concrete.MaterialId,"synthetic-E05"):final.ExcludeQuantityHistory(row.FinalBidItemId,"synthetic-E05");
  Check(res.Success,"fixture adjudication "+pid+" "+i+" "+res.ErrorMessage);
 }
 Check(!await db.HistoricalTransactions.AnyAsync(z=>z.ProjectMasterId==p.ProjectId&&!z.IsDeleted),"draft has no history "+pid);
 var published=await manager.PublishHistoryAsync(p.ProjectId,"synthetic-E05",Guid.NewGuid());Check(published.Success,"actual publish "+pid+" "+published.ErrorMessage);
 var tx=await db.HistoricalTransactions.Where(z=>z.ProjectMasterId==p.ProjectId&&!z.IsDeleted).ToListAsync();
 Check(tx.Count==12&&tx.Where(z=>z.MaterialId==material.MaterialId).Sum(z=>z.ActualQuantity)==D(y,"rebar_kg")&&tx.Where(z=>z.MaterialId==concrete.MaterialId).Sum(z=>z.ActualQuantity)==D(y,"concrete_m3"),"published quantity scope "+pid);
 db.ChangeTracker.Clear();
}
// Match the D067 eligibility fixture only; never production backfill.
await db.ProjectMasters.ExecuteUpdateAsync(x=>x.SetProperty(y=>y.HistoryApprovedAt,new DateTime(2026,1,23,0,0,0,DateTimeKind.Utc)));
Check(await db.ProjectMasters.CountAsync(x=>x.HistoryStatus=="Approved")==24&&await db.FinalBidItems.CountAsync()==672&&await db.HistoricalTransactions.CountAsync(x=>!x.IsDeleted)==288,"24 approved histories, 672 bid lines, 288 active transactions");
var cases=new List<object>();
foreach(var use in new[]{"住宅","廠房"}){
 var x=test.Where(z=>S(z,"use")==use).OrderBy(z=>S(z,"project_id"),StringComparer.Ordinal).First();
 var pid=S(x,"project_id");var y=truth[pid];
 File.WriteAllBytes(Path.Combine(dir,pid+".xlsx"),Build(boq[pid]));
 cases.Add(new {id=pid,use,area=D(x,"total_floor_area_m2"),site=Site(x),floors=I(x,"floors"),concrete=D(y,"concrete_m3"),steel=D(y,"rebar_kg"),price=D(y,"selected_direct_amount")});
}
File.WriteAllText(Path.Combine(dir,"cases.json"),JsonSerializer.Serialize(new{cases,ids}));
Console.WriteLine("E05 HISTORICAL PIPELINE COMPLETE "+checks);
