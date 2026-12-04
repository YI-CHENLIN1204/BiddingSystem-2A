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


// D129 optional dedicated workflow. The connection above is hard-coded to the
// disposable CI database; never pass production credentials to this fixture.
if(Environment.GetEnvironmentVariable("D129_CORE_REVIEW_FIXTURE")=="1")
{
    var startChecks=checks;
    using var source=new MemoryStream(Workbook("d129-review",1));
    using var wb=new XLWorkbook(source);
    var sheet=wb.Worksheet("結構體工程");
    sheet.Cell(2,2).Value="竹節鋼筋材料 1F柱牆";
    sheet.Cell(2,3).Value="SD420 D19/D22";
    sheet.Cell(4,2).Value="預拌混凝土 1F柱牆";
    sheet.Cell(4,3).Value="3500psi";
    using var output=new MemoryStream();
    wb.SaveAs(output,new SaveOptions{EvaluateFormulasBeforeSaving=true});
    var req=new FinalBidImportRequest{ExcelBytes=output.ToArray(),FileName="d129-review.xlsx",ProjectName="TEST D129 core review",ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
    var import=importer.Import(req,"fixture");
    Check(import.Success,"D129 synthetic import: "+import.ErrorMessage);
    db.ChangeTracker.Clear();
    var project=await db.ProjectMasters.SingleAsync(x=>x.ProjectName==req.ProjectName);
    var id=project.ProjectId;
    var lines=await db.FinalBidItems.AsNoTracking().Where(x=>x.ProjectMasterId==id).OrderBy(x=>x.FinalBidItemId).ToListAsync();
    Check(lines.Count==4 && lines.Sum(x=>x.Amount)==348000m && project.HistoryStatus=="Draft","D129 draft and source amount");
    var steel=lines.Single(x=>x.ItemName.StartsWith("竹節鋼筋材料"));
    var cement=lines.Single(x=>x.ItemName.StartsWith("預拌混凝土"));
    Check(steel.MappingStatus=="Pending" && cement.MappingStatus=="Pending" && steel.MaterialId==null && cement.MaterialId==null,"D129 candidates remain pending");
    var dictionaryBefore=await db.ItemDictionaries.CountAsync();
    var query=new FinalBidQueryService(db,units);
    var json=new JsonSerializerOptions(JsonSerializerDefaults.Web);
    JsonElement Items()
    {
        var response=query.GetMappingItems(id,"All",null,null,null,null,null,1,200);
        Check(response.Success,"D129 mapping query success");
        return JsonSerializer.SerializeToElement(response.Data,json).GetProperty("items");
    }
    var candidates=Items().EnumerateArray().Where(x=>x.GetProperty("coreIdentityReview").ValueKind!=JsonValueKind.Null).ToArray();
    Check(candidates.Length==2 && candidates.All(x=>x.GetProperty("materialId").ValueKind==JsonValueKind.Null),"D129 two display-only candidates");
    var denied=mapping.UpdateMaterialMapping(steel.FinalBidItemId,material.MaterialId,"fixture");
    Check(!denied.Success && denied.ErrorType==ServiceErrorType.Validation,"D129 missing explicit confirmation rejected");
    db.ChangeTracker.Clear();
    var wrong=mapping.UpdateMaterialMapping(steel.FinalBidItemId,concrete.MaterialId,"fixture",true);
    Check(!wrong.Success && wrong.ErrorType==ServiceErrorType.Validation,"D129 incompatible physical unit rejected");
    db.ChangeTracker.Clear();
    Check(await db.FinalBidItems.AsNoTracking().CountAsync(x=>x.ProjectMasterId==id && x.MappingStatus=="Pending")==4 &&
        await db.ItemDictionaries.CountAsync()==dictionaryBefore && !await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id),"D129 rejected requests leave mapping dictionary history unchanged");
    foreach(var (line,master) in new[]{(steel,material),(cement,concrete)})
    {
        var approved=mapping.UpdateMaterialMapping(line.FinalBidItemId,master.MaterialId,"fixture",true);
        Check(approved.Success,"D129 confirmed material: "+approved.ErrorMessage);
        db.ChangeTracker.Clear();
        var saved=await db.FinalBidItems.AsNoTracking().SingleAsync(x=>x.FinalBidItemId==line.FinalBidItemId);
        Check(saved.MappingStatus=="Manual" && saved.MaterialId==master.MaterialId && saved.MatchedKeyword==null &&
            saved.Qty==line.Qty && saved.Amount==line.Amount && saved.UnitPrice==line.UnitPrice,"D129 manual preserves source and does not create alias");
    }
    var stale=mapping.UpdateMaterialMapping(steel.FinalBidItemId,material.MaterialId,"fixture",true);
    Check(!stale.Success && stale.ErrorType==ServiceErrorType.Conflict,"D129 stale repeat confirmation rejected");
    db.ChangeTracker.Clear();
    foreach(var line in lines.Where(x=>x.ItemName.Contains("工資")))
    {
        Check(final.ExcludeQuantityHistory(line.FinalBidItemId,"fixture").Success,"D129 labor exclusion");
        db.ChangeTracker.Clear();
    }
    Check(await db.ItemDictionaries.CountAsync()==dictionaryBefore,"D129 no dictionary learning");
    Check(!await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted),"D129 Draft no active quantity history");
    var mapped=Items().EnumerateArray().ToArray();
    Check(mapped.Count(x=>x.GetProperty("contributesQuantityHistory").GetBoolean())==2 &&
        mapped.All(x=>x.GetProperty("contributesStructuralPrice").GetBoolean()) &&
        mapped.All(x=>x.GetProperty("coreIdentityReview").ValueKind==JsonValueKind.Null),"D129 confirmed quantity and retained price candidates separated");
    var publication=await manager.PublishHistoryAsync(id,"fixture",Guid.NewGuid());
    Check(publication.Success,"D129 actual publication: "+publication.ErrorMessage);
    db.ChangeTracker.Clear();
    var transactions=await db.HistoricalTransactions.AsNoTracking().Where(x=>x.ProjectMasterId==id&&!x.IsDeleted).ToListAsync();
    Check(transactions.Count==2 && transactions.Single(x=>x.MaterialId==material.MaterialId).ActualQuantity==1000m &&
        transactions.Single(x=>x.MaterialId==concrete.MaterialId).ActualQuantity==100m,"D129 published exact physical quantity; no labor");
    var summary=await manager.GetTwoASummaryAsync(id);
    Check(summary.Success && JsonSerializer.SerializeToElement(summary.Data,json).GetProperty("structuralAmount").GetDecimal()==348000m,"D129 published full structural price retained");
    var reopen=await manager.ReopenHistoryReviewAsync(id,"fixture",Guid.NewGuid());
    Check(reopen.Success,"D129 reopen isolated project: "+reopen.ErrorMessage);
    db.ChangeTracker.Clear();
    Check(!await db.HistoricalTransactions.AnyAsync(x=>x.ProjectMasterId==id&&!x.IsDeleted) &&
        await db.ProjectMasters.CountAsync(x=>x.HistoryStatus=="Approved")==5,"D129 reopened, original five approved remain");
    Console.WriteLine($"D129 CORE REVIEW POSTGRES PASS: {checks-startChecks} checks");
}


// D130 browser-only fixture: two identical source material rows, distinct
// quantities, and one independent concrete candidate. No production data.
if(Environment.GetEnvironmentVariable("D130_CORE_BROWSER_FIXTURE")=="1")
{
    using var input=new MemoryStream(Workbook("d130-review",1));
    using var book=new XLWorkbook(input);
    var ws=book.Worksheet("結構體工程");
    ws.Cell(2,2).Value="竹節鋼筋材料 2F柱牆";
    ws.Cell(2,3).Value="SD420 D19/D22";
    ws.Cell(4,2).Value="預拌混凝土 2F柱牆";
    ws.Cell(4,3).Value="3500psi";
    ws.Row(2).CopyTo(ws.Row(6));
    ws.Cell(6,1).Value="5";
    ws.Cell(6,5).Value=500m;
    ws.Cell(6,7).FormulaA1="E6*F6";
    using var stream=new MemoryStream();
    book.SaveAs(stream,new SaveOptions{EvaluateFormulasBeforeSaving=true});
    var req=new FinalBidImportRequest{ExcelBytes=stream.ToArray(),FileName="d130-review.xlsx",ProjectName="TEST D130 browser review",ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
    Check(importer.Import(req,"fixture").Success,"D130 synthetic import");
    db.ChangeTracker.Clear();
    var draft=await db.ProjectMasters.SingleAsync(x=>x.ProjectName==req.ProjectName);
    var rows=await db.FinalBidItems.AsNoTracking().Where(x=>x.ProjectMasterId==draft.ProjectId).ToListAsync();
    Check(rows.Count==5 && rows.Sum(x=>x.Amount)==363000m && draft.HistoryStatus=="Draft","D130 five source lines, conserved price");
    Check(rows.Count(x=>x.ItemName.StartsWith("竹節鋼筋材料") && x.MappingStatus=="Pending" && x.MaterialId==null)==2,"D130 two same-source pending steel rows");
    File.WriteAllText(Path.Combine(dir,"d130-draft-id.txt"),draft.ProjectId.ToString(CultureInfo.InvariantCulture));
}

 
// D147: synthetic labels/values only; exercise actual import and qualified dictionary.
if(Environment.GetEnvironmentVariable("D147_BUNDLED_SCOPE_FIXTURE")=="1")
{
    var startChecks=checks;
    Check(TwoAScopePolicy.IsExplicitSupplyAndInstall("鋼筋及綁紮","SD420"),"D148 explicit steel bundle");
    Check(TwoAScopePolicy.IsExplicitSupplyAndInstall("預拌混凝土及壓送搗築","3500psi"),"D148 explicit concrete bundle");
    Check(!TwoAScopePolicy.IsExplicitSupplyAndInstall("鋼筋及綁紮分開計價","SD420"),"D148 separate billing not bundled");
    Check(!TwoAScopePolicy.IsExplicitSupplyAndInstall("預拌混凝土","不含混凝土及壓送搗築"),"D148 negated bundle");
    Check(!TwoAScopePolicy.IsExplicitSupplyAndInstall("鋼筋材料","SD420"),"D148 material-only unchanged");
    Check(!TwoAScopePolicy.IsExplicitSupplyAndInstall("鋼筋綁紮工資",""),"D148 bare labor not bundled");
    const string steelName="鋼筋及綁紮", steelSpec="SD420 D19";
    const string concreteName="預拌混凝土及壓送搗築", concreteSpec="3500psi";
    byte[] ScopeWorkbook()
    {
        using var input=new MemoryStream(Workbook("d147",1));
        using var book=new XLWorkbook(input);
        var ws=book.Worksheet("結構體工程");
        ws.Cell(2,2).Value=steelName; ws.Cell(2,3).Value=steelSpec;
        ws.Cell(4,2).Value=concreteName; ws.Cell(4,3).Value=concreteSpec;
        using var output=new MemoryStream();
        book.SaveAs(output,new SaveOptions{EvaluateFormulasBeforeSaving=true});
        return output.ToArray();
    }
    async Task<int> ImportScope(string tag)
    {
        var req=new FinalBidImportRequest{ExcelBytes=ScopeWorkbook(),FileName="d147.xlsx",ProjectName="TEST D147 "+tag,ProjectType="住宅",StructureType="RC",City="臺中市",ProjectMonth="",CloseDate=today.AddYears(-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,IncludedSheetNames=["結構體工程"]};
        Check(importer.Import(req,"fixture").Success,"D147 import "+tag);
        db.ChangeTracker.Clear();
        return (await db.ProjectMasters.AsNoTracking().SingleAsync(x=>x.ProjectName==req.ProjectName)).ProjectId;
    }
    var query=new FinalBidQueryService(db,units);
    var json=new JsonSerializerOptions(JsonSerializerDefaults.Web);
    JsonElement[] Inspect(int id,string tag)
    {
        var response=query.GetMappingItems(id,"All",null,null,null,null,null,1,200);
        Check(response.Success,"D147 query "+tag);
        var all=JsonSerializer.SerializeToElement(response.Data,json).GetProperty("items").EnumerateArray().ToArray();
        Check(all.Length==4 && all.Sum(x=>x.GetProperty("amount").GetDecimal())==348000m &&
            all.All(x=>x.GetProperty("contributesStructuralPrice").GetBoolean()),"D147 preserved structural amount "+tag);
        var bundled=all.Where(x=>x.GetProperty("itemName").GetString() is steelName or concreteName).ToArray();
        Check(bundled.Length==2,"D147 both combined rows "+tag);
        foreach(var row in bundled)
            Console.WriteLine("D147 scope "+tag+" "+row.GetProperty("mappingStatus").GetString()+" quantity="+row.GetProperty("contributesQuantityHistory").GetBoolean());
        return bundled;
    }
    var without=await ImportScope("without alias");
    var first=Inspect(without,"without alias");
    Check(first.All(x=>!x.GetProperty("contributesQuantityHistory").GetBoolean()),"D147 no unreviewed bundle quantity without alias");
    // Simulate pre-existing qualified aliases from an older dictionary.
    db.ItemDictionaries.AddRange(
        new ItemDictionary{Keyword=SafeMaterialDictionary.Normalize(steelName)+" | "+SafeMaterialDictionary.Normalize(steelSpec),Material_Id=material.MaterialId},
        new ItemDictionary{Keyword=SafeMaterialDictionary.Normalize(concreteName)+" | "+SafeMaterialDictionary.Normalize(concreteSpec),Material_Id=concrete.MaterialId});
    await db.SaveChangesAsync(); db.ChangeTracker.Clear();
    var withAlias=await ImportScope("with alias");
    var second=Inspect(withAlias,"with alias");
    Check(!await db.HistoricalTransactions.AnyAsync(x=>(x.ProjectMasterId==without||x.ProjectMasterId==withAlias)&&!x.IsDeleted),"D147 no active draft history");
    Check(second.All(x=>!x.GetProperty("contributesQuantityHistory").GetBoolean()),"D147 legacy exact alias must not bypass bundle quantity review");
    Console.WriteLine($"D147 BUNDLED SCOPE PASS: {checks-startChecks} checks");
}
