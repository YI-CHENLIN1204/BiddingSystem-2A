using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;
using System.Text.Json;
const string conn="Host=127.0.0.1;Port=5432;Database=e02_import_fixture;Username=e02_import_fixture;Password=e02_import_fixture";
using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
int n=0;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name); n++; Console.WriteLine("PASS: "+name);}
Check(await db.Database.EnsureCreatedAsync(),"isolated schema");
var kg=new UnitMaster{UnitName="kg",UnitCategory=new UnitCategory{CategoryName="重量",AllowConversion=true},ToBaseFactor=1,IsBaseUnit=true,IsActive=true};
var m=new MaterialMaster{MaterialName="鋼筋",UnitMaster=kg,MaterialCategory=new MaterialCategory{CategoryName="結構體工程"},IsActive=true};
var cat=new DetectionCategory{MajorCategoryName="結構體工程",DetectionCategoryName="鋼筋",UnitMaster=kg,IsActive=true};
db.AddRange(m,cat);await db.SaveChangesAsync();
db.Add(new DetectionCategoryMaterialMap{MaterialId=m.MaterialId,DetectionCategoryId=cat.DetectionCategoryId,CreatedAt=DateTime.UtcNow,UpdatedAt=DateTime.UtcNow,IsActive=true});await db.SaveChangesAsync();
var audit=new AuditLogService(db);var units=new UnitConversionService(db);var final=new FinalBidService(db,units,audit);var importer=new FinalBidImportService(db,final,audit);
var req=Request("closed",2,"kg");req.ProjectMonth="";req.CloseDate="2024-06-15";
var res=importer.Import(req,"fixture");Check(res.Success,"real XLSX import with closure date: "+res.ErrorMessage);
var p=await db.ProjectMasters.SingleAsync();
Check(p.CloseDate==new DateTime(2024,6,15)&&p.StartDate==null&&p.HistoryStatus=="Draft","date stored without guessed start; remains draft");
Check(await db.FinalBidItems.CountAsync()==1 && (await db.FinalBidItems.SingleAsync()).Amount==4000m,"original line amount preserved");
Check(!await db.HistoricalTransactions.AnyAsync(),"draft does not enter quantity history");
var missing=Request("unknown",3,"kg");missing.ProjectMonth="";missing.CloseDate="";
Check(importer.Import(missing,"fixture").Success,"unknown closure accepted as draft");
Check((await db.ProjectMasters.SingleAsync(x=>x.ProjectName=="unknown")).CloseDate==null,"unknown remains null");
var legacy=Request("legacy",4,"kg");
Check(importer.Import(legacy,"fixture").Success,"legacy request remains compatible");
Check((await db.ProjectMasters.SingleAsync(x=>x.ProjectName=="legacy")).StartDate==new DateTime(2025,1,1),"legacy start preserved");
foreach(var bad in new[]{"2024-02-30","2099-01-01"}){var invalid=Request("invalid",5,"kg");invalid.CloseDate=bad;Check(!importer.Import(invalid,"fixture").Success,"reject invalid/future close "+bad);}
Check(await db.ProjectMasters.CountAsync()==3,"invalid dates write no projects");
var now=DateTime.UtcNow;var cutoff=HistoricalCloseDatePolicy.ApprovalCutoffUtc(HistoricalCloseDatePolicy.TodayTaiwan);
var all=await db.ProjectMasters.ToListAsync();
foreach(var x in all){x.HistoryStatus="Approved";x.HistoryApprovedAt=cutoff.AddDays(-1);}
foreach(var x in all){db.Add(new HistoricalTransaction{ProjectMasterId=x.ProjectId,MaterialId=m.MaterialId,ActualQuantity=1000,TransactionDate=now});}
await db.SaveChangesAsync();
db.EstimationSettings.Add(new EstimationSetting{SettingsId=1,TopK=8,MinimumSampleCount=5,LowerQuantile=.15m,MedianQuantile=.5m,UpperQuantile=.85m,SimilarityExponent=1,TimeHalfLifeYears=3,MinimumSimilarityScore=0,StructureWeight=25,AreaWeight=30,SiteAreaWeight=10,FloorWeight=15,YearWeight=10,CityWeight=10,AreaDifferenceCutoffRatio=1,SiteAreaDifferenceCutoffRatio=1,GroundFloorPenaltyRatio=.1m,BasementFloorPenaltyRatio=.15m,YearDifferenceCutoffYears=20,UpdatedAt=now});
await db.SaveChangesAsync();
// Readiness fixture explicitly assumes reviewer-confirmed category; import itself remains Draft.
await db.FinalBidItems.ExecuteUpdateAsync(x=>x.SetProperty(y=>y.MajorCategoryOverride,"結構體工程"));
var settings=new EstimationSettingsService(db,audit);var sim=new ProjectSimilarityService(db,settings);
var prices=new MajorCategoryPriceRangeService(db,sim,settings);
var readiness=JsonSerializer.SerializeToElement((await prices.GetReadinessAsync()).Data);
Check(readiness.GetProperty("availableProjectCount").GetInt32()==1,"price readiness excludes missing closure");
var qready=JsonSerializer.SerializeToElement(new DetectionCategoryService(db,units,audit).GetReadiness().Data);
Check(qready.GetProperty("items")[0].GetProperty("historicalProjectCount").GetInt32()==1,"quantity readiness excludes missing closure");
Check((await sim.GetScoredCandidateProjectsAsync(all.Single(x=>x.ProjectName=="unknown").ProjectId)).Single().ProjectId==p.ProjectId,"ID similarity works without start and selects closure cohort");
Console.WriteLine($"IMPORT CLOSE DATE PASS {n}");
    FinalBidImportRequest Request(string name, int qty, string unit,
        string itemName = "竹節鋼筋", string[]? specs = null)
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add("結構體工程");
        string[] headers = ["項次", "工項名稱", "規格", "單位", "數量", "單價", "複價"];
        for (int i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        specs ??= ["SD420"];
        for (int i = 0; i < specs.Length; i++)
        {
            int row = i + 2;
            sheet.Cell(row, 1).Value = (i + 1).ToString();
            sheet.Cell(row, 2).Value = itemName;
            sheet.Cell(row, 3).Value = specs[i];
            sheet.Cell(row, 4).Value = unit;
            sheet.Cell(row, 5).Value = qty;
            sheet.Cell(row, 6).Value = 2000;
            sheet.Cell(row, 7).Value = qty * 2000;
        }
        using var bytes = new MemoryStream();
        book.SaveAs(bytes);
        return new FinalBidImportRequest
        {
            ExcelBytes = bytes.ToArray(), FileName = name + ".xlsx", ProjectName = name,
            ProjectType = "住宅", StructureType = "RC", City = "臺中市", ProjectMonth = "2025-01",
            TotalFloorArea = 2000, SiteArea = 500, FloorCount = 5, BasementFloorCount = 0,
            IncludedSheetNames = ["結構體工程"]
        };
    }

