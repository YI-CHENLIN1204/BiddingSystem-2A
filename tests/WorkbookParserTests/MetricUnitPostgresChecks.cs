using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;
using 崴正.Services;

internal static class MetricUnitPostgresChecks
{
    public static void Run(string migrationPath, string? allUnitsMigrationPath = null)
    {
        const string connection = "Host=127.0.0.1;Port=5432;Database=metric_unit_fixture;Username=metric_unit_fixture;Password=metric_unit_fixture";
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
        if (!db.Database.EnsureCreated()) throw new InvalidOperationException("Fresh isolated database required.");
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException(label);
            Console.WriteLine("PASS: " + label);
        }
        var kg = new UnitMaster { UnitName="kg", UnitCategory=new UnitCategory { CategoryName="SYN-kg", AllowConversion=false }, IsBaseUnit=true, ToBaseFactor=1 };
        var m3 = new UnitMaster { UnitName="m3", UnitCategory=new UnitCategory { CategoryName="SYN-m3", AllowConversion=false }, IsBaseUnit=true, ToBaseFactor=1 };
        var count = new UnitMaster { UnitName="式", UnitCategory=new UnitCategory { CategoryName="SYN-count", AllowConversion=false }, IsBaseUnit=true, ToBaseFactor=1 };
        var metre = new UnitMaster { UnitName="m", UnitCategory=new UnitCategory { CategoryName="SYN-m", AllowConversion=false }, IsBaseUnit=true, ToBaseFactor=1 };
        var square = new UnitMaster { UnitName="m2", UnitCategory=new UnitCategory { CategoryName="SYN-m2", AllowConversion=false }, IsBaseUnit=true, ToBaseFactor=1 };
        db.AddRange(kg,m3,count,metre,square); db.SaveChanges();
        var old = new UnitConversionService(db);
        Check(!old.CanConvert("T",kg.UnitId) && old.CanConvert("kg",kg.UnitId),"unconfigured tonne remains rejected");
        var sql = File.ReadAllText(migrationPath);
        db.Database.ExecuteSqlRaw(sql);
        db.Database.ExecuteSqlRaw(sql);
        db.ChangeTracker.Clear();
        var t = db.UnitMasters.Single(x=>x.UnitName=="t");
        Check(t.ToBaseFactor==1000 && t.UnitCategoryId==kg.UnitCategoryId && !t.IsBaseUnit &&
              db.UnitMasters.Count(x=>x.UnitName=="t")==1,"migration inserts one 1000-factor tonne and is idempotent");
        var service = new UnitConversionService(db);
        foreach(var alias in new[]{"t","T","Ｔ","噸","公噸","tonne"})
        {
            var result=service.Convert(2.5m,24000m,alias,kg.UnitId);
            Check(result.Success && result.Quantity==2500 && result.UnitPrice==24 &&
                  result.Quantity*result.UnitPrice==60000 && result.SourceUnit==alias,"metric tonne quantity/price conservation: "+alias);
            Check(service.ConvertQuantityToBaseUnit(2.5m,alias).Quantity==2500,"base unit alias: "+alias);
        }
        foreach(var alias in new[]{"m3","M3","m³","Ｍ３","立方公尺","立方米"})
        {
            var result=service.Convert(12m,3000m,alias,m3.UnitId);
            Check(result.Success && result.Quantity==12 && result.UnitPrice==3000,"volume alias: "+alias);
        }
        var reverse=service.Convert(2500m,24m,"kg",t.UnitId);
        Check(reverse.Success && reverse.Quantity==2.5m && reverse.UnitPrice==24000,"reverse kg to metric tonne");
        foreach(var unit in new[]{"ton","lb","磅","式","m3","","T/m2"})
            Check(!service.CanConvert(unit,kg.UnitId),"reject incompatible or ambiguous mass unit: "+unit);
        Check(!service.CanConvert("T",m3.UnitId) && !service.CanConvert("m3",count.UnitId),"cross dimension rejected");
        var matcher=new SafeMaterialDictionary([], [new DictionaryMaterial("鋼筋", 51,kg.UnitId,true)]);
        var decision=matcher.Decide("SD-490 高拉力鋼筋 (#6~#8)",null,"噸",2.5m,service.CanConvert);
        Check(decision.Match?.MaterialId==51 && SafeMaterialDictionary.IsIdentityOnly(decision.Match?.Keyword) &&
            decision.Code=="QUANTITY_REVIEW_REQUIRED","metric tonne enables identity only, not publication");
        if (allUnitsMigrationPath is not null)
        {
            var allSql=File.ReadAllText(allUnitsMigrationPath);
            db.Database.ExecuteSqlRaw(allSql); db.Database.ExecuteSqlRaw(allSql);
            db.ChangeTracker.Clear();
            var allUnits=new UnitConversionService(db);
            var registered=db.UnitMasters.AsNoTracking().ToDictionary(x=>x.UnitName);
            Check(registered.Count==53,"all unit migration creates 4 physical and 43 independent units, idempotent");
            foreach(var (unit,id,factor) in new (string,int,decimal)[] {
                ("米",metre.UnitId,1),("Ｍ",metre.UnitId,1),("CM",metre.UnitId,.01m),
                ("M²",square.UnitId,1),("㎡",square.UnitId,1),("mm2",square.UnitId,.000001m),
                ("坪",square.UnitId,3.3057851240m),("公升",m3.UnitId,.001m),("L",m3.UnitId,.001m)
            })
            {
                var result=allUnits.Convert(100m,200m,unit,id);
                Check(result.Success && result.ConversionFactor==factor && result.Quantity==100m*factor &&
                    Math.Abs(result.Quantity*result.UnitPrice-20000m)<.000001m,"dimension and amount conservation: "+unit);
            }
            foreach(var label in new[]{"支","台","株","套","個","片","位","部","棵","盞","塊","條","戶","具","區","字","間","輛","月","pc","口","面","張","顆","趟","包","件","孔","層","格","次","柱","付","單元","棟","邊","架","窗","批","工","箱","塔","幅"})
            {
                var unit=registered[label];
                Check(allUnits.CanConvert(label,unit.UnitId) && !allUnits.CanConvert(label,count.UnitId)
                    && !allUnits.CanConvert(label,kg.UnitId),"independent unit: "+label);
            }
            Check(allUnits.CanConvert("臺",registered["台"].UnitId),"台/臺 same registered unit");
            foreach(var label in new[]{"M M2","m m3","式m","M2/座","才","尺","建坪","頓","%","株 棵"})
                Check(!allUnits.ConvertQuantityToBaseUnit(1,label).Success,"ambiguous composite remains pending: "+label);
            var postSql=File.ReadAllText(Path.Combine(Path.GetDirectoryName(allUnitsMigrationPath)!, "20261201_mm_after_safe_backend.sql"));
            db.Database.ExecuteSqlRaw(postSql); db.Database.ExecuteSqlRaw(postSql);
            var millimetres=new UnitConversionService(db);
            foreach(var (unit,id,factor) in new (string,int,decimal)[] {
                ("mm",metre.UnitId,.001m),("毫米",metre.UnitId,.001m),("公厘",metre.UnitId,.001m),("㎜",metre.UnitId,.001m),
                ("mm2",square.UnitId,.000001m),("平方公厘",square.UnitId,.000001m),("mm3",m3.UnitId,.000000001m),("立方毫米",m3.UnitId,.000000001m)
            })
            {
                Check(millimetres.TryGetConversionFactor(unit,id,out var factorFound,out _) && factorFound==factor,"millimetric dimension: "+unit);
            }
            foreach(var unit in new[]{"m m","M M2","m m3"})
                Check(!millimetres.ConvertQuantityToBaseUnit(1,unit).Success,"whitespace collision rejected: "+unit);
            t=db.UnitMasters.Single(x=>x.UnitName=="t");
        }
        t.ToBaseFactor=1; db.SaveChanges();
        bool refused=false;
        try { db.Database.ExecuteSqlRaw(sql); }
        catch (Exception) { refused=true; db.Database.CloseConnection(); }
        Check(refused,"migration refuses conflicting existing factor rather than rewriting it");
        db.ChangeTracker.Clear();
        t=db.UnitMasters.Single(x=>x.UnitName=="t"); t.ToBaseFactor=1000; t.IsActive=false; db.SaveChanges();
        var inactive=new UnitConversionService(db);
        Check(!inactive.CanConvert("t",kg.UnitId) && !inactive.CanConvert("噸",kg.UnitId) &&
            !inactive.CanConvert("kg",t.UnitId),"inactive source/target and aliases rejected");
        if (allUnitsMigrationPath is not null)
        {
            // Model the additional non-base compatibility rows already used by the live database.
            t.IsActive=true; db.SaveChanges();
            var compatSql=File.ReadAllText(Path.Combine(Path.GetDirectoryName(allUnitsMigrationPath)!, "20261201_common_unit_compatibility.sql"));
            db.Database.ExecuteSqlRaw(compatSql); db.Database.ExecuteSqlRaw(compatSql);
            db.ChangeTracker.Clear();
            var compat=new UnitConversionService(db);
            var rows=db.UnitMasters.AsNoTracking().ToList();
            Check(rows.Count==143 && rows.GroupBy(x=>x.UnitCategoryId).All(g=>g.Count(u=>u.IsBaseUnit)==1),
                "production-style compatibility rows and millimetric units remain idempotent; one base per category");
            foreach(var (unit,id,factor) in new (string,int,decimal)[] {
                ("噸",kg.UnitId,1000m),("公噸",kg.UnitId,1000m),("Ｔ",kg.UnitId,1000m),
                ("㎏",kg.UnitId,1m),("公斤",kg.UnitId,1m),("公克",kg.UnitId,.001m),
                ("公尺",metre.UnitId,1m),("㎞",metre.UnitId,1000m),("公分",metre.UnitId,.01m),
                ("㎡",square.UnitId,1m),("平方公尺",square.UnitId,1m),("平方公分",square.UnitId,.0001m),
                ("㎥",m3.UnitId,1m),("立方公尺",m3.UnitId,1m),("公升",m3.UnitId,.001m),
                ("毫升",m3.UnitId,.000001m),("cc",m3.UnitId,.000001m)
            })
            {
                var result=compat.Convert(2.5m,24000m,unit,id);
                Check(result.Success && result.ConversionFactor==factor && result.Quantity==2.5m*factor &&
                      Math.Abs(result.Quantity*result.UnitPrice-60000m)<.000001m,"compatibility row conservation: "+unit);
            }
            foreach(var bad in new[]{"m m","M M2","m m3","T/m2","ton","頓"})
                Check(!compat.ConvertQuantityToBaseUnit(1,bad).Success,"production-style whitespace/ambiguity rejection: "+bad);
            var alias=db.UnitMasters.Single(x=>x.UnitName=="噸");
            alias.ToBaseFactor=1; db.SaveChanges();
            var conflict=new UnitConversionService(db);
            Check(!conflict.CanConvert("噸",kg.UnitId) && conflict.CanConvert("t",kg.UnitId),
                "conflicting explicit tonne alias rejected without breaking canonical t");
            alias.ToBaseFactor=1000; db.SaveChanges();
            var cleanSql=File.ReadAllText(Path.Combine(Path.GetDirectoryName(allUnitsMigrationPath)!, "20261201_canonical_unit_cleanup.sql"));
            db.Database.ExecuteSqlRaw(cleanSql); db.Database.ExecuteSqlRaw(cleanSql);
            db.ChangeTracker.Clear();
            var clean=new UnitConversionService(db);
            Check(db.UnitMasters.Count()==89,"canonical unit cleanup removes only explicit redundant aliases");
            foreach(var (source,target) in new (string,string)[]{("公斤","kg"),("千克","kg"),("㎏","kg"),("ｋｇ","kg"),("kilogram","kg"),("噸","t"),("公噸","t"),("tonne","t"),("ｔ","t"),("公克","g"),("克","g"),("gram","g"),("ｇ","g"),("公尺","m"),("米","m"),("ｍ","m"),("meter","m"),("metre","m"),("公分","cm"),("厘米","cm"),("㎝","cm"),("ｃｍ","cm"),("公里","km"),("千米","km"),("㎞","km"),("m²","m2"),("㎡","m2"),("平方公尺","m2"),("平方米","m2"),("ｍ２","m2"),("cm²","cm2"),("㎠","cm2"),("平方公分","cm2"),("平方厘米","cm2"),("公頃","ha"),("m³","m3"),("㎥","m3"),("立方公尺","m3"),("立方米","m3"),("ｍ３","m3"),("公升","l"),("升","l"),("ℓ","l"),("ｌ","l"),("liter","l"),("litre","l"),("毫升","ml"),("㎖","ml"),("cm³","cm3"),("㎤","cm3"),("立方公分","cm3"),("立方厘米","cm3"),("cc","cm3"),("㏄","cm3")})
            {
                var targetUnit=db.UnitMasters.AsNoTracking().Single(x=>x.UnitName==target);
                Check(clean.TryGetConversionFactor(source,targetUnit.UnitId,out var factor,out _) && factor==1,
                    "removed spelling still resolves to canonical: "+source);
            }

        }
    }
}
