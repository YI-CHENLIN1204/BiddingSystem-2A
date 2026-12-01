using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

internal static class RangeBoundaryChecks
{
    private static int count;
    private static void Check(bool ok,string label)
    {
        if(!ok) throw new InvalidOperationException("FAIL: "+label);
        count++; Console.WriteLine("PASS: "+label);
    }
    public static async Task RunAsync()
    {
        // Dedicated disposable CI database only, no production credentials or reset.
        const string conn="Host=127.0.0.1;Port=5432;Database=range_boundary_fixture;Username=range_boundary_fixture;Password=range_boundary_fixture";
        using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(conn).Options);
        Check(await db.Database.EnsureCreatedAsync(),"fresh isolated database");
        var now=new DateTime(2025,1,1,0,0,0,DateTimeKind.Utc);
        var kg=new UnitMaster{UnitName="kg",UnitCategory=new UnitCategory{CategoryName="重量",AllowConversion=true},IsBaseUnit=true,ToBaseFactor=1,IsActive=true};
        var material=new MaterialMaster{MaterialName="鋼筋",UnitMaster=kg,MaterialCategory=new MaterialCategory{CategoryName="結構體工程"},IsActive=true};
        var cat=new DetectionCategory{MajorCategoryName="結構體工程",DetectionCategoryName="鋼筋",UnitMaster=kg};
        db.AddRange(material,cat);
        db.EstimationSettings.Add(new EstimationSetting{SettingsId=1,TopK=8,MinimumSampleCount=5,
            LowerQuantile=.15m,MedianQuantile=.5m,UpperQuantile=.85m,SimilarityExponent=1,TimeHalfLifeYears=3,
            MinimumSimilarityScore=0,StructureWeight=25,AreaWeight=30,SiteAreaWeight=10,FloorWeight=15,YearWeight=10,CityWeight=10,
            AreaDifferenceCutoffRatio=1,SiteAreaDifferenceCutoffRatio=1,GroundFloorPenaltyRatio=.1m,
            BasementFloorPenaltyRatio=.15m,YearDifferenceCutoffYears=20,UpdatedAt=now});
        await db.SaveChangesAsync();
        db.Add(new DetectionCategoryMaterialMap{MaterialId=material.MaterialId,DetectionCategoryId=cat.DetectionCategoryId,CreatedAt=now,UpdatedAt=now});
        var ids=new List<int>();
        ProjectMaster Project(string label,string type="住宅",string structure="SRC",string status="Approved",bool deleted=false)=>
            new(){ProjectName=label,ProjectType=type,StructureType=structure,City="臺中市",TotalFloorArea=1000,SiteArea=500,
                FloorCount=4,BasementFloorCount=1,StartDate=now,HistoryStatus=status,IsDeleted=deleted};
        for(int i=1;i<=5;i++)
        {
            var project=Project("reference-"+i);
            db.Add(project); await db.SaveChangesAsync(); ids.Add(project.ProjectId);
            db.Add(new HistoricalTransaction{ProjectMasterId=project.ProjectId,MaterialId=material.MaterialId,ActualQuantity=i*1000,TransactionDate=now});
            db.Add(new FinalBidItem{ProjectMasterId=project.ProjectId,SourceFileName="fixture.xlsx",ItemName="fixture-price",
                Category1="結構體工程",Qty=1,UnitPrice=i*100000,Amount=i*100000,CreatedAt=now,UpdatedAt=now});
        }
        foreach(var project in new[]{Project("wrong-type","廠房"),Project("wrong-structure",structure:"RC"),Project("draft",status:"Draft"),Project("deleted",deleted:true)})
        {
            db.Add(project); await db.SaveChangesAsync();
            db.Add(new HistoricalTransaction{ProjectMasterId=project.ProjectId,MaterialId=material.MaterialId,ActualQuantity=999999,TransactionDate=now});
            db.Add(new FinalBidItem{ProjectMasterId=project.ProjectId,SourceFileName="fixture.xlsx",ItemName="excluded-price",
                Category1="結構體工程",Amount=99999999,CreatedAt=now,UpdatedAt=now});
        }
        db.AddRange(
            new HistoricalTransaction{ProjectMasterId=ids[0],MaterialId=material.MaterialId,ActualQuantity=999999,TransactionDate=now,IsOutlier=true},
            new HistoricalTransaction{ProjectMasterId=ids[0],MaterialId=material.MaterialId,ActualQuantity=999999,TransactionDate=now,IsDeleted=true},
            new FinalBidItem{ProjectMasterId=ids[0],SourceFileName="fixture.xlsx",ItemName="ignored",Category1="結構體工程",
                Amount=99999999,IsIgnored=true,CreatedAt=now,UpdatedAt=now},
            new FinalBidItem{ProjectMasterId=ids[0],SourceFileName="fixture.xlsx",ItemName="other-category",Category1="防水工程",
                Amount=99999999,CreatedAt=now,UpdatedAt=now});
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var settings=new EstimationSettingsService(db,new AuditLogService(db));
        var similarity=new ProjectSimilarityService(db,settings);
        var units=new UnitConversionService(db);
        var quantity=new DetectionCategoryRangeService(db,similarity,settings,units);
        var price=new MajorCategoryPriceRangeService(db,similarity,settings);
        ProjectSimilarityTargetDto Target(string type="住宅",string structure="SRC")=>new(){ProjectType=type,StructureType=structure,
            City="臺中市",TotalFloorArea=1000,SiteArea=500,FloorCount=4,BasementFloorCount=1,ProjectDate=now};
        async Task<MajorCategoryPriceRangeResultDto> Price(decimal? observed=null,int? top=null,ProjectSimilarityTargetDto? target=null)
        {
            var result=await price.EstimateAsync(new MajorCategoryPriceRangeRequest{Target=target??Target(),MajorCategory="結構體工程",ObservedAmount=observed,TopCount=top});
            if(!result.Success || result.Data is not MajorCategoryPriceRangeResultDto dto) throw new InvalidOperationException("price response");
            return dto;
        }
        async Task<DetectionCategoryRangeResultDto> Quantity(int? top=null,ProjectSimilarityTargetDto? target=null)
        {
            var result=await quantity.EstimateAsync(cat.DetectionCategoryId,new DetectionCategoryRangeRequest{Target=target??Target(),TopCount=top});
            if(!result.Success || result.Data is not DetectionCategoryRangeResultDto dto) throw new InvalidOperationException("quantity response");
            return dto;
        }
        var p=await Price(); var q=await Quantity();
        Check(p.HasEnoughSamples && p.ReferenceProjectCount==5 && p.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(ids),"price exact eligible cohort");
        Check(q.HasEnoughSamples && q.ReferenceProjectCount==5 && q.References.Select(x=>x.ProjectId).ToHashSet().SetEquals(ids),"quantity exact eligible cohort");
        Check(p.LowerAmount==100000m && p.MedianAmount==300000m && p.UpperAmount==500000m,"price weighted quantiles and ignored/category exclusion");
        Check(q.LowerQuantity==1000m && q.MedianQuantity==3000m && q.UpperQuantity==5000m,"quantity weighted quantiles and deleted/outlier exclusion");
        Check(p.AnalysisStatus=="RangeOnly" && p.TrafficLight=="Gray","range only is not an anomaly");
        foreach(var (amount,status,light) in new[]{(99999m,"Low","Red"),(100000m,"Normal","Green"),(300000m,"Normal","Green"),(500000m,"Normal","Green"),(500001m,"High","Red")})
        {
            var x=await Price(amount);
            Check(x.AnalysisStatus==status && x.TrafficLight==light,"price boundary "+status+" "+amount);
        }
        var p4=await Price(500001m,4); var q4=await Quantity(4);
        Check(!p4.HasEnoughSamples && p4.ReferenceProjectCount==4 && p4.AnalysisStatus=="InsufficientData" && p4.TrafficLight=="Gray" &&
            p4.LowerAmount is null && p4.MedianAmount is null && p4.UpperAmount is null,"four reference price abstention");
        Check(!q4.HasEnoughSamples && q4.ReferenceProjectCount==4 && q4.LowerQuantity is null && q4.MedianQuantity is null && q4.UpperQuantity is null,"four reference quantity abstention");
        // Additional quantity-analysis checks: actual preprocess and analysis
        // services over the same isolated database, not a reimplemented classifier.
        var beforeAnalysis=count;
        var preprocess=new TwoAPreprocessService(units);
        var analysis=new TwoAQuantityAnalysisService(db,quantity,units);
        OneDSavedResultItem Row(decimal? qty,string? unit="kg",string name="竹節鋼筋 SD420") =>
            new(){Chapter="結構體工程",Name=name,Unit=unit,Quantity=qty};
        async Task<TwoAQuantityAnalysisResultDto> Analyze(TwoAProjectPreprocessResponse input,int? top=null)
        {
            var res=await analysis.AnalyzeAsync(77,input,new TwoAQuantityAnalysisRequest{Target=Target(),TopCount=top});
            if(!res.Success || res.Data is not TwoAQuantityAnalysisResultDto dto) throw new InvalidOperationException("quantity analysis response");
            return dto;
        }
        foreach(var (amount,status,light) in new[]{(0m,"Low","Red"),(999m,"Low","Red"),(1000m,"Normal","Green"),(3000m,"Normal","Green"),(5000m,"Normal","Green"),(5001m,"High","Red")})
        {
            var input=preprocess.Build(77,[Row(amount)]);
            var dto=await Analyze(input);
            var x=dto.Items.Single();
            Check(dto.AnalyzedGroupCount==1 && dto.TotalGroupCount==1 && dto.InsufficientDataCount==0 &&
                x.ObservedQuantity==amount && x.AnalysisStatus==status && x.TrafficLight==light &&
                x.Range?.ReferenceProjectCount==5,"quantity analysis boundary "+status+" "+amount);
        }
        foreach(var (amount,unit,label) in new (decimal?,string?,string)[]{
            (null,"kg","missing quantity"),(1,null,"missing unit"),(1,"m3","wrong dimension or undefined unit"),
            (-1,"kg","negative quantity")})
        {
            var dto=await Analyze(preprocess.Build(77,[Row(3000),Row(amount,unit)]));
            var x=dto.Items.Single();
            Check(dto.SkippedGroupCount==1 && dto.AnalyzedGroupCount==0 && x.ObservedQuantity is null &&
                x.Range is null && x.AnalysisStatus=="ObservedQuantityUnavailable" && x.TrafficLight=="Gray",
                "quantity rejects partial aggregation: "+label);
        }
        var mixed=preprocess.Build(77,[Row(1000),Row(2000),Row(999999,name:"鋼筋綁紮工資")]);
        var mix=await Analyze(mixed);
        Check(mixed.ExcludedItemCount==1 && mix.Items.Single().ObservedQuantity==3000m &&
            mix.Items.Single().AnalysisStatus=="Normal","quantity sums material rows and excludes labor");
        var limited=await Analyze(preprocess.Build(77,[Row(5001)]),4);
        Check(limited.InsufficientDataCount==1 && limited.AnalyzedGroupCount==0 &&
            limited.Items.Single().AnalysisStatus=="InsufficientData" && limited.Items.Single().TrafficLight=="Gray" &&
            limited.Items.Single().Range?.MedianQuantity is null,"quantity analysis four reference abstention");
        var unsupported=await Analyze(new(){Groups=[new(){MajorCategory="防水工程",DetectionCategory="鋼筋"}]});
        Check(unsupported.SkippedGroupCount==1 && unsupported.Items.Single().AnalysisStatus=="NotApplicable" &&
            unsupported.Items.Single().TrafficLight=="Gray","unsupported group abstention");
        var unconfigured=await Analyze(preprocess.Build(77,[Row(1,"m3","預拌混凝土")]));
        Check(unconfigured.SkippedGroupCount==1 && unconfigured.Items.Single().AnalysisStatus=="DetectionCategoryNotConfigured" &&
            unconfigured.Items.Single().TrafficLight=="Gray","unconfigured category abstention");
        var missing=await Analyze(new(){Groups=[new(){MajorCategory="結構體工程",DetectionCategory="鋼筋"}]});
        Check(missing.SkippedGroupCount==1 && missing.Items.Single().AnalysisStatus=="ObservedQuantityUnavailable" &&
            missing.Items.Single().TrafficLight=="Gray","empty source group abstention");
        Console.WriteLine($"QUANTITY ANALYSIS CONTRACT PASS: {count-beforeAnalysis} checks; controlled fixtures, not real-world accuracy.");
        var p0=await Price(1m,target:Target("廠房","SC")); var q0=await Quantity(target:Target("廠房","SC"));
        // For no candidates, use SRC with all eligible SRC farm projects excluded below.
        await db.ProjectMasters.Where(x=>x.ProjectType=="廠房").ExecuteUpdateAsync(x=>x.SetProperty(z=>z.HistoryStatus,"Draft"));
        p0=await Price(1m,target:Target("廠房")); q0=await Quantity(target:Target("廠房"));
        Check(!p0.HasEnoughSamples && p0.ReferenceProjectCount==0 && p0.AnalysisStatus=="InsufficientData" && p0.TrafficLight=="Gray" && p0.MedianAmount is null,"zero candidates price abstention");
        Check(!q0.HasEnoughSamples && q0.ReferenceProjectCount==0 && q0.MedianQuantity is null,"zero candidates quantity abstention");
        var empty=Project("eligible-without-history","廠房"); db.Add(empty); await db.SaveChangesAsync();
        var emptyPrice=await Price(1m,target:Target("廠房")); var emptyQuantity=await Quantity(target:Target("廠房"));
        Check(emptyPrice.CandidateProjectCount==1 && emptyPrice.ReferenceProjectCount==0 && emptyPrice.AnalysisStatus=="InsufficientData" &&
            emptyPrice.TrafficLight=="Gray" && emptyPrice.MedianAmount is null,"no usable price despite candidate");
        Check(emptyQuantity.CandidateProjectCount==1 && emptyQuantity.ReferenceProjectCount==0 && !emptyQuantity.HasEnoughSamples &&
            emptyQuantity.MedianQuantity is null,"no usable quantity despite candidate");
        Console.WriteLine($"RANGE AND QUANTITY ANALYSIS CONTRACT PASS: {count} checks; controlled fixtures, not real-world accuracy.");
    }
}
