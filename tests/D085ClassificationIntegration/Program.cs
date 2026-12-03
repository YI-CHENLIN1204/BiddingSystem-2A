using ClosedXML.Excel;
using 崴正.Services.Research;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=d085_fixture;Username=d085_fixture;Password=d085_fixture";
if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") throw new Exception("Disposable CI only");
using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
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
using var wb=new XLWorkbook();
void Add(string sheet,params (string Name,string Unit,decimal Qty,decimal Rate,decimal Amount,string Category)[] data){
 var ws=wb.Worksheets.Add(sheet);
 string[] headers=["項次","工項名稱","規格","單位","數量","單價","複價","工程大項"];
 for(int c=0;c<headers.Length;c++)ws.Cell(1,c+1).Value=headers[c];
 for(int i=0;i<data.Length;i++){var x=data[i];int r=i+2;ws.Cell(r,1).Value=i+1;ws.Cell(r,2).Value=x.Name;ws.Cell(r,4).Value=x.Unit;ws.Cell(r,5).Value=x.Qty;ws.Cell(r,6).Value=x.Rate;ws.Cell(r,7).Value=x.Amount;ws.Cell(r,8).Value=x.Category;}
}
Add("工程總表",("結構體工程","式",1,1000,1000,""));
Add("甲表",("預拌混凝土","m3",10,20,200,""),("混凝土澆置工資","m3",10,5,50,""));
Add("乙表",("竹節鋼筋 SD420","kg",100,3,300,""),("鋼筋加工及綁紮","kg",100,1,100,""));
Add("任意名稱",("普通模板","m2",10,30,300,""),("模板拆除","m2",10,5,50,""));
Add("基礎表",("基礎模板","m2",10,8,80,""));
Add("待確認表",("模板","m2",10,9,90,"門窗工程"));
Add("未選舊版",("甲種模板","m2",100,90,9000,""));
using var ms=new MemoryStream();wb.SaveAs(ms);var bytes=ms.ToArray();var parser=new TenderExcelParser();
List<TenderImportRowDto> Parse(params string[] sheets)=>parser.Parse(new MemoryStream(bytes),"synthetic.xlsx",sheets);
var selected=new[]{"工程總表","甲表","乙表","任意名稱","基礎表","待確認表"};
var rows=Parse(selected);

Check(rows.Count==8 && rows.Sum(x=>x.Amount)==1170,"selected multi-sheet parser, original summary and old version excluded");
var report=TenderImportInspectionService.Build(rows);
Check(report.Rows.Count(x=>x.SuggestedMajorCategory=="結構體工程"&&x.ClassificationState=="Provisional")==6,"six provisional standard scope suggestions");
Check(report.Rows.Count(x=>x.ClassificationState=="Review")==1&&report.Rows.All(x=>x.ConfirmedMajorCategory==null),"conflict remains review, no silent confirmation");
Check(report.Rows.All(x=>x.RowToken.Length==64)&&report.MajorCategoryOptions.Contains("結構體工程"),"source-bound tokens and canonical categories");
var choices=report.Rows.Where(x=>x.SuggestedMajorCategory!=null).GroupBy(x=>x.SheetName).Select(g=>new TenderColumnSelection{
 SheetName=g.Key,RowClassifications=g.Select(x=>new TenderRowClassification{RowNumber=x.RowNumber,RowToken=x.RowToken,MajorCategory=x.SuggestedMajorCategory!}).ToList()
}).ToList();
List<TenderImportRowDto> Reparse(List<TenderColumnSelection> c)=>parser.Parse(new MemoryStream(bytes),"synthetic.xlsx",selected,columnSelections:c);
var classified=Reparse(choices);
Check(classified.Count(x=>x.ConfirmedMajorCategory!=null)==7&&classified.Count(x=>TenderRowClassification.Effective(x)=="結構體工程")==6,"explicit confirmations applied with automatic columns");
Check(classified.All(x=>x.Category1==rows.Single(y=>y.SheetName==x.SheetName&&y.RowNumber==x.RowNumber).Category1),"source category unchanged");
Check(classified.Where(x=>TenderRowClassification.Effective(x)=="結構體工程").Sum(x=>x.Amount)==1000,"effective selected scope includes material and service prices");
var first=choices[0].RowClassifications![0];var token=first.RowToken;first.RowToken="stale";
bool rejected=false;try{Reparse(choices);}catch(InvalidDataException){rejected=true;}
Check(rejected,"stale token rejected");first.RowToken=token;
var valid=first.MajorCategory;first.MajorCategory="invalid";rejected=false;try{Reparse(choices);}catch(InvalidDataException){rejected=true;}
Check(rejected,"invalid category rejected");first.MajorCategory=valid;
var clone=choices[0].RowClassifications!;clone.Add(first);rejected=false;try{Reparse(choices);}catch(InvalidDataException){rejected=true;}
Check(rejected,"duplicate row confirmation rejected");clone.RemoveAt(clone.Count-1);
var csv=System.Text.Encoding.UTF8.GetBytes("項次,工項名稱,規格,單位,數量,單價,複價,工程大項\n1,普通模板,,m2,10,30,300,\n");
var csvNames=parser.GetSheetNames(new MemoryStream(csv),"fixture.csv");
var csvRow=parser.Parse(new MemoryStream(csv),"fixture.csv",csvNames).Single();
var csvApplied=parser.Parse(new MemoryStream(csv),"fixture.csv",csvNames,columnSelections:new[]{new TenderColumnSelection{SheetName=csvRow.SheetName,RowClassifications=new(){new TenderRowClassification{RowNumber=csvRow.RowNumber,RowToken=TenderRowClassification.Token(csvRow),MajorCategory="結構體工程"}}}}).Single();
Check(csvApplied.ConfirmedMajorCategory=="結構體工程","converted CSV token applied after source conversion");
var duplicateRows=new[]{new TenderImportRowDto{SheetName="A",RowNumber=2,ItemName="普通模板",Unit="m2",Qty=10,UnitPrice=30,Amount=300},new TenderImportRowDto{SheetName="B",RowNumber=2,ItemName="普通模板",Unit="m2",Qty=10,UnitPrice=30,Amount=300}};
Check(TenderImportInspectionService.Build(duplicateRows).Rows.All(x=>x.Warnings.Any(w=>w.Contains("跨工作表"))),"cross-sheet identical detail warning; no silent deletion");
var today=HistoricalCloseDatePolicy.TodayTaiwan;
var req=new FinalBidImportRequest{ExcelBytes=bytes,FileName="synthetic.xlsx",ProjectName="D085 synthetic historical",ProjectType="住宅",StructureType="RC",City="臺中市",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=selected,ColumnSelections=choices};
var loadDictionary=typeof(SafeMaterialDictionary).GetMethod("Load",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!;
var dictionaryBefore=(SafeMaterialDictionary)loadDictionary.Invoke(null,new object[]{db})!;
var expectedMapping=rows.ToDictionary(x=>(x.SheetName,x.RowNumber),x=>dictionaryBefore.Decide(x.ItemName,x.Spec,x.Unit,x.Qty,units.CanConvert).Match?.MaterialId);
var imported=importer.Import(req,"fixture");
Check(imported.Success,"actual historical draft import "+imported.ErrorMessage);
var summary=JsonSerializer.SerializeToElement(imported.Data);
Check(summary.GetProperty("structuralAmount").GetDecimal()==1000&&summary.GetProperty("structuralPricedItemCount").GetInt32()==6,"historical import summary uses confirmed category");
var hist=await db.FinalBidItems.AsNoTracking().ToListAsync();
Console.WriteLine("D085 historical rows "+JsonSerializer.Serialize(hist.Select(x=>new{x.SheetName,x.RowNumber,x.ItemName,x.MajorCategoryOverride,x.MaterialId,x.MappingStatus})));
Check(hist.Count==8&&hist.Count(x=>x.MajorCategoryOverride!=null)==7,"seven explicit scope confirmations persisted");
Check(hist.All(x=>expectedMapping[(x.SheetName!,x.RowNumber!.Value)]==x.MaterialId),"manual scope does not alter existing dictionary decision");
Check(hist.Any(x=>x.MajorCategoryOverride=="結構體工程"&&x.ItemName.Contains("模板")&&x.MaterialId==null&&x.Amount>0),"unmapped template price remains included");
Check(hist.Where(x=>x.MajorCategoryOverride=="結構體工程").Sum(x=>x.Amount)==1000&&hist.Where(x=>x.MajorCategoryOverride=="結構體工程").All(x=>string.IsNullOrWhiteSpace(x.Category1)),"historical source preserved");
var meta=new AnalysisCaseMetadataRequest{CaseName="D085 target",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectDate=today};
var bad=await analysis.CreateFromUploadAsync(meta,bytes,"synthetic.xlsx",null,"fixture",CancellationToken.None,selected);
Check(!bad.Success&&await db.AnalysisCases.CountAsync()==0,"unconfirmed unknown source does not silently create analysis");
var conflict=await analysis.CreateFromUploadAsync(meta,bytes,"synthetic.xlsx",null,"fixture",CancellationToken.None,selected,choices);
Check(!conflict.Success&&conflict.ErrorMessage!.Contains("分類衝突")&&await db.AnalysisCases.CountAsync()==0,"known conflicting scope requires explicit confirmation");
var conflictRow=report.Rows.Single(x=>x.ClassificationState=="Review");
choices.Add(new TenderColumnSelection{SheetName=conflictRow.SheetName,RowClassifications=new(){new TenderRowClassification{RowNumber=conflictRow.RowNumber,RowToken=conflictRow.RowToken,MajorCategory="門窗工程"}}});
var good=await analysis.CreateFromUploadAsync(meta,bytes,"synthetic.xlsx",null,"fixture",CancellationToken.None,selected,choices);
Check(good.Success,"actual analysis upload with confirmed classifications "+good.ErrorMessage);
var ac=await db.AnalysisCases.AsNoTracking().SingleAsync();var v1=await db.AnalysisBidVersions.AsNoTracking().SingleAsync();
var items=await db.AnalysisBidItems.AsNoTracking().ToListAsync();
Check(items.Count==8&&items.Count(x=>x.MajorCategory=="結構體工程")==6&&items.Where(x=>x.MajorCategory=="結構體工程").Sum(x=>x.Amount)==1000,"analysis and historical same structural price scope");
Check(items.Where(x=>x.MajorCategory=="結構體工程").All(x=>x.SourceCategory1==null&&x.Note!.Contains("人工確認標準工程大項")),"analysis source and explicit review retained");
var price=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,v1.AnalysisBidVersionId,"結構體工程",8);
Check(price.Success,"actual price run "+price.ErrorMessage);
var saved=await db.AnalysisRuns.AsNoTracking().SingleAsync();using var j=JsonDocument.Parse(saved.ResultJson);
Check(j.RootElement.GetProperty("observedAmount").GetDecimal()==1000&&j.RootElement.GetProperty("trafficLight").GetString()=="Gray","correct amount; no approved history is Gray");
var next=await analysis.AddVersionFromUploadAsync(ac.AnalysisCaseId,bytes,"synthetic.xlsx",null,"fixture",CancellationToken.None,selected,choices);
Check(next.Success&&await db.AnalysisBidVersions.CountAsync()==2,"new version uses same classification confirmation");
Check(await db.AnalysisBidItems.CountAsync(x=>x.AnalysisBidVersionId==v1.AnalysisBidVersionId&&x.MajorCategory=="結構體工程")==6&&(await db.AnalysisRuns.AsNoTracking().SingleAsync()).ResultJson==saved.ResultJson,"prior version and run snapshot preserved");
Check(await db.HistoricalTransactions.CountAsync()==0,"draft remains isolated from material transactions");
// D088: manual target-only material scope review, same source and price.
var scope1=await analysis.GetVersionQuantityScopeAsync(ac.AnalysisCaseId,v1.AnalysisBidVersionId);
Check(scope1.Success,"original target scope readable");
var steel=report.Rows.Single(x=>x.ItemName=="竹節鋼筋 SD420");
var steelChoice=choices.Single(x=>x.SheetName==steel.SheetName).RowClassifications!.Single(x=>x.RowNumber==steel.RowNumber);
steelChoice.QuantityDecision="Concrete";
var invalidQuantity=await analysis.AddVersionFromUploadAsync(ac.AnalysisCaseId,bytes,"synthetic.xlsx",null,"fixture",CancellationToken.None,selected,choices);
Check(!invalidQuantity.Success&&await db.AnalysisBidVersions.CountAsync()==2,"incompatible quantity decision rejected");
steelChoice.QuantityDecision="Exclude";
var reviewed=await analysis.AddVersionFromUploadAsync(ac.AnalysisCaseId,bytes,"synthetic.xlsx",null,"fixture",CancellationToken.None,selected,choices);
Check(reviewed.Success&&await db.AnalysisBidVersions.CountAsync()==3,"manual quantity exclusion saved as V3");
var v3=await db.AnalysisBidVersions.AsNoTracking().SingleAsync(x=>x.VersionNo==3);
var scope3=JsonSerializer.SerializeToElement((await analysis.GetVersionQuantityScopeAsync(ac.AnalysisCaseId,v3.AnalysisBidVersionId)).Data,new JsonSerializerOptions(JsonSerializerDefaults.Web));
var steel3=scope3.GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("itemName").GetString()==steel.ItemName);
Check(steel3.GetProperty("status").GetString()=="Excluded"&&steel3.GetProperty("confirmedQuantityDecision").GetString()=="Exclude","saved scope uses explicit exclusion");
var dbsteel=await db.AnalysisBidItems.AsNoTracking().SingleAsync(x=>x.AnalysisBidVersionId==v3.AnalysisBidVersionId&&x.ItemName==steel.ItemName);
Check(dbsteel.Quantity==100&&dbsteel.Amount==300&&TargetQuantityReview.Read(dbsteel.SourceEvidenceJson)=="Exclude","quantity and price source unchanged");
Check(JsonDocument.Parse(dbsteel.SourceEvidenceJson!).RootElement.GetProperty("Quantity").GetProperty("Value").GetDecimal()==100,"original numeric evidence retained");
var newPrice=await analysis.RunMajorPriceAnalysisAsync(ac.AnalysisCaseId,v3.AnalysisBidVersionId,"結構體工程",8);
Check(newPrice.Success,"reviewed version can still run price analysis");
var newSaved=await db.AnalysisRuns.AsNoTracking().OrderByDescending(x=>x.AnalysisRunId).FirstAsync();
Check(JsonDocument.Parse(newSaved.ResultJson).RootElement.GetProperty("observedAmount").GetDecimal()==1000,"quantity exclusion does not reduce project price");
Check(JsonSerializer.Serialize((await analysis.GetVersionQuantityScopeAsync(ac.AnalysisCaseId,v1.AnalysisBidVersionId)).Data)==JsonSerializer.Serialize(scope1.Data),"old quantity scope unchanged");
Check((await db.AnalysisRuns.AsNoTracking().SingleAsync(x=>x.AnalysisRunId==saved.AnalysisRunId)).ResultJson==saved.ResultJson,"old price result unchanged");
Check(TargetQuantityReview.Options(new TenderImportRowDto{ItemName="預拌混凝土供料及施工",Unit="m3",Qty=5}).SequenceEqual(new[]{"Exclude"}),"bundled scope cannot force include");
Check(TargetQuantityReview.Options(new TenderImportRowDto{ItemName="異名材料",Unit="kg",Qty=5}).Contains("Rebar"),"unrecognized compatible material can be explicitly reviewed");
Check(TargetQuantityReview.Read("{\"TargetQuantityDecision\":\"bogus\"}")==null,"invalid saved decision ignored");
Console.WriteLine("D085 PASS "+checks);
