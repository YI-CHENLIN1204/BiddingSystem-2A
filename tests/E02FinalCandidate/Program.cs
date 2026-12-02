using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=e02_accuracy_fixture;Username=e02_accuracy_fixture;Password=e02_accuracy_fixture";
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
decimal D(string s)=>decimal.Parse(s,CultureInfo.InvariantCulture);
DateTime Dt(string s)=>DateTime.ParseExact(s,"yyyy-MM-dd",CultureInfo.InvariantCulture);
var dir=args.Single();
string[][] Rows(string name)=>File.ReadLines(Path.Combine(dir,name)).Skip(1).Select(x=>x.Split(',')).ToArray();
var projects=Rows("projects.csv");var truth=Rows("truth.csv").ToDictionary(x=>x[0],x=>new[]{D(x[1]),D(x[2]),D(x[3])});
var boq=Rows("boq.csv").GroupBy(x=>x[0]).ToDictionary(x=>x.Key,x=>x.ToArray());
Check(projects.Length==480&&truth.Count==480&&boq.Values.Sum(x=>x.Length)==1920,"frozen fixture counts");
var train=projects.Where(x=>Dt(x[9]).Year<=2021 && x[10]==(int.Parse(x[1].Split('-')[1])%2==1?"A":"B")).ToArray();
var test=projects.Where(x=>Dt(x[9]).Year>=2022).ToArray();
Check(train.Length==160&&test.Length==160&&!train.Select(x=>x[1]).Intersect(test.Select(x=>x[1])).Any(),"fixed grouped temporal holdout");
var refIds=new Dictionary<int,string>();
foreach(var x in train){
 var date=Dt(x[9]);var close=date.AddDays(30);var approved=DateTime.SpecifyKind(close.AddDays(1),DateTimeKind.Utc);
 var p=new ProjectMaster{ProjectName=x[0],ProjectType=x[2]=="residential"?"住宅":"廠房",StructureType="RC",City=x[4],TotalFloorArea=D(x[5]),SiteArea=D(x[6]),FloorCount=int.Parse(x[7]),BasementFloorCount=int.Parse(x[8]),StartDate=null,CloseDate=close,HistoryStatus="Approved",HistoryApprovedAt=approved};
 db.Add(p);await db.SaveChangesAsync();refIds[p.ProjectId]=x[0];
 foreach(var b in boq[x[0]]){
   bool isMaterial=b[2]=="material";var m=b[3]=="kg"?material:concrete;
   var line=new FinalBidItem{ProjectMasterId=p.ProjectId,SourceFileName="controlled.xlsx",Category1="結構體工程",ItemName=b[1],Unit=b[3],Qty=D(b[4]),UnitPrice=D(b[5]),Amount=D(b[6]),MaterialId=isMaterial?m.MaterialId:null,CreatedAt=approved,UpdatedAt=approved};
   db.Add(line);await db.SaveChangesAsync();
   if(isMaterial)db.Add(new HistoricalTransaction{ProjectMasterId=p.ProjectId,MaterialId=m.MaterialId,FinalBidItemId=line.FinalBidItemId,ActualQuantity=D(b[4]),TransactionDate=approved});
 }
 await db.SaveChangesAsync();
}
Check(await db.ProjectMasters.CountAsync()==160&&await db.FinalBidItems.CountAsync()==640&&await db.HistoricalTransactions.CountAsync()==320,"only historical training data seeded, labor only in price");
db.ChangeTracker.Clear();
var audit=new AuditLogService(db);var settings=new EstimationSettingsService(db,audit);var sim=new ProjectSimilarityService(db,settings);var units=new UnitConversionService(db);
var qs=new DetectionCategoryRangeService(db,sim,settings,units);var ps=new MajorCategoryPriceRangeService(db,sim,settings);
var output=new List<Observation>();
foreach(var x in test){
 var date=Dt(x[9]);var t=new ProjectSimilarityTargetDto{ProjectType=x[2]=="residential"?"住宅":"廠房",StructureType="RC",City=x[4],TotalFloorArea=D(x[5]),SiteArea=D(x[6]),FloorCount=int.Parse(x[7]),BasementFloorCount=int.Parse(x[8]),ProjectDate=date,UseCloseDate=true};
 var y=truth[x[0]];
 foreach(var method in new[]{"A","C"})
 for(int i=0;i<3;i++){
   int top=method=="A"?8:160;
   decimal? lo,mid,hi;IEnumerable<int> ids;bool enough;
   if(i==2){var res=await ps.EstimateAsync(new MajorCategoryPriceRangeRequest{Target=t,MajorCategory="結構體工程",TopCount=top});
     if(!res.Success||res.Data is not MajorCategoryPriceRangeResultDto p)throw new Exception(res.ErrorMessage);
     (lo,mid,hi,enough)=(p.LowerAmount,p.MedianAmount,p.UpperAmount,p.HasEnoughSamples);ids=p.References.Select(z=>z.ProjectId);}
   else{var res=await qs.EstimateAsync(i==0?cc.DetectionCategoryId:category.DetectionCategoryId,new DetectionCategoryRangeRequest{Target=t,TopCount=top});
     if(!res.Success||res.Data is not DetectionCategoryRangeResultDto q)throw new Exception(res.ErrorMessage);
     (lo,mid,hi,enough)=(q.LowerQuantity,q.MedianQuantity,q.UpperQuantity,q.HasEnoughSamples);ids=q.References.Select(z=>z.ProjectId);}
   var refs=ids.ToArray();
   if(refs.Any(z=>!refIds.ContainsKey(z)||refIds[z].StartsWith(x[1]+"-")))throw new Exception("leaked holdout");
   if(enough && (refs.Length<5||lo==null||mid==null||hi==null||lo>mid||mid>hi))throw new Exception("invalid range");
   Check(enough && refs.Length==(method=="A"?8:80),"fixed reference count "+method+" "+x[0]+" "+i);
   output.Add(new(method,x[0],x[1],x[2],i,y[i],enough?lo:null,enough?mid:null,enough?hi:null,refs.Length));
 }
}
Check(output.Count==960,"960 actual C# service requests completed");
foreach(var g in output.GroupBy(x=>new{x.Method,x.Pair,x.Scope}))
    if(g.Count()!=2||g.Select(x=>x.Mid).Distinct().Count()!=1)throw new Exception("identical inputs diverged");
File.WriteAllText("e02-r28-current.json",JsonSerializer.Serialize(output,new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine("R28 CSHARP REPLAY COMPLETE; synthetic only");
record Observation(string Method,string Id,string Pair,string Type,int Scope,decimal Truth,decimal? Lo,decimal? Mid,decimal? Hi,int References);
