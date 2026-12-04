using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Services;

internal static class FrozenIdentityReplay
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive=true, WriteIndented=true };
    private sealed record InputRow(int FileIndex,int SheetIndex,int RowNumber,string Name,string? Spec,string Unit,decimal Quantity,string Label,string Scope,string Revision);
    private sealed record Input(InputRow[] Rows);
    private sealed record Decision(int? MaterialId,bool IdentityOnly,string? Code);
    private sealed record Result(int FileIndex,int SheetIndex,int RowNumber,string Label,string Scope,string Revision,Decision Original,Decision R01,Decision R02,Decision D117,Decision D122);
    private static Decision Snapshot(SafeMappingDecision d) => new(d.Match?.MaterialId,SafeMaterialDictionary.IsIdentityOnly(d.Match?.Keyword),d.Code);
    private static Decision Combined(SafeMaterialDictionary matcher,InputRow r,Func<string?,int,bool> canConvert)
    {
        var prior=matcher.DecideExperimentalIdentityV2(r.Name,r.Spec,r.Unit,r.Quantity,canConvert);
        if(prior.Match is not null || prior.Code is not ("NO_DICTIONARY_MATCH" or "MAPPING_CONTEXT_REQUIRED")) return Snapshot(prior);
        var evidence=matcher.ReviewSeparatedCoreLocation(r.Name,r.Spec,r.Unit,r.Quantity,canConvert);
        return evidence is null ? Snapshot(prior) : new Decision(evidence.MaterialId,true,"QUANTITY_REVIEW_REQUIRED");
    }
    private static Decision Extended(SafeMaterialDictionary matcher,InputRow r,Func<string?,int,bool> canConvert)
    {
        var prior=Combined(matcher,r,canConvert);
        if(prior.MaterialId.HasValue || prior.Code!="MAPPING_CONTEXT_REQUIRED") return prior;
        var evidence=matcher.ReviewBoundedCoreAnnotation(r.Name,r.Spec,r.Unit,r.Quantity,canConvert);
        return evidence is null ? prior : new Decision(evidence.MaterialId,true,"QUANTITY_REVIEW_REQUIRED");
    }
    private static void Validate(Input input)
    {
        if(input.Rows is null || input.Rows.Length==0 ||
            input.Rows.Any(r=>r is null || r.FileIndex<0 || r.SheetIndex<0 || r.RowNumber<1 ||
                string.IsNullOrWhiteSpace(r.Name)||string.IsNullOrWhiteSpace(r.Unit)||r.Quantity<=0 ||
                r.Label is not ("P" or "N" or "U" or "OutsideReview") ||
                r.Scope is not ("exact_structural" or "other_heading" or "requires_scope_review" or "OutsideReview") ||
                r.Revision is not ("ordinary_code" or "split_or_change_code" or "missing_code" or "OutsideReview")) ||
            input.Rows.Select(r=>(r.FileIndex,r.SheetIndex,r.RowNumber)).Distinct().Count()!=input.Rows.Length)
            throw new InvalidDataException("Invalid or duplicate frozen rows.");
    }
    private static Result[] Evaluate(Input input,SafeMaterialDictionary matcher,Func<string?,int,bool> canConvert)
    {
        Validate(input);
        return input.Rows.Select(r=>new Result(r.FileIndex,r.SheetIndex,r.RowNumber,r.Label,r.Scope,r.Revision,
            Snapshot(matcher.Decide(r.Name,r.Spec,r.Unit,r.Quantity,canConvert)),
            Snapshot(matcher.DecideExperimentalIdentity(r.Name,r.Spec,r.Unit,r.Quantity,canConvert)),
            Snapshot(matcher.DecideExperimentalIdentityV2(r.Name,r.Spec,r.Unit,r.Quantity,canConvert)),
            Combined(matcher,r,canConvert),Extended(matcher,r,canConvert))).ToArray();
    }
    private static object Count(Result[] rows)
    {
        object Stats(Func<Result,Decision> pick)
        {
            int matched=rows.Count(r=>pick(r).MaterialId.HasValue);
            int identity=rows.Count(r=>pick(r).MaterialId.HasValue && pick(r).IdentityOnly);
            return new { Matched=matched, IdentityOnly=identity, NonIdentity=matched-identity,
                Pending=rows.Length-matched, Coverage=rows.Length==0 ? (decimal?)null : 100m*matched/rows.Length };
        }
        return new { Rows=rows.Length,Original=Stats(r=>r.Original),R01=Stats(r=>r.R01),R02=Stats(r=>r.R02),D117=Stats(r=>r.D117),D122=Stats(r=>r.D122) };
    }
    public static void Run(string path,string output)
    {
        byte[] bytes=File.ReadAllBytes(path);
        var input=JsonSerializer.Deserialize<Input>(bytes,Json)??throw new InvalidDataException("Invalid JSON.");
        Validate(input);
        var connection=Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if(string.IsNullOrWhiteSpace(connection))throw new InvalidOperationException("Authorized PostgreSQL connection required.");
        using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
        using var tx=db.Database.BeginTransaction(IsolationLevel.RepeatableRead);
        db.Database.ExecuteSqlRaw("SET TRANSACTION READ ONLY");
        var terms=(from entry in db.ItemDictionaries.AsNoTracking()
            join material in db.MaterialMasters.AsNoTracking() on entry.Material_Id equals material.MaterialId into materials
            from material in materials.DefaultIfEmpty()
            select new DictionaryMaterial(entry.Keyword,entry.Material_Id,material==null?0:material.UnitId,material!=null && material.IsActive)).ToArray();
        var catalog=(from material in db.MaterialMasters.AsNoTracking()
            join unit in db.UnitMasters.AsNoTracking() on material.UnitId equals unit.UnitId
            select new DictionaryMaterial(material.MaterialName,material.MaterialId,material.UnitId,material.IsActive && unit.IsActive)).ToArray();
        var units=new UnitConversionService(db);
        var rows=Evaluate(input,new SafeMaterialDictionary(terms,catalog),units.CanConvert);
        tx.Rollback();
        var summary=new { InputSha256=Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
            Terms=terms.Length,Catalog=catalog.Length,All=Count(rows),
            Core=Count(rows.Where(r=>r.Label!="OutsideReview").ToArray()),
            ProvisionalPositive=Count(rows.Where(r=>r.Label=="P").ToArray()),
            ProvisionalNegative=Count(rows.Where(r=>r.Label=="N").ToArray()),
            ProvisionalUnknown=Count(rows.Where(r=>r.Label=="U").ToArray()),
            StructuralPositive=Count(rows.Where(r=>r.Label=="P" && r.Scope=="exact_structural").ToArray()),
            OrdinaryStructuralPositive=Count(rows.Where(r=>r.Label=="P" && r.Scope=="exact_structural" && r.Revision=="ordinary_code").ToArray()),
            IndependentAccuracy=(decimal?)null, QuantityApprovalRate=(decimal?)null,
            Limit="Actual C# matching on frozen normalized development rows; not raw Excel parsing, independent labels, or quantity approval." };
        using(var f=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            JsonSerializer.Serialize(f,new { Summary=summary,Rows=rows },Json);
        // Aggregate only. Private row-level output is not sent to GitHub.
        Console.WriteLine(JsonSerializer.Serialize(summary,Json));
    }
    public static void Check()
    {
        var matcher=new SafeMaterialDictionary([], [new("混凝土",52,11,true)]);
        bool Unit(string? unit,int id)=>unit=="m3" && id==11;
        var x=new InputRow(0,0,1,"3250 PSI 預拌混凝土",null,"m3",3,"P","exact_structural","ordinary_code");
        var a=Evaluate(new Input([x,x with {RowNumber=2,Name="3250 PSI 預拌混凝土含澆灌"},
            x with {RowNumber=3,Name="回填 3750 PSI 混凝土"},x with {RowNumber=4,Name="回填 3750 PSI 混凝土 純工資",Label="N"},
            x with {RowNumber=5,Name="預拌混凝土 1F柱牆",Spec="3500psi"},
            x with {RowNumber=6,Name="混凝土澆置人工 1F柱牆",Spec="不含材料",Label="N"},
            x with {RowNumber=7,Name="7CMTH 2750 PSI 混凝土"}]),matcher,Unit);
        if(a.Count(r=>r.Original.MaterialId.HasValue)!=1||a.Count(r=>r.R01.MaterialId.HasValue)!=2||
            a.Count(r=>r.R02.MaterialId.HasValue)!=3||a.Any(r=>r.R02.MaterialId.HasValue&&!r.R02.IdentityOnly)||
            a.Count(r=>r.D117.MaterialId.HasValue)!=4||a.Any(r=>r.D117.MaterialId.HasValue&&!r.D117.IdentityOnly)||
            a.Any(r=>r.R02.MaterialId.HasValue&&r.R02!=r.D117)||a.Any(r=>r.Label=="N"&&r.D117.MaterialId.HasValue)||
            a.Count(r=>r.D122.MaterialId.HasValue)!=5||a.Any(r=>r.D117.MaterialId.HasValue&&r.D117!=r.D122)||
            a.Any(r=>r.D122.MaterialId.HasValue&&!r.D122.IdentityOnly)||a.Any(r=>r.Label=="N"&&r.D122.MaterialId.HasValue))
            throw new InvalidOperationException("Frozen replay comparison failed");
        foreach(var bad in new[]{new Input([x,x]),new Input([x with {Quantity=0}]),new Input([x with {Label="Approved"}])})
        {
            bool rejected=false;
            try { Validate(bad); } catch(InvalidDataException) { rejected=true; }
            if(!rejected)throw new InvalidOperationException("Invalid input accepted");
        }
        Console.WriteLine("PASS: frozen replay actual matcher, 1/2/3/4/5 matches and no non-identity authorization; duplicate/invalid/unsupported label rejected");
    }
}
