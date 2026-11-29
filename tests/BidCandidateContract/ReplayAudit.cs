using System.Text.Json;
using System.Text.Json.Serialization;
using 崴正.Services.Research;

// Offline comparison against frozen research output, not a ground-truth or API test.
// The fixture and detailed report may contain confidential row locators; keep them local.
internal static class ReplayAudit
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        WriteIndented = true
    };
    internal sealed record ReplayRow(CandidateInput Input, string[] ExpectedFamilies,
        string ExpectedState, int? ExpectedMaterialId, decimal? ExpectedQuantity);
    internal sealed record Fixture(string ReferenceVersion, MasterSnapshot[] Masters, ReplayRow[] Rows);
    internal sealed record Difference(string Document, string Sheet, int Row, string Field,
        string? Expected, string? Actual, string Category);
    internal sealed record Summary(string Document, int Rows, int ReferenceCoverage, int CSharpCoverage,
        int FamilyMatch, int StateMatch, int MasterMatch, int ReferencePreview, int CSharpPreview,
        int QuantityMatch, int ExactQuantityMatch, int ReviewScopeDifferences, int AddedPreviews,
        int RemovedPreviews, int UnexpectedRemovedPreviews, int UnsafePublications, int AllMatch);
    internal sealed record Report(string ReferenceVersion, Summary[] Groups, Difference[] Differences);
    private static string? Value(decimal? v) => v?.ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static string? Id(int? v) => v?.ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static bool QuantityEqual(decimal? a, decimal? b) =>
        a == b || (a.HasValue && b.HasValue && a.Value >= 0 && b.Value >= 0 && Math.Abs(a.Value - b.Value) <= 0.000001m);
    private static Report Compare(Fixture fixture)
    {
        if (fixture.ReferenceVersion != "V8" || fixture.Rows.Length == 0)
            throw new ArgumentException("Expected nonempty frozen V8 fixture.");
        var service = new BidCandidatePreviewService(fixture.Masters);
        var diffs = new List<Difference>();
        var summaries = new List<Summary>();
        foreach (var group in fixture.Rows.GroupBy(x => x.Input.Document, StringComparer.Ordinal))
        {
            var rows = group.ToArray();
            if (rows.Select(x=>x.Input.ProjectType).Distinct().Count()!=1)
                throw new ArgumentException("Mixed project types within one document.");
            var results = service.EvaluateDocument(rows.Select(x => x.Input));
            int refCoverage=0, csCoverage=0, family=0, state=0, master=0, refQty=0, csQty=0,
                qty=0, exact=0, scope=0, added=0, removed=0, unexpectedRemoved=0, unsafeCount=0, all=0;
            for (int i=0; i<rows.Length; i++)
            {
                var e=rows[i]; var a=results[i]; var r=e.Input;
                if (a.Source!=r) throw new InvalidOperationException("Source alignment mismatch.");
                void Diff(string field,string? expected,string? actual,string category="REVIEW") =>
                    diffs.Add(new(r.Document,r.Sheet,r.Row,field,expected,actual,category));
                var expectedSet=e.ExpectedFamilies.ToHashSet(StringComparer.Ordinal);
                var actualSet=a.Families.ToHashSet(StringComparer.Ordinal);
                bool f=expectedSet.SetEquals(actualSet), s=e.ExpectedState==a.IdentityState,
                    m=e.ExpectedMaterialId==a.CandidateMaterialId, q=QuantityEqual(e.ExpectedQuantity,a.PreviewQuantity);
                refCoverage+=expectedSet.Count>0?1:0; csCoverage+=actualSet.Count>0?1:0;
                family+=f?1:0; state+=s?1:0; master+=m?1:0; qty+=q?1:0;
                exact+=e.ExpectedQuantity==a.PreviewQuantity?1:0;
                refQty+=e.ExpectedQuantity.HasValue?1:0; csQty+=a.PreviewQuantity.HasValue?1:0;
                if(!f)Diff("Family",string.Join(" / ",expectedSet.OrderBy(x=>x,StringComparer.Ordinal)),
                    string.Join(" / ",actualSet.OrderBy(x=>x,StringComparer.Ordinal)));
                if(!s)Diff("State",e.ExpectedState,a.IdentityState);
                if(!m)Diff("MasterId",Id(e.ExpectedMaterialId),Id(a.CandidateMaterialId));
                if(!q)
                {
                    var category="REVIEW";
                    if(!e.ExpectedQuantity.HasValue && a.PreviewQuantity.HasValue){added++;category="ADDED_PREVIEW_REVIEW";}
                    else if(e.ExpectedQuantity.HasValue && !a.PreviewQuantity.HasValue)
                    {
                        removed++;
                        if(r.Document=="review" && (r.MajorCategory is "鋼筋工程" or "混凝土工程") && a.Reason=="OUT_OF_SCOPE")
                        {scope++;category="REVIEW_LAYOUT_SCOPE_DIFFERENCE";}
                        else{unexpectedRemoved++;category="REMOVED_PREVIEW_REVIEW";}
                    }
                    Diff("PreviewQuantity",Value(e.ExpectedQuantity),Value(a.PreviewQuantity),category);
                }
                if(a.CanPublish){unsafeCount++;Diff("CanPublish","false","true","SAFETY_FAILURE");}
                all+=f&&s&&m&&q&&!a.CanPublish?1:0;
            }
            summaries.Add(new(group.Key,rows.Length,refCoverage,csCoverage,family,state,master,refQty,csQty,
                qty,exact,scope,added,removed,unexpectedRemoved,unsafeCount,all));
        }
        return new(fixture.ReferenceVersion,summaries.ToArray(),diffs.ToArray());
    }
    private static int Replay(string input,string output)
    {
        var fixture=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(input),Json)
            ?? throw new ArgumentException("Missing fixture.");
        var report=Compare(fixture);
        using(var stream=new FileStream(output,FileMode.CreateNew,FileAccess.Write))
            JsonSerializer.Serialize(stream,report,Json);
        // Only aggregate counts are printed; raw row content is never sent to a server.
        Console.WriteLine(JsonSerializer.Serialize(report.Groups,Json));
        Console.WriteLine($"Rows: {report.Groups.Sum(g=>g.Rows)}; Differences: {report.Differences.Length}");
        return report.Groups.Any(g=>g.UnsafePublications>0)?1:0;
    }
    private static void SelfTest()
    {
        var masters=new MasterSnapshot[]{new(1,"混凝土","M3",true,true,1),new(2,"鋼筋","KG",true,true,1),new(3,"結構鋼骨","KG",true,true,1)};
        CandidateInput R(string doc,int row,string name,string unit,decimal q,string major="結構體工程")=>
            new(doc,"A",row,"住宅",major,"1",name,"","",unit,q);
        var fixture=new Fixture("V8",masters,new ReplayRow[]{
            new(R("final",1,"鋼筋材料費","T",1),["鋼筋主材"],"SINGLE_FAMILY_REVIEW",2,1000m),
            new(R("final",2,"混凝土","M3",3),["混凝土主材"],"SINGLE_FAMILY_REVIEW",1,3.0000000001m),
            new(R("final",3,"工業捲門","樘",1),["門窗工程"],"SINGLE_FAMILY_REVIEW",null,null),
            new(R("final",4,"鋼筋","kg",7),["鋼筋主材"],"SINGLE_FAMILY_REVIEW",2,null),
            new(R("review",1,"鋼筋","kg",9,"鋼筋工程"),["鋼筋主材"],"SINGLE_FAMILY_REVIEW",2,9m)
        });
        var dir=Path.Combine(Path.GetTempPath(),"candidate-replay-"+Guid.NewGuid());
        Directory.CreateDirectory(dir);
        try
        {
            var input=Path.Combine(dir,"fixture.json");var output=Path.Combine(dir,"report.json");
            File.WriteAllText(input,JsonSerializer.Serialize(fixture,Json));
            if(Replay(input,output)!=0)throw new Exception("Unexpected publication failure");
            var report=JsonSerializer.Deserialize<Report>(File.ReadAllText(output),Json)!;
            var final=report.Groups.Single(g=>g.Document=="final");
            var review=report.Groups.Single(g=>g.Document=="review");
            if(final.Rows!=4||final.FamilyMatch!=3||final.QuantityMatch!=3||final.ExactQuantityMatch!=2
                ||final.AddedPreviews!=1||final.AllMatch!=2||review.ReviewScopeDifferences!=1
                ||review.RemovedPreviews!=1||review.UnexpectedRemovedPreviews!=0||review.AllMatch!=0
                ||report.Differences.Length!=3||report.Groups.Any(g=>g.UnsafePublications!=0))
                throw new Exception("Replay audit comparison selftest failed.");
            Console.WriteLine("REPLAY AUDIT SELFTEST PASS: five synthetic rows, three intentional differences");
        }
        finally {Directory.Delete(dir,true);}
    }
    internal static int Run(string[] args)
    {
        if(args.Length==1 && args[0]=="--replay-selftest"){SelfTest();return 0;}
        if(args.Length==3 && args[0]=="--replay")return Replay(args[1],args[2]);
        Console.Error.WriteLine("Usage: --replay <private-fixture.json> <new-report.json> | --replay-selftest");
        return 2;
    }
}
