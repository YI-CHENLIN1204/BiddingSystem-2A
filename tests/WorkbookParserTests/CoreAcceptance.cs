using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;
using 崴正.Services.Research;

internal static class CoreAcceptance
{
    private sealed record Fixture(ProjectMaster Project, int Fold, decimal Steel, decimal Concrete, decimal Price);
    private sealed record MappingRow(ReviewedAliasObservation Observation, int? Expected);
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static async Task RunAsync()
    {
        // No environment override, no production connection, no DROP or reset.
        const string connection = "Host=127.0.0.1;Port=5432;Database=core_acceptance_fixture;Username=core_acceptance_fixture;Password=core_acceptance_fixture";
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
        Check(await db.Database.EnsureCreatedAsync(), "requires fresh isolated fixture database");
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var kg = new UnitMaster { UnitName="kg", UnitCategory=new UnitCategory { CategoryName="重量", AllowConversion=true }, IsBaseUnit=true, ToBaseFactor=1, IsActive=true };
        var m3 = new UnitMaster { UnitName="m3", UnitCategory=new UnitCategory { CategoryName="體積", AllowConversion=true }, IsBaseUnit=true, ToBaseFactor=1, IsActive=true };
        var mc = new MaterialCategory { CategoryName="結構體工程" };
        var steel = new MaterialMaster { MaterialName="鋼筋", UnitMaster=kg, MaterialCategory=mc, IsActive=true };
        var concrete = new MaterialMaster { MaterialName="混凝土", UnitMaster=m3, MaterialCategory=mc, IsActive=true };
        var sc = new DetectionCategory { MajorCategoryName="結構體工程", DetectionCategoryName="鋼筋", UnitMaster=kg };
        var cc = new DetectionCategory { MajorCategoryName="結構體工程", DetectionCategoryName="混凝土", UnitMaster=m3 };
        db.AddRange(steel,concrete,sc,cc);
        db.EstimationSettings.Add(new EstimationSetting { SettingsId=1, TopK=8, MinimumSampleCount=5,
            LowerQuantile=.15m, MedianQuantile=.5m, UpperQuantile=.85m, SimilarityExponent=1,
            TimeHalfLifeYears=3, MinimumSimilarityScore=0, StructureWeight=25, AreaWeight=30,
            SiteAreaWeight=10, FloorWeight=15, YearWeight=10, CityWeight=10,
            AreaDifferenceCutoffRatio=1, SiteAreaDifferenceCutoffRatio=1, GroundFloorPenaltyRatio=.1m,
            BasementFloorPenaltyRatio=.15m, YearDifferenceCutoffYears=20, UpdatedAt=now });
        await db.SaveChangesAsync();
        db.AddRange(new DetectionCategoryMaterialMap { MaterialId=steel.MaterialId, DetectionCategoryId=sc.DetectionCategoryId, CreatedAt=now, UpdatedAt=now },
            new DetectionCategoryMaterialMap { MaterialId=concrete.MaterialId, DetectionCategoryId=cc.DetectionCategoryId, CreatedAt=now, UpdatedAt=now });
        var cases = new List<Fixture>();
        foreach (string type in new[]{"住宅","廠房"})
        foreach (string structure in new[]{"RC","SC","SRC"})
        for(int j=0;j<56;j++)
        {
            int ix=cases.Count;
            decimal area=2000+(j*317+ix*19)%7000;
            var p=new ProjectMaster { ProjectName=$"CONTROLLED-{ix}", ProjectType=type, StructureType=structure,
                City=j%2==0?"臺中市":"雲林縣", TotalFloorArea=area, SiteArea=area/3,
                FloorCount=3+j%8, BasementFloorCount=j%3,
                StartDate=new DateTime(2015+j%10,1+j%12,1), HistoryStatus="Draft" };
            decimal s=area*(65m+(j*7+ix)%27), c=area*(.6m+(j*11+ix)%20/100m),
                price=area*(9000m+(j*791+ix*17)%4000);
            cases.Add(new(p,j%5,s,c,price));
            db.ProjectMasters.Add(p);
        }
        await db.SaveChangesAsync();
        foreach (var x in cases)
        {
            db.HistoricalTransactions.AddRange(
                new HistoricalTransaction { ProjectMasterId=x.Project.ProjectId, MaterialId=steel.MaterialId, ActualQuantity=x.Steel, TransactionDate=x.Project.StartDate!.Value },
                new HistoricalTransaction { ProjectMasterId=x.Project.ProjectId, MaterialId=concrete.MaterialId, ActualQuantity=x.Concrete, TransactionDate=x.Project.StartDate!.Value });
            db.FinalBidItems.Add(new FinalBidItem { ProjectMasterId=x.Project.ProjectId, SourceFileName="controlled.xlsx",
                ItemName="受控結構體金額", Category1="結構體工程", Qty=1, UnitPrice=x.Price, Amount=x.Price,
                CreatedAt=now, UpdatedAt=now });
        }
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var units=new UnitConversionService(db);
        var sm=new DictionaryMaterial("竹節鋼筋",steel.MaterialId,kg.UnitId,true);
        var cm=new DictionaryMaterial("預拌混凝土",concrete.MaterialId,m3.UnitId,true);
        var legacy=new[]{sm,cm};
        var mapRows=new List<MappingRow>();
        foreach(var x in cases)
        for(int j=0;j<120;j++)
        {
            var material=j%2==0?sm:cm;
            string name=material.Keyword, unit=j%2==0?"kg":"m3";
            string? spec=j%2==0?"SD420":"280 kgf/cm2";
            int? expected=material.MaterialId;
            bool reviewed=true;
            if(j>=60 && j<80) { spec=$"新規格 X{x.Project.ProjectId}"; expected=null; }
            else if(j>=80 && j<90) { unit=j%2==0?"m3":"kg"; expected=null; }
            else if(j>=90 && j<100) { name+="供料及施工"; expected=null; }
            else if(j>=100 && j<110) { name="衝突工項"; spec="規格甲"; expected=null; }
            else if(j>=110) { spec=null; expected=null; }
            // Bad units are not reviewed labels; contradictory material identities are retained.
            if(j>=80 && j<100 || j>=110) reviewed=false;
            mapRows.Add(new(new(x.Project.ProjectId,name,spec,unit,1m,material,reviewed),expected));
        }
        int tested=0,matched=0;
        var settings=new EstimationSettingsService(db,new AuditLogService(db));
        var similarity=new ProjectSimilarityService(db,settings);
        var quantities=new DetectionCategoryRangeService(db,similarity,settings,units);
        var prices=new MajorCategoryPriceRangeService(db,similarity,settings);
        var stats=new Dictionary<string,int[]> {["steel"]=new int[5],["concrete"]=new int[5],["price"]=new int[5]};
        int rangeCalls=0;
        async Task<PositiveRange> Estimate(Fixture x,string scope,HashSet<int> refs)
        {
            var p=x.Project;
            var target=new ProjectSimilarityTargetDto { ProjectType=p.ProjectType!, StructureType=p.StructureType!,
                City=p.City!, TotalFloorArea=p.TotalFloorArea!.Value, SiteArea=p.SiteArea!.Value,
                FloorCount=p.FloorCount!.Value, BasementFloorCount=p.BasementFloorCount!.Value, ProjectDate=p.StartDate!.Value };
            rangeCalls++;
            if(scope=="price")
            {
                var res=await prices.EstimateAsync(new MajorCategoryPriceRangeRequest { Target=target, MajorCategory="結構體工程" });
                var d=res.Data as MajorCategoryPriceRangeResultDto;
                Check(res.Success && d is not null && d.HasEnoughSamples,"price service range");
                Check(d!.References.Count>=5 && d.References.All(z=>refs.Contains(z.ProjectId) && z.ProjectId!=p.ProjectId),"price fold isolation");
                return new(d.LowerAmount!.Value,d.MedianAmount!.Value,d.UpperAmount!.Value);
            }
            var qr=await quantities.EstimateAsync(scope=="steel"?sc.DetectionCategoryId:cc.DetectionCategoryId,new DetectionCategoryRangeRequest{Target=target});
            var q=qr.Data as DetectionCategoryRangeResultDto;
            Check(qr.Success && q is not null && q.HasEnoughSamples,"quantity service range");
            Check(q!.References.Count>=5 && q.References.All(z=>refs.Contains(z.ProjectId) && z.ProjectId!=p.ProjectId),"quantity fold isolation");
            return new(q.LowerQuantity!.Value,q.MedianQuantity!.Value,q.UpperQuantity!.Value);
        }
        decimal Actual(Fixture x,string scope)=>scope=="steel"?x.Steel:scope=="concrete"?x.Concrete:x.Price;
        for(int f=0;f<5;f++)
        {
            int v=(f+1)%5;
            var refs=cases.Where(x=>x.Fold!=f && x.Fold!=v).Select(x=>x.Project.ProjectId).ToHashSet();
            var test=cases.Where(x=>x.Fold==f).ToArray();
            var testIds=test.Select(x=>x.Project.ProjectId).ToHashSet();
            var validation=cases.Where(x=>x.Fold==v).ToArray();
            // Fixture only; real services consider Approved references. Never change a real DB.
            await db.ProjectMasters.ExecuteUpdateAsync(s=>s.SetProperty(x=>x.HistoryStatus,"Draft"));
            await db.ProjectMasters.Where(x=>refs.Contains(x.ProjectId)).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.HistoryStatus,"Approved"));
            var candidates=ReviewedAliasCandidates.Build(mapRows.Where(x=>refs.Contains(x.Observation.ProjectId)).Select(x=>x.Observation),legacy,units.CanConvert);
            Check(candidates.Count==2,"only reviewed consistent complete aliases; conflict and unseen rejected");
            // Simulated approval in a controlled in-memory fixture; no dictionary writes.
            var matcher=new SafeMaterialDictionary(legacy.Concat(candidates.Select(x=>new DictionaryMaterial(x.Keyword,x.MaterialId,x.UnitId,true))));
            foreach(var row in mapRows.Where(x=>testIds.Contains(x.Observation.ProjectId)))
            {
                var a=row.Observation;
                var d=matcher.Decide(a.Name,a.Spec,a.Unit,a.Quantity,units.CanConvert);
                Check(d.Match?.MaterialId==row.Expected,"controlled mapping contract");
                tested++; if(d.Match is not null) matched++;
            }
            foreach(string scope in stats.Keys)
            {
                var evidence=new List<CalibrationObservation>();
                foreach(var x in validation) evidence.Add(new(x.Project.ProjectId,Actual(x,scope),await Estimate(x,scope,refs)));
                var model=RangeCalibrationCandidate.Fit(evidence);
                bool blocked=false;
                try { model.Apply(evidence[0].ProjectId,evidence[0].Range); } catch(ArgumentException){ blocked=true; }
                Check(blocked,"calibration overlap rejected");
                foreach(var x in test)
                {
                    var before=await Estimate(x,scope,refs);
                    var after=model.Apply(x.Project.ProjectId,before);
                    decimal y=Actual(x,scope);
                    Check(before.IsValid && after.IsValid && after.Median==before.Median && after.Lower<=before.Lower && after.Upper>=before.Upper,"calibration invariant");
                    var n=stats[scope];n[0]++;
                    if(y>=before.Lower && y<=before.Upper)n[1]++;
                    if(y>=after.Lower && y<=after.Upper)n[2]++;
                    if(y>=before.Lower && y<=before.Upper)
                    {
                        if(y*.5m<before.Lower)n[3]++;
                        if(y*.5m<after.Lower)n[4]++;
                    }
                }
            }
        }
        Check(tested==40320 && matched==20160,"all controlled mapping rows evaluated once");
        Check(stats.Values.All(x=>x[0]==336 && x[2]>=x[1] && x[4]<=x[3]),"all 336 controlled projects evaluated per scope");
        Check(rangeCalls==2016,"validation and test service calls");
        Check(await db.ItemDictionaries.CountAsync()==0,"no alias persistence");
        Check(await db.ProjectMasters.CountAsync()==336 && await db.HistoricalTransactions.CountAsync()==672 &&
            await db.FinalBidItems.CountAsync()==336,"fixture data intact");
        Console.WriteLine(JsonSerializer.Serialize(new { kind="CONTROLLED_CONTRACT_NOT_ACCURACY",projects=336,mappingRows=tested,expectedAuto=matched,rangeCalls,
            stats=stats.ToDictionary(x=>x.Key,x=>new {cases=x.Value[0],coveredBefore=x.Value[1],coveredAfter=x.Value[2],halfLowBefore=x.Value[3],halfLowAfter=x.Value[4]}) }));
        Console.WriteLine("CORE ACCEPTANCE CONTROLLED CONTRACT PASS");
    }
}
