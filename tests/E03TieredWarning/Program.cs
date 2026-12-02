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
decimal D(string s)=>decimal.Parse(s,CultureInfo.InvariantCulture);
DateTime Dt(string s)=>DateTime.ParseExact(s,"yyyy-MM-dd",CultureInfo.InvariantCulture);
var dir=args.Single();
string[][] Rows(string name)=>File.ReadLines(Path.Combine(dir,name)).Skip(1).Select(x=>x.Split(',')).ToArray();
var projects=Rows("projects.csv");var truth=Rows("truth.csv").ToDictionary(x=>x[0],x=>new[]{D(x[1]),D(x[2]),D(x[3])});
var boq=Rows("boq.csv").GroupBy(x=>x[0]).ToDictionary(x=>x.Key,x=>x.ToArray());
Check(projects.Length==240&&truth.Count==240&&boq.Values.Sum(x=>x.Length)==960,"new synthetic fixture counts");
var train=projects.Where(x=>Dt(x[9]).Year<=2021 && x[10]==(int.Parse(x[1].Split('-')[1])%2==1?"A":"B")).ToArray();
var test=projects.Where(x=>Dt(x[9]).Year>=2022).ToArray();
Check(train.Length==80&&test.Length==80&&!train.Select(x=>x[1]).Intersect(test.Select(x=>x[1])).Any(),"fixed grouped temporal holdout");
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
Check(await db.ProjectMasters.CountAsync()==80&&await db.FinalBidItems.CountAsync()==320&&await db.HistoricalTransactions.CountAsync()==160,"only historical training data seeded, labor only in price");
db.ChangeTracker.Clear();
var audit=new AuditLogService(db);var settings=new EstimationSettingsService(db,audit);var sim=new ProjectSimilarityService(db,settings);var units=new UnitConversionService(db);
var qs=new DetectionCategoryRangeService(db,sim,settings,units);var ps=new MajorCategoryPriceRangeService(db,sim,settings);

var preprocess=new TwoAPreprocessService(units);
var analysis=new TwoAQuantityAnalysisService(db,qs,units);
var factors=new[]{1m,.9m,1.1m,.8m,1.2m,.7m,1.3m,.5m,1.5m};
var output=new List<Observation>();
var fixedRanges=new Dictionary<string,(decimal?,decimal?,decimal?,string)>();
void Save(string[] x,int scope,decimal factor,decimal truthValue,decimal? observed,string status,string light,
    decimal? lo,decimal? mid,decimal? hi,IEnumerable<int> refs)
{
 var ids=refs.ToArray();
 if(ids.Any(z=>!refIds.ContainsKey(z)||refIds[z].StartsWith(x[1]+"-")))throw new Exception("holdout leakage");
 if(observed!=truthValue*factor)throw new Exception("unexpected observed value "+scope);
 if(light!="Gray"&&light!="Red"&&light!="Green")throw new Exception("unexpected light");
 if(light=="Red"&&status!="Low"&&status!="High"||light=="Green"&&status!="Normal")throw new Exception("inconsistent status");
 var k=x[0]+":"+scope;var tuple=(lo,mid,hi,string.Join(",",ids));
 if(factor==1m)fixedRanges.Add(k,tuple);
 else if(fixedRanges[k]!=tuple)throw new Exception("range changed with observed input");
 output.Add(new(x[0],x[1],x[2],scope,factor,truthValue,observed,status,light,lo,mid,hi,ids));
}
foreach(var x in test)
{
 var t=new ProjectSimilarityTargetDto{ProjectType=x[2]=="residential"?"住宅":"廠房",StructureType="RC",City=x[4],TotalFloorArea=D(x[5]),SiteArea=D(x[6]),FloorCount=int.Parse(x[7]),BasementFloorCount=int.Parse(x[8]),ProjectDate=Dt(x[9]),UseCloseDate=true};
 var y=truth[x[0]];
 // Independent one-scope perturbations; price does not depend on quantity prediction.
 foreach(var factor in factors)
 {
  for(int scope=0;scope<2;scope++)
  {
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
Check(output.Count==2160,"2160 actual classification calls; 240 controls and 1920 interventions");
Check(fixedRanges.Count==240,"range and reference invariance for all interventions");
Check(await db.ProjectMasters.CountAsync()==80&&await db.HistoricalTransactions.CountAsync()==160&&await db.FinalBidItems.CountAsync()==320,"fixture history count unchanged");

double Rate(int a,int b)=>100.0*a/b;
// Candidate fixed before evaluation. 10% P50 additional margin was selected
// from the old diagnostic to distinguish review urgency, not to claim a better binary detector.
const decimal margin=.10m;
string Tier(Observation r)
{
 if(r.Light=="Gray"||r.Median is null||r.Median<=0||r.Lower is null||r.Upper is null||r.Observed is null) return "Gray";
 if(r.Light=="Green")return "Green";
 var excess=Math.Max((r.Lower.Value-r.Observed.Value)/r.Median.Value,(r.Observed.Value-r.Upper.Value)/r.Median.Value);
 return excess>margin?"Red":"Yellow";
}
Check(output.All(r=>(Tier(r) is "Red" or "Yellow")== (r.Light=="Red") || Tier(r)=="Gray"),"tiered review alert preserves original binary alert");
foreach(int scope in Enumerable.Range(0,3))
{
 var all=output.Where(r=>r.Scope==scope).ToArray();
 var controls=all.Where(r=>r.Factor==1).ToArray();var positives=all.Where(r=>r.Factor!=1).ToArray();
 Check(controls.Length==80&&positives.Length==640,"full denominator scope "+scope);
 object Counts(IEnumerable<Observation> rs)=>rs.GroupBy(Tier).ToDictionary(g=>g.Key,g=>g.Count());
 int C(string light)=>controls.Count(r=>Tier(r)==light);
 int P(string light)=>positives.Count(r=>Tier(r)==light);
 int tp=P("Red")+P("Yellow"),fp=C("Red")+C("Yellow"),tn=C("Green"),fn=P("Green");
 var clusters=all.GroupBy(r=>r.Pair).Select(g=>g.ToArray()).ToArray();
 var rng=new Random(2026120204);
 var boot=Enumerable.Range(0,2000).Select(_=>{
   var sample=Enumerable.Range(0,clusters.Length).SelectMany(_=>clusters[rng.Next(clusters.Length)]).ToArray();
   var neg=sample.Where(r=>r.Factor==1).ToArray();var pos=sample.Where(r=>r.Factor!=1).ToArray();
   return new[]{Rate(neg.Count(r=>Tier(r)=="Red"),neg.Length),Rate(pos.Count(r=>Tier(r)=="Red"),pos.Length),Rate(pos.Count(r=>Tier(r) is "Red" or "Yellow"),pos.Length)};
 }).ToArray();
 double[] CI(int i){var sorted=boot.Select(x=>x[i]).OrderBy(x=>x).ToArray();return [sorted[49],sorted[1949]];}
 Console.WriteLine("TIER_TOTAL "+JsonSerializer.Serialize(new{scope,controls=Counts(controls),positives=Counts(positives),tp,fp,tn,fn,grayNeg=C("Gray"),grayPos=P("Gray"),reviewRecall=Rate(tp,640),reviewFpr=Rate(fp,80),reviewPrecision=Rate(tp,tp+fp),reviewAccuracy=Rate(tp+tn,720),reviewF1=Rate(2*tp,2*tp+fp+fn+P("Gray")),redRecall=Rate(P("Red"),640),redFpr=Rate(C("Red"),80),redPrecision=Rate(P("Red"),P("Red")+C("Red")),redFprCI=CI(0),redRecallCI=CI(1),reviewRecallCI=CI(2)}));
 foreach(decimal magnitude in new[]{.1m,.2m,.3m,.5m}){
  var group=positives.Where(r=>Math.Abs(r.Factor-1)==magnitude).ToArray();
  Console.WriteLine("TIER_MAG "+JsonSerializer.Serialize(new{scope,magnitude,n=group.Length,counts=Counts(group),reviewRecall=Rate(group.Count(r=>Tier(r) is "Red" or "Yellow"),group.Length),redRecall=Rate(group.Count(r=>Tier(r)=="Red"),group.Length),redLow=group.Count(r=>r.Factor<1&&r.Status=="Low"&&Tier(r)=="Red"),redHigh=group.Count(r=>r.Factor>1&&r.Status=="High"&&Tier(r)=="Red")}));
 }
}
File.WriteAllText("e03-tier-results.json",JsonSerializer.Serialize(output.Select(r=>new{r.Id,r.Pair,r.Type,r.Scope,r.Factor,r.Truth,r.Observed,r.Status,original=r.Light,tier=Tier(r),r.Lower,r.Median,r.Upper,r.References}),new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine("TIER EXPERIMENT COMPLETE; new seed, same synthetic family; no product change");
record Observation(string Id,string Pair,string Type,int Scope,decimal Factor,decimal Truth,decimal? Observed,string Status,string Light,decimal? Lower,decimal? Median,decimal? Upper,int[] References);
