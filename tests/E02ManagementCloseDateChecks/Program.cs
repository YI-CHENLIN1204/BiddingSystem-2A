using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

const string conn="Host=127.0.0.1;Port=5432;Database=e02_management_fixture;Username=e02_management_fixture;Password=e02_management_fixture";
using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
int n=0;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name); n++; Console.WriteLine("PASS: "+name);}
Check(await db.Database.EnsureCreatedAsync(),"isolated schema");
var p=new ProjectMaster{ProjectName="fixture",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,HistoryStatus="Draft"};
db.Add(p); await db.SaveChangesAsync();
var audit=new AuditLogService(db); var units=new UnitConversionService(db);
var service=new ProjectManagementService(db,audit,new FinalBidService(db,units,audit));
ProjectSaveRequest req(string? close)=>new(){ProjectName="fixture",ProjectType="住宅",StructureType="RC",City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=0,ProjectMonth="",CloseDate=close};
Check((await service.UpdateProjectAsync(p.ProjectId,req("2024-06-15"),"fixture")).Success,"save verified closure without inventing start");
Check(p.CloseDate==new DateTime(2024,6,15)&&p.StartDate==null,"exact date stored");
Check((await service.GetProjectAsync(p.ProjectId)).Data is ProjectManagementDto dto && dto.CloseDate==new DateTime(2024,6,15),"detail returns closure");
Check((await service.GetProjectsAsync()).Single().CloseDate==new DateTime(2024,6,15),"list returns closure");
Check((await service.UpdateProjectAsync(p.ProjectId,req(null),"fixture")).Success && p.CloseDate==new DateTime(2024,6,15),"omitted date preserves existing");
foreach(var bad in new[]{"2024-02-30","2024-06","2099-12-31"})
 Check(!(await service.UpdateProjectAsync(p.ProjectId,req(bad),"fixture")).Success && p.CloseDate==new DateTime(2024,6,15),"reject invalid or future date "+bad);
Check((await service.UpdateProjectAsync(p.ProjectId,req(""),"fixture")).Success && p.CloseDate==null,"explicit clear remains unknown");
p.HistoryStatus="Approved"; await db.SaveChangesAsync();
Check((await service.UpdateProjectAsync(p.ProjectId,req("2024-06-15"),"fixture")).ErrorType==ServiceErrorType.Conflict && p.CloseDate==null,"approved history lock preserved");
Console.WriteLine($"MANAGEMENT CLOSE DATE PASS {n}");
