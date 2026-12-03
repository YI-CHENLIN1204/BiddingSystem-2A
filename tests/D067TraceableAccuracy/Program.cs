using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

// Closure mode acceptance: dedicated disposable CI DB, no production credentials.
const string conn = "Host=127.0.0.1;Port=5432;Database=e03_tier_fixture;Username=e03_tier_fixture;Password=e03_tier_fixture";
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
// All dates are eligibility-fixture dates in isolated PG, not actual historical availability.
var data=JsonDocument.Parse(File.ReadAllText(args.Single())).RootElement;
string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
decimal D(JsonElement x,string k)=>decimal.Parse(S(x,k),CultureInfo.InvariantCulture);
int I(JsonElement x,string k)=>int.Parse(S(x,k),CultureInfo.InvariantCulture);
var train=data.GetProperty("train").EnumerateArray().ToArray();var test=data.GetProperty("test").EnumerateArray().ToArray();
Check(train.Length==24&&test.Length==24&&!train.Select(x=>S(x,"group")).Intersect(test.Select(x=>S(x,"group"))).Any(),"24 training and 24 holdout cases; no geometry group overlap");
var boq=data.GetProperty("train_boq").EnumerateArray().GroupBy(x=>S(x,"project_id")).ToDictionary(g=>g.Key,g=>g.ToArray());
var truth=data.GetProperty("test_truth").EnumerateArray().ToDictionary(x=>S(x,"project_id"),x=>new[]{D(x,"concrete_m3"),D(x,"rebar_kg"),D(x,"selected_direct_amount")});
Check(boq.Count==24&&truth.Count==24&&boq.Values.Sum(x=>x.Length)==672,"training BOQ only; test truth separate");
var date=new DateTime(2026,1,25);var close=date.AddDays(-3);var approved=DateTime.SpecifyKind(date.AddDays(-2),DateTimeKind.Utc);
decimal Site(JsonElement x)=>((I(x,"nx")*I(x,"span_mm")+I(x,"column_mm"))/1000m+6)*((I(x,"ny")*I(x,"span_mm")+I(x,"column_mm"))/1000m+6);
var refIds=new Dictionary<int,string>();
foreach(var x in train){
 var pid=S(x,"project_id");
 var p=new ProjectMaster{ProjectName=pid,ProjectType=S(x,"use"),StructureType="RC",City="臺南市",TotalFloorArea=D(x,"total_floor_area_m2"),SiteArea=Site(x),FloorCount=I(x,"floors"),BasementFloorCount=0,StartDate=null,CloseDate=close,HistoryStatus="Approved",HistoryApprovedAt=approved};
 db.Add(p);await db.SaveChangesAsync();refIds[p.ProjectId]=pid;
 foreach(var b in boq[pid]){
   bool physical=S(b,"count_in_core_material_quantity")=="True";
   var m=S(b,"unit")=="kg"?material:concrete;
   var line=new FinalBidItem{ProjectMasterId=p.ProjectId,SourceFileName="D062-public-synthetic.xlsx",Category1="結構體工程",ItemName=S(b,"item")+" "+S(b,"scope"),Unit=S(b,"unit"),Qty=D(b,"quantity"),UnitPrice=D(b,"unit_price_ntd"),Amount=D(b,"amount_ntd"),MaterialId=physical?m.MaterialId:null,CreatedAt=approved,UpdatedAt=approved};
   db.Add(line);await db.SaveChangesAsync();
   if(physical)db.Add(new HistoricalTransaction{ProjectMasterId=p.ProjectId,MaterialId=m.MaterialId,FinalBidItemId=line.FinalBidItemId,ActualQuantity=D(b,"quantity"),TransactionDate=approved});
 }
 await db.SaveChangesAsync();
}
Check(await db.ProjectMasters.CountAsync()==24&&await db.FinalBidItems.CountAsync()==672&&await db.HistoricalTransactions.CountAsync()==288,"only 24 training cases; template and auxiliary price only");
db.ChangeTracker.Clear();
var audit=new AuditLogService(db);var settings=new EstimationSettingsService(db,audit);var sim=new ProjectSimilarityService(db,settings);var units=new UnitConversionService(db);
var qs=new DetectionCategoryRangeService(db,sim,settings,units);var ps=new MajorCategoryPriceRangeService(db,sim,settings);
var preprocess=new TwoAPreprocessService(units);var analysis=new TwoAQuantityAnalysisService(db,qs,units);
var factors=new[]{1m,.9m,1.1m,.8m,1.2m,.7m,1.3m,.5m,1.5m};
var output=new List<Observation>();
var fixedRanges=new Dictionary<string,(decimal?,decimal?,decimal?,string)>();
void Save(JsonElement x,int scope,decimal factor,decimal truthValue,decimal? observed,string status,string light,decimal? lo,decimal? mid,decimal? hi,IEnumerable<int> refs){
 var ids=refs.ToArray();var pid=S(x,"project_id");
 if(ids.Any(z=>!refIds.ContainsKey(z)))throw new Exception("holdout leakage");
 if(observed!=truthValue*factor)throw new Exception("unexpected observed value");
 if(light!="Gray"&&light!="Red"&&light!="Green")throw new Exception("unexpected light");
 if(light=="Red"&&status!="Low"&&status!="High"||light=="Green"&&status!="Normal")throw new Exception("inconsistent status");
 var k=pid+":"+scope;var tuple=(lo,mid,hi,string.Join(",",ids));
 if(factor==1m)fixedRanges.Add(k,tuple);else if(fixedRanges[k]!=tuple)throw new Exception("range changed with observed input");
 output.Add(new(pid,S(x,"group"),S(x,"use"),scope,factor,truthValue,observed,status,light,lo,mid,hi,ids.Select(z=>refIds[z]).ToArray()));
}
foreach(var x in test){
 var t=new ProjectSimilarityTargetDto{ProjectType=S(x,"use"),StructureType="RC",City="臺南市",TotalFloorArea=D(x,"total_floor_area_m2"),SiteArea=Site(x),FloorCount=I(x,"floors"),BasementFloorCount=0,ProjectDate=date,UseCloseDate=true};
 var y=truth[S(x,"project_id")];
 foreach(var factor in factors){
  for(int scope=0;scope<2;scope++){
   var name=scope==0?"預拌混凝土":"竹節鋼筋 SD420";var unit=scope==0?"m3":"kg";
   var input=preprocess.Build(77,[new OneDSavedResultItem{Chapter="結構體工程",Name=name,Unit=unit,Quantity=y[scope]*factor}]);
   var res=await analysis.AnalyzeAsync(77,input,new TwoAQuantityAnalysisRequest{Target=t,TopCount=8});
   if(!res.Success||res.Data is not TwoAQuantityAnalysisResultDto q)throw new Exception(res.ErrorMessage);
   var item=q.Items.Single();var range=item.Range;
   Save(x,scope,factor,y[scope],item.ObservedQuantity,item.AnalysisStatus,item.TrafficLight,range?.LowerQuantity,range?.MedianQuantity,range?.UpperQuantity,range?.References.Select(z=>z.ProjectId)??Enumerable.Empty<int>());
  }
  var price=await ps.EstimateAsync(new MajorCategoryPriceRangeRequest{Target=t,MajorCategory="結構體工程",ObservedAmount=y[2]*factor,TopCount=8});
  if(!price.Success||price.Data is not MajorCategoryPriceRangeResultDto p)throw new Exception(price.ErrorMessage);
  Save(x,2,factor,y[2],p.ObservedAmount,p.AnalysisStatus,p.TrafficLight,p.LowerAmount,p.MedianAmount,p.UpperAmount,p.References.Select(z=>z.ProjectId));
 }
}
Check(output.Count==648&&fixedRanges.Count==72,"648 actual service calls, 72 base observations, invariant ranges");
Check(await db.ProjectMasters.CountAsync()==24&&await db.FinalBidItems.CountAsync()==672&&await db.HistoricalTransactions.CountAsync()==288,"isolated history unchanged");
File.WriteAllText("d067-observations.json",JsonSerializer.Serialize(output));Console.WriteLine("D067 CSHARP COMPLETE "+output.Count);
record Observation(string Id,string Pair,string Type,int Scope,decimal Factor,decimal Truth,decimal? Observed,string Status,string Light,decimal? Lower,decimal? Median,decimal? Upper,string[] References);
