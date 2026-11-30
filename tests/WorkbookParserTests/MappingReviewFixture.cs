using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;

internal static class MappingReviewFixture
{
    public static void Create(bool includeEstimation = false)
    {
        var connection=Environment.GetEnvironmentVariable("CANDIDATE_CI_ADMIN")
            ?? throw new InvalidOperationException("Missing isolated fixture connection.");
        var cfg=new Npgsql.NpgsqlConnectionStringBuilder(connection);
        if(cfg.Host!="127.0.0.1" || cfg.Database!="candidate_test" || cfg.Username!="postgres")
            throw new InvalidOperationException("Fixture only supports CI local candidate_test.");
        using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
        bool created = db.Database.EnsureCreated();
        if (includeEstimation && !created)
            throw new InvalidOperationException("Split release fixture requires a fresh database.");
        var cat=new MaterialCategory{CategoryName="合成測試主材"};
        var mass=new UnitCategory{CategoryName="合成重量",AllowConversion=true};
        var volume=new UnitCategory{CategoryName="合成體積",AllowConversion=true};
        var kg=new UnitMaster{UnitName="kg",UnitCategory=mass,ToBaseFactor=1,IsBaseUnit=true};
        var ton=new UnitMaster{UnitName="T",UnitCategory=mass,ToBaseFactor=1000};
        var m3=new UnitMaster{UnitName="m3",UnitCategory=volume,ToBaseFactor=1,IsBaseUnit=true};
        var concrete=new MaterialMaster{MaterialName="混凝土",MaterialCategory=cat,UnitMaster=m3};
        var steel=new MaterialMaster{MaterialName="鋼筋",MaterialCategory=cat,UnitMaster=kg};
        var frame=new MaterialMaster{MaterialName="結構鋼骨",MaterialCategory=cat,UnitMaster=kg};
        var project=new ProjectMaster{ProjectName="synthetic review",ProjectType="住宅",HistoryStatus="Draft"};
        var other=new ProjectMaster{ProjectName="synthetic approved",ProjectType="住宅",HistoryStatus="Approved"};
        db.AddRange(ton,concrete,steel,frame,project,other);
        db.SaveChanges();
        FinalBidItem Row(ProjectMaster p,string sheet,int row,string name,string unit,decimal qty,string note="",bool ignored=false,MaterialMaster? current=null)=>new()
        {
            ProjectMaster=p,SourceFileName="synthetic.xlsx",SheetName=sheet,RowNumber=row,ItemCode=row.ToString(),
            Category1="結構體工程",ItemName=name,Unit=unit,Qty=qty,Note=note,UnitPrice=100,
            MappingStatus=current is null?"Pending":"Manual",Material=current,IsIgnored=ignored,
            CreatedAt=DateTime.UtcNow,UpdatedAt=DateTime.UtcNow
        };
        db.AddRange(Row(project,"A",2,"鋼筋材料費","T",2),
            Row(project,"B",2,"鋼筋材料費","kg",2000),
            Row(project,"A",3,"預拌混凝土","m3",3,"不含材料"),
            Row(project,"A",4,"外牆防水","M2",5),
            Row(project,"A",5,"鋼柱工程","kg",20,current:steel),
            Row(project,"A",6,"鋼筋","kg",1,ignored:true),
            Row(other,"A",2,"鋼筋","kg",1));
        db.SaveChanges();
        if (includeEstimation)
        {
            var now = DateTime.UtcNow;
            var rebar = new DetectionCategory
            {
                MajorCategoryName = "結構體工程", DetectionCategoryName = "鋼筋", UnitMaster = kg
            };
            db.Add(new DetectionCategoryMaterialMap
            {
                DetectionCategory = rebar, Material = steel, CreatedAt = now, UpdatedAt = now
            });
            db.EstimationSettings.Add(new EstimationSetting
            {
                SettingsId = 1, TopK = 8, MinimumSampleCount = 5,
                LowerQuantile = .15m, MedianQuantile = .5m, UpperQuantile = .85m,
                SimilarityExponent = 1, TimeHalfLifeYears = 3, MinimumSimilarityScore = 0,
                StructureWeight = 25, AreaWeight = 30, SiteAreaWeight = 10,
                FloorWeight = 15, YearWeight = 10, CityWeight = 10,
                AreaDifferenceCutoffRatio = 1, SiteAreaDifferenceCutoffRatio = 1,
                GroundFloorPenaltyRatio = .1m, BasementFloorPenaltyRatio = .15m,
                YearDifferenceCutoffYears = 20, UpdatedAt = now
            });
            // Four references plus the project published through HTTP make five eligible cases.
            for (int i = 1; i <= 4; i++)
            {
                var reference = new ProjectMaster
                {
                    ProjectName = $"Split historical reference {i}", ProjectType = "住宅", StructureType = "RC",
                    City = "台中市", TotalFloorArea = 1200, SiteArea = 400, FloorCount = 5,
                    BasementFloorCount = 1, StartDate = new DateTime(2024, i, 1), HistoryStatus = "Approved"
                };
                var quantity = 1800m + 100m * i;
                db.FinalBidItems.Add(Row(reference, "A", 2, "鋼筋材料費", "kg", quantity, current: steel));
                db.HistoricalTransactions.Add(new HistoricalTransaction
                {
                    ProjectMaster = reference, MaterialId = steel.MaterialId, ActualQuantity = quantity,
                    TransactionDate = reference.StartDate.Value
                });
            }
            db.SaveChanges();
        }
        Console.WriteLine($"Fixture draft={project.ProjectId}; approved={other.ProjectId}");
    }
}
