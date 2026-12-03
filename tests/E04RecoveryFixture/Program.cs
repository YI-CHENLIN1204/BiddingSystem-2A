using System.Globalization;
using ClosedXML.Excel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=e04_http_fixture;Username=e04_http_fixture;Password=e04_http_fixture";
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
byte[] Workbook(string tag,decimal factor)
{
 using var book=new XLWorkbook();
 var sheet=book.Worksheets.Add("結構體工程");
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
 for(int i=0;i<headers.Length;i++)sheet.Cell(1,i+1).Value=headers[i];
 var lines=new[]{("竹節鋼筋","SD420","kg",1000m,30m),("鋼筋綁紮工資","","kg",1000m,8m),("預拌混凝土","3000psi","m3",100m,2500m),("混凝土澆置工資","","m3",100m,600m)};
 for(int i=0;i<lines.Length;i++){
   var (name,spec,unit,qty,rate)=lines[i];int row=i+2;
   sheet.Cell(row,1).Value=(i+1).ToString();sheet.Cell(row,2).Value=name;sheet.Cell(row,3).Value=spec;
   sheet.Cell(row,4).Value=unit;sheet.Cell(row,5).Value=qty*factor;sheet.Cell(row,6).Value=tag=="target-normal" && i==1 ? 9m : rate;
   if(i==0 || i==1)sheet.Cell(row,7).FormulaA1=$"E{row}*F{row}";else sheet.Cell(row,7).Value=qty*factor*rate;sheet.Cell(row,8).Value="結構體工程";
 }
 book.Worksheets.Add("fixture metadata").Cell(1,1).Value=tag;
 using var ms=new MemoryStream();book.SaveAs(ms,new SaveOptions{EvaluateFormulasBeforeSaving=true});
 if(tag=="target-normal"){
  ms.Position=0;
  using(var zip=new System.IO.Compression.ZipArchive(ms,System.IO.Compression.ZipArchiveMode.Update,true)){
   var entry=zip.GetEntry("xl/worksheets/sheet1.xml")!;
   System.Xml.Linq.XDocument xml;using(var stream=entry.Open())xml=System.Xml.Linq.XDocument.Load(stream);
   var ns=xml.Root!.Name.Namespace;
   var cell=xml.Descendants(ns+"c").Single(x=>(string?)x.Attribute("r")=="G3");
   cell.Element(ns+"v")!.Value="8000";
   entry.Delete();var next=zip.CreateEntry("xl/worksheets/sheet1.xml");using var output=next.Open();xml.Save(output);
  }
 }
 return ms.ToArray();
}
var today=HistoricalCloseDatePolicy.TodayTaiwan;
var refs=new List<int>();
for(int i=0;i<5;i++){
 var req=new FinalBidImportRequest{ExcelBytes=Workbook("history-"+i,1),FileName="history-"+i+".xlsx",ProjectName="history-"+i,ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
 var res=importer.Import(req,"fixture");Check(res.Success,"history Excel import "+i+": "+res.ErrorMessage);
 var p=await db.ProjectMasters.SingleAsync(x=>x.ProjectName==req.ProjectName);refs.Add(p.ProjectId);
 Check(p.HistoryStatus=="Draft"&&p.StartDate==null&&p.CloseDate==today.AddYears(-1),"draft metadata "+i);
}
Check(await db.FinalBidItems.CountAsync()==20&&!await db.HistoricalTransactions.AnyAsync(),"20 imported lines, no draft quantity history");
foreach(var id in refs){
 var rows=await db.FinalBidItems.Where(x=>x.ProjectMasterId==id).ToListAsync();
 Check(rows.Count==4&&rows.Sum(x=>x.Amount)==348000m,"source amount conservation "+id);
 foreach(var row in rows){
  if(row.ItemName.Contains("工資")){
    var exclude=final.ExcludeQuantityHistory(row.FinalBidItemId,"fixture");Check(exclude.Success,"labor quantity exclusion "+row.FinalBidItemId+": "+exclude.ErrorMessage);
  }else{
    var m=row.ItemName.Contains("鋼筋")?material:concrete;
    var map=mapping.UpdateMaterialMapping(row.FinalBidItemId,m.MaterialId,"fixture");Check(map.Success,"manual material "+row.FinalBidItemId+": "+map.ErrorMessage);
  }
 }
 Check(!await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted),"manual Draft not yet history "+id);
 var publish=await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid());Check(publish.Success,"actual publish "+id+": "+publish.ErrorMessage);
 var tx=await db.HistoricalTransactions.Where(x=>x.ProjectMasterId==id&&!x.IsDeleted).ToListAsync();
 Check(tx.Count==2&&tx.Single(x=>x.MaterialId==material.MaterialId).ActualQuantity==1000m&&tx.Single(x=>x.MaterialId==concrete.MaterialId).ActualQuantity==100m,"published quantities exact, no labor "+id);
}
Check(await db.ProjectMasters.CountAsync(x=>x.HistoryStatus=="Approved")==5&&await db.FinalBidItems.CountAsync(x=>x.MappingStatus=="Manual")==10,"five approved, ten manual lines");

// This disposable fixture represents already-available history, not a production date backfill.
await db.ProjectMasters.ExecuteUpdateAsync(x=>x.SetProperty(y=>y.HistoryApprovedAt,HistoricalCloseDatePolicy.ApprovalCutoffUtc(today).AddDays(-1)));
var dir=args.Single();Directory.CreateDirectory(dir);
File.WriteAllBytes(Path.Combine(dir,"normal.xlsx"),Workbook("target-normal",1));
File.WriteAllBytes(Path.Combine(dir,"high.xlsx"),Workbook("target-high",1.5m));
File.WriteAllText(Path.Combine(dir,"history-id.txt"),refs[0].ToString(CultureInfo.InvariantCulture));
Console.WriteLine("HTTP fixture seeded; five approved projects, ten transactions, no analysis cases");

var original=File.ReadAllBytes(Path.Combine(dir,"high.xlsx"));
using(var ms=new MemoryStream()){
 ms.Write(original);ms.Position=0;
 using(var zip=new System.IO.Compression.ZipArchive(ms,System.IO.Compression.ZipArchiveMode.Update,true)){
  var e=zip.GetEntry("xl/worksheets/sheet1.xml")!;
  System.Xml.Linq.XDocument xml;using(var sr=e.Open())xml=System.Xml.Linq.XDocument.Load(sr);
  var ns=xml.Root!.Name.Namespace;
  var c=xml.Descendants(ns+"c").Single(x=>(string?)x.Attribute("r")=="G2");
  foreach(var v in c.Elements(ns+"v").ToList())v.Remove();
  e.Delete();var ne=zip.CreateEntry("xl/worksheets/sheet1.xml");using var dest=ne.Open();xml.Save(dest);
 }
 File.WriteAllBytes(Path.Combine(dir,"missing.xlsx"),ms.ToArray());
}
using(var zip=System.IO.Compression.ZipFile.Open(Path.Combine(dir,"replay-fixture.zip"),System.IO.Compression.ZipArchiveMode.Create)){
 foreach(var n in new[]{"high.xlsx","missing.xlsx"}){
  var entry=zip.CreateEntry(n);using var dst=entry.Open();using var src=File.OpenRead(Path.Combine(dir,n));src.CopyTo(dst);
 }
}
