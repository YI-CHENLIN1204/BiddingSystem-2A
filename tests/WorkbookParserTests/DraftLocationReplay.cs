using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Services;

internal static class DraftLocationReplay
{
    public static void Run(int projectId)
    {
        var connection=Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if(string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Authorized connection required");
        using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
        using var tx=db.Database.BeginTransaction(IsolationLevel.RepeatableRead);
        db.Database.ExecuteSqlRaw("SET TRANSACTION READ ONLY");
        // Parameterized SQL selects only the explicitly requested synthetic draft.
        using var cmd=db.Database.GetDbConnection().CreateCommand();
        cmd.Transaction=Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(tx);
        cmd.CommandText="SELECT i.item_name,i.spec,i.unit,i.qty,i.mapping_status FROM public.final_bid_item i JOIN public.project_master p ON p.project_id=i.project_master_id WHERE p.project_id=@id AND p.history_status='Draft' AND NOT p.is_deleted AND p.project_name LIKE 'TEST%' ORDER BY i.final_bid_item_id";
        var param=cmd.CreateParameter(); param.ParameterName="id"; param.Value=projectId;cmd.Parameters.Add(param);
        var rows=new List<(string Name,string? Spec,string? Unit,decimal? Qty,string Status)>();
        using(var reader=cmd.ExecuteReader())
            while(reader.Read())rows.Add((reader.GetString(0),reader.IsDBNull(1)?null:reader.GetString(1),reader.IsDBNull(2)?null:reader.GetString(2),reader.IsDBNull(3)?null:reader.GetDecimal(3),reader.GetString(4)));
        if(rows.Count!=161)throw new InvalidOperationException("Expected 161 synthetic draft lines");
        var terms=(from entry in db.ItemDictionaries.AsNoTracking()
            join material in db.MaterialMasters.AsNoTracking() on entry.Material_Id equals material.MaterialId into materials
            from material in materials.DefaultIfEmpty()
            select new DictionaryMaterial(entry.Keyword,entry.Material_Id,material==null?0:material.UnitId,material!=null && material.IsActive)).ToArray();
        var catalog=(from material in db.MaterialMasters.AsNoTracking()
            join unit in db.UnitMasters.AsNoTracking() on material.UnitId equals unit.UnitId
            select new DictionaryMaterial(material.MaterialName,material.MaterialId,material.UnitId,material.IsActive && unit.IsActive)).ToArray();
        var matcher=new SafeMaterialDictionary(terms,catalog);
        var units=new UnitConversionService(db);
        var result=rows.Select(r=>{
            var original=matcher.Decide(r.Name,r.Spec,r.Unit,r.Qty,units.CanConvert);
            var evidence=matcher.ReviewSeparatedCoreLocation(r.Name,r.Spec,r.Unit,r.Qty,units.CanConvert);
            var expected=r.Name.StartsWith("竹節鋼筋材料 ",StringComparison.Ordinal)&&r.Spec=="SD420 D19/D22"?2:
                r.Name.StartsWith("預拌混凝土 ",StringComparison.Ordinal)&&string.Equals(r.Spec,"3500psi",StringComparison.OrdinalIgnoreCase)?1:0;
            return new { Original=original.Match?.MaterialId, Candidate=evidence?.MaterialId, Expected=expected,
                r.Status, r.Qty,r.Unit };
        }).ToArray();
        var summary=new { ProjectId=projectId,Rows=rows.Count,Terms=terms.Length,Catalog=catalog.Length,
            StoredAuto=result.Count(x=>x.Status=="Auto"),OriginalMatches=result.Count(x=>x.Original.HasValue),
            CandidateMatches=result.Count(x=>x.Candidate.HasValue),ExpectedCore=result.Count(x=>x.Expected!=0),
            CoreCorrect=result.Count(x=>x.Expected!=0&&x.Candidate==x.Expected),
            UnexpectedCandidates=result.Count(x=>x.Expected==0&&x.Candidate.HasValue),
            IncorrectCore=result.Count(x=>x.Expected!=0&&x.Candidate.HasValue&&x.Candidate!=x.Expected),
            Limit="Synthetic development draft; identity evidence only; not quantity approval or independent accuracy" };
        tx.Rollback();
        Console.WriteLine(JsonSerializer.Serialize(summary));
    }
}
