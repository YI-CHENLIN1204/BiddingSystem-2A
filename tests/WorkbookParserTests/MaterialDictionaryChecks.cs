using System.Text.Json;
using 崴正.Services;

internal static class MaterialDictionaryChecks
{
    public static void Run()
    {
        VerifyIndependentPanel();
        var coreSteel = new DictionaryMaterial("鋼筋", 51, 10, true);
        var coreConcrete = new DictionaryMaterial("混凝土", 52, 11, true);
        var coreMatcher = new SafeMaterialDictionary([], [coreSteel, coreConcrete]);
        bool CoreUnit(string? unit, int id) => (unit,id) is ("kg" or "t",10) or ("m3",11);
        var coreDecision = coreMatcher.Decide("SD420W 竹節鋼筋 D19 材料", "標準規格", "kg", 10, CoreUnit);
        if (coreDecision.Match?.MaterialId != 51 || !SafeMaterialDictionary.IsIdentityOnly(coreDecision.Match?.Keyword) ||
            coreDecision.Code != "QUANTITY_REVIEW_REQUIRED" ||
            coreMatcher.Decide("預拌混凝土 f'c=280", "標準規格", "m3", 10, CoreUnit).Match?.MaterialId != 52 ||
            coreMatcher.Decide("鋼筋", "標準規格", "t", 10, CoreUnit).Match?.MaterialId != 51 ||
            coreMatcher.Decide("SRC 鋼筋材料示意", "標準規格", "kg", 10, CoreUnit).Match is not null ||
            coreMatcher.Decide("SD420W 竹節鋼筋 D19 材料", "純工資", "kg", 10, CoreUnit).Match is not null ||
            coreMatcher.Decide("SD420W 竹節鋼筋 D19 材料", "混凝土", "kg", 10, CoreUnit).Match is not null ||
            coreMatcher.Decide("預拌混凝土 f'c=280", "標準規格", "kg", 10, CoreUnit).Match is not null ||
            new SafeMaterialDictionary([new DictionaryMaterial("SD420W 竹節鋼筋 D19 材料 | 標準規格",51,10,true)],[coreSteel])
                .Decide("SD420W 竹節鋼筋 D19 材料","標準規格","kg",10,CoreUnit).Match?.Keyword.StartsWith("IDENTITY:",StringComparison.Ordinal) != false)
            throw new InvalidOperationException("core identity-only fallback and exact alias priority");
        // Invented combined-field contracts, independent of actual company files.
        var structural = new DictionaryMaterial("結構鋼骨", 53, 12, true);
        var combinedCatalog = new[] { coreSteel, coreConcrete, structural };
        var combined = new SafeMaterialDictionary([], combinedCatalog);
        bool CombinedUnit(string? unit, int id) => CoreUnit(unit,id) || (unit,id) is ("kg" or "t",12);
        foreach (var (name, unit, id) in new[]
        {
            ("鋼筋 SD420 D25", "kg", 51),
            ("ＳＤ４２０Ｗ 竹節鋼筋 Ｄ１９ 材料", "t", 51),
            ("竹節鋼筋 #4", "kg", 51),
            ("預拌混凝土 f'c=280", "m3", 52),
            ("混凝土 35 MPa", "m3", 52),
            ("結構鋼骨 SN490B", "kg", 53)
        })
        {
            foreach (string? specText in new string?[] { null, "", name })
            {
                var d = combined.Decide(name, specText, unit, 10, CombinedUnit);
                if (d.Match?.MaterialId != id || !SafeMaterialDictionary.IsIdentityOnly(d.Match?.Keyword) ||
                    d.Code != "QUANTITY_REVIEW_REQUIRED" || SafeMaterialDictionary.QualifiedKeyword(name, specText) is not null)
                    throw new InvalidOperationException("combined core identity-only: " + name);
            }
        }
        foreach (var (name, specText, unit, qty) in new (string, string?, string?, decimal?)[]
        {
            ("鋼筋", null, "kg", 10),
            ("混凝土", null, "m3", 10),
            ("鋼筋 SD420 D25", "N/A", "kg", 10),
            ("鋼筋 SD420 D25", null, "m3", 10),
            ("鋼筋 SD420 D25", null, null, 10),
            ("鋼筋 SD420 D25", null, "kg", null),
            ("鋼筋 SD420 D25", null, "kg", 0),
            ("鋼筋 SD420 D25", null, "kg", -1),
            ("鋼筋 SD420 D25 供料及施工", null, "kg", 10),
            ("鋼筋 SD420 D25 純工資", null, "kg", 10),
            ("鋼筋 SD420 D25 試驗", null, "kg", 10),
            ("鋼筋 SD420 D25 續接器", null, "kg", 10),
            ("鋼筋 SD420 D25 混凝土", null, "kg", 10),
            ("鋼筋 SD420 D25 | 材料", null, "kg", 10),
            ("預拌混凝土 f'c=280 澆置人工", null, "m3", 10),
            ("預拌混凝土 f'c=280 示意", null, "m3", 10),
            ("結構鋼骨 SN490B 拆除", null, "kg", 10),
            ("PVC-U 排水管 DN50", null, "kg", 10)
        })
            if (combined.Decide(name, specText, unit, qty, CombinedUnit).Match is not null)
                throw new InvalidOperationException("combined identity must remain pending: " + name);
        // Generic invented examples; no company tender rows or quantities.
        foreach (var (name, unit, id) in new[]
        {
            ("預拌混凝土 (4,500 PSI)", "m3", 52),
            ("5500PSI 混凝土", "m3", 52),
            ("175 kg/cm2 預拌混凝土", "m3", 52),
            ("SD-490 高拉力鋼筋 (#6~#8)", "kg", 51),
            ("中拉力鋼筋 SD280 (D13-D16)", "kg", 51)
        })
        {
            var d = combined.Decide(name, null, unit, 3, CombinedUnit);
            if (d.Match?.MaterialId != id || !SafeMaterialDictionary.IsIdentityOnly(d.Match?.Keyword) ||
                d.Code != "QUANTITY_REVIEW_REQUIRED")
                throw new InvalidOperationException("expanded generic core format: " + name);
        }
        foreach (var (name, unit) in new[]
        {
            ("預拌混凝土 (4,500 PSI) 澆置人工", "m3"),
            ("5500PSI 混凝土 壓送費", "m3"),
            ("5500PSI 混凝土 供料及施工", "m3"),
            ("SD-490 高拉力鋼筋 (#6~#8) 綁紮費", "kg"),
            ("SD-490 高拉力鋼筋 (#6~#8) 續接器", "kg"),
            ("5500PSI 混凝土", "kg"),
            ("SD-490 高拉力鋼筋 (#6~#8)", "m3")
        })
            if (combined.Decide(name, null, unit, 3, CombinedUnit).Match is not null)
                throw new InvalidOperationException("expanded generic guard: " + name);
        Console.WriteLine("PASS: expanded generic PSI, strength and rebar notation; service and unit guards retained");
        foreach (var name in new[]{"SD-490 高拉力鋼筋材料 D22(含)以上","SD280 中拉力鋼筋材料費 #4 以下"})
        {
            var result=combined.Decide(name,null,"kg",3,CombinedUnit);
            if(result.Match?.MaterialId!=51 || result.Code!="QUANTITY_REVIEW_REQUIRED" ||
                !SafeMaterialDictionary.IsIdentityOnly(result.Match?.Keyword))
                throw new InvalidOperationException("explicit rebar material size bound");
        }
        foreach(var (name,unit) in new[]{
            ("SD-490 高拉力鋼筋材料 D22(含)以上 綁紮費","kg"),
            ("SD-490 高拉力鋼筋材料 D22(含)以上 供料及施工","kg"),
            ("SD-490 高拉力鋼筋材料 D22(含)以上","m3"),
            ("SD-490 高拉力鋼筋 D22(含)以上","kg")})
            if(combined.Decide(name,null,unit,3,CombinedUnit).Match is not null)
                throw new InvalidOperationException("size-bound identity guard");
        Console.WriteLine("PASS: explicit rebar material size bounds; service and physical unit guards retained");
        // Generic token-order and material/service separation, not company rows.
        foreach(var (name,unit,id) in new[]{
            ("預拌混凝土 3600 PSI TH=18cm","m3",52),
            ("普通拉力鋼筋 (#5) (SD280)","kg",51),
            ("竹節鋼筋 (D16) SD420W","kg",51)})
        {
            var d=combined.Decide(name,null,unit,3,CombinedUnit);
            if(d.Match?.MaterialId!=id || d.Code!="QUANTITY_REVIEW_REQUIRED" ||
                !SafeMaterialDictionary.IsIdentityOnly(d.Match?.Keyword))
                throw new InvalidOperationException("token identity grammar");
        }
        foreach(var (name,unit) in new[]{
            ("預拌混凝土 3600 PSI TH=18cm 施工費","m3"),
            ("預拌混凝土 3600 PSI 4200 PSI TH=18cm","m3"),
            ("普通拉力鋼筋 (#5) (SD280) 純工資","kg"),
            ("普通拉力鋼筋 (#5) (SD280)","m3")})
            if(combined.Decide(name,null,unit,3,CombinedUnit).Match is not null)
                throw new InvalidOperationException("token grammar unsafe acceptance");
        foreach(var (name,unit,id) in new[]{
            ("3600 PSI 預拌混凝土及壓送搗實","m3",52),
            ("SD420 竹節鋼筋及綁紮 #7","kg",51)})
        {
            var e=combined.ReviewCoreEvidence(name,null,unit,3,CombinedUnit);
            if(e?.MaterialId!=id || e.Scope!="SERVICE_SCOPE_UNCONFIRMED" ||
                combined.Decide(name,null,unit,3,CombinedUnit).Match is not null)
                throw new InvalidOperationException("service evidence cannot publish or map");
        }
        foreach(var (name,unit) in new[]{
            ("SD420 鋼筋綁紮 #7","kg"),
            ("SD420 鋼筋及綁紮 #7 純工資","kg"),
            ("SD420 鋼筋續接器 #7","kg"),
            ("3600 PSI 預拌混凝土及澆置 拆除","m3"),
            ("3600 PSI 預拌混凝土及澆置","kg"),
            ("3600 PSI 預拌混凝土 4200 PSI 及澆置","m3")})
            if(combined.ReviewCoreEvidence(name,null,unit,3,CombinedUnit) is not null)
                throw new InvalidOperationException("review evidence guard");
        if(new SafeMaterialDictionary([new DictionaryMaterial("鋼筋",52,11,true)],combinedCatalog)
            .ReviewCoreEvidence("SD420 鋼筋及綁紮 #7",null,"kg",3,CombinedUnit) is not null)
            throw new InvalidOperationException("review dictionary conflict");
        Console.WriteLine("PASS: token order and separate non-publishable material/service evidence");
        const string combinedName = "鋼筋 SD420 D25";
        if (new SafeMaterialDictionary([new DictionaryMaterial("鋼筋", 52, 11, true)], combinedCatalog)
                .Decide(combinedName, null, "kg", 10, CombinedUnit).Code != "DICTIONARY_CONFLICT" ||
            new SafeMaterialDictionary([], [coreSteel, coreSteel with { MaterialId = 54 }])
                .Decide(combinedName, null, "kg", 10, CombinedUnit).Code != "DICTIONARY_CONFLICT" ||
            new SafeMaterialDictionary([], [coreSteel with { IsActive = false }])
                .Decide(combinedName, null, "kg", 10, CombinedUnit).Code != "MATERIAL_UNAVAILABLE" ||
            new SafeMaterialDictionary([], [coreConcrete])
                .Decide(combinedName, null, "kg", 10, CombinedUnit).Match is not null ||
            new SafeMaterialDictionary([], [coreSteel with { UnitId = 11 }])
                .Decide(combinedName, null, "m3", 10, CombinedUnit).Code != "MAPPING_UNIT_MISMATCH")
            throw new InvalidOperationException("combined core conflict, availability and physical-unit guards");
        Console.WriteLine("PASS: combined name/spec core identity only; no fabricated alias or publication authorization");
        var catalogEntry = new DictionaryMaterial("PVC-U 排水管及管件安裝", 42, 10, true);
        bool CatalogUnit(string? unit, int id) => unit == "m" && id == 10;
        var catalog = new SafeMaterialDictionary([], [catalogEntry, new DictionaryMaterial("鋼筋", 1, 10, true)]);
        if (catalog.Decide("PVC-U 排水管及管件安裝－A棟/B1（標準規格）", "標準規格", "m", 1, CatalogUnit).Match?.MaterialId != 42 ||
            catalog.Decide("PVC-U 排水管及管件安裝－廠房作業區2", "標準規格", "m", 1, CatalogUnit).Match?.MaterialId != 42 ||
            catalog.Decide("PVC-U 排水管及管件安裝－A棟/B1（不同規格）", "標準規格", "m", 1, CatalogUnit).Match is not null ||
            catalog.Decide("PVC-U 排水管及管件安裝－DN50", "標準規格", "m", 1, CatalogUnit).Match is not null ||
            catalog.Decide("PVC-U 排水管及管件安裝", "純工資", "m", 1, CatalogUnit).Match is not null ||
            catalog.Decide("PVC-U 排水管及管件安裝", "標準規格", "kg", 1, CatalogUnit).Match is not null ||
            catalog.Decide("PVC-U 排水管及管件安裝", "標準規格", "m", 0, CatalogUnit).Match is not null ||
            catalog.Decide("鋼筋", "SD420", "m", 1, CatalogUnit).Match is not null ||
            new SafeMaterialDictionary([], [catalogEntry, catalogEntry with { MaterialId = 43 }])
                .Decide(catalogEntry.Keyword, "標準規格", "m", 1, CatalogUnit).Match is not null ||
            new SafeMaterialDictionary([new DictionaryMaterial("排水管", 43, 10, true)], [catalogEntry])
                .Decide(catalogEntry.Keyword, "標準規格", "m", 1, CatalogUnit).Match is not null)
            throw new InvalidOperationException("catalog identity guard");
        foreach (var (name, specText, expected, review) in new[]
        {
            ("預拌混凝土", "含材料工資與施工", "MATERIAL_AND_LABOR", true),
            ("竹節鋼筋含材料、工資及施工", "SD420", "MATERIAL_AND_LABOR", true),
            ("鋼筋", "純材料費", "MATERIAL_ONLY", false),
            ("鋼筋", "純工資", "LABOR_ONLY", true),
            ("預拌混凝土", "不含材料工資與施工", "UNKNOWN", false),
            ("預拌混凝土", "含材料工資與施工分別計價", "UNKNOWN", false),
            ("鋼筋純工資", "純材料費", "CONFLICT", true),
            ("鋼筋", "SD420", "UNKNOWN", false),
            ("鋼筋", "供料及施工", "MATERIAL_AND_LABOR", true),
        })
        {
            var result = BillingScopeReview.Describe(name, specText);
            if (result.Scope != expected || result.QuantityReviewRequired != review)
                throw new InvalidOperationException("billing advisory: " + name + "/" + specText);
        }
        if (TwoAScopePolicy.ExcludesMaterialQuantity("預拌混凝土", "含材料工資與施工"))
            throw new InvalidOperationException("billing advisory must not add blanket exclusion");
        var crossSource = new SafeMaterialDictionary([
            new DictionaryMaterial("耐蝕管 | ASTM A312", 42, 10, true),
            new DictionaryMaterial("耐蝕管 | ASTM A312 供料及安裝", 42, 10, true)
        ]);
        bool CompatiblePipe(string? unit, int id) => unit == "m" && id == 10;
        if (crossSource.Decide("耐蝕管", "ＡＳＴＭ　Ａ３１２", "m", 1, CompatiblePipe).Match?.MaterialId != 42 ||
            crossSource.Decide("耐蝕管異名", "ASTM A312", "m", 1, CompatiblePipe).Match is not null ||
            crossSource.Decide("耐蝕管", "ASTM A312 供料及安裝", "m", 1, CompatiblePipe).Code != "COMPOSITE_QUANTITY_EXCLUDED" ||
            crossSource.SuggestForReview("耐蝕管", "ASTM A312 供料及安裝", "m", 1, CompatiblePipe) is not null)
            throw new InvalidOperationException("cross-source alias and visible composite guard");
        foreach (var (name, wordingSpec, excluded) in new (string Name, string? Spec, bool Excluded)[]
        {
            ("鋼筋材料及加工綁紮", "SD420", true),
            ("預拌混凝土", "含泵送與澆置", true),
            ("鋼筋供料及施工分開計價", "SD420", false),
            ("鋼筋材料", "供料與安裝分別計價", false),
            ("預拌混凝土", "不含泵送與澆置", false),
            ("預拌混凝土", "泵送規格 3000 PSI", false),
            ("鋼筋材料", "加工設備", false),
            ("鋼筋供料及施工分開計價", "連工帶料", true),
        })
        {
            if (TwoAScopePolicy.IsExplicitSupplyAndInstall(name, wordingSpec) != excluded)
                throw new InvalidOperationException($"composite wording: {name} {wordingSpec}");
            Console.WriteLine($"PASS: composite wording: {name} {wordingSpec}");
        }
        Console.WriteLine("PASS: cross-source formatted exact alias, unknown alias and composite guard");
        const string title = "竹節鋼筋";
        const string spec = "SD420";
        var legacy = new DictionaryMaterial(title, 1, 10, true);
        var approved = new DictionaryMaterial(title + " | " + spec, 1, 10, true);
        var concrete = new DictionaryMaterial("預拌混凝土 | 280 kgf/cm²", 2, 11, true);
        var dictionary = new SafeMaterialDictionary([legacy, approved, concrete]);

        bool Compatible(string? unit, int id) => (unit, id) is ("kg" or "t", 10) or ("m3", 11);
        SafeMappingDecision Decide(string? name, string? grade, string? unit = "kg", decimal? qty = 2) =>
            dictionary.Decide(name, grade, unit, qty, Compatible);
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("FAIL: " + label);
            Console.WriteLine("PASS: " + label);
        }

        Check(Decide(" 竹節鋼筋　", "ｓｄ４２０", "t").Match?.MaterialId == 1, "qualified alias, width/case/whitespace and convertible unit");
        Check(Decide("預拌混凝土", "280 kgf/cm2", "m3").Match?.MaterialId == 2, "qualified concrete strength");
        Check(Decide("預拌混凝土", "350 kgf/cm2", "m3").Match is null, "different concrete strength is pending");
        Check(Decide("未知別名", spec).Code == "NO_DICTIONARY_MATCH", "unseen alias");
        Check(Decide("材料", spec).Match is null && Decide("A-01", spec).Match is null, "generic names and codes");
        Check(Decide(title, null).Match is null && Decide(title, "N/A").Match is null, "specification required");
        Check(Decide(title, spec, null).Match is null && Decide(title, spec, "unknown").Match is null, "missing and unknown units");
        Check(new decimal?[] {null, 0, -1}.All(q => Decide(title, spec, qty:q).Match is null), "invalid quantity");
        Check(new SafeMaterialDictionary([approved with {IsActive = false}])
            .Decide(title, spec, "kg", 1, Compatible).Code == "MATERIAL_UNAVAILABLE", "inactive or missing material");
        Check(new SafeMaterialDictionary([approved, legacy with {MaterialId = 2}])
            .Decide(title, spec, "kg", 1, Compatible).Code == "DICTIONARY_CONFLICT", "more than one material across matching aliases");
        Check(new SafeMaterialDictionary([approved, approved with {MaterialId = 2}])
            .Decide(title, spec, "kg", 1, Compatible).Code == "DICTIONARY_CONFLICT", "same dictionary term with different materials");
        Check(new SafeMaterialDictionary([legacy]).Decide(title, spec, "kg", 1, Compatible).Match is null, "legacy alias is only a candidate");
    }

    private static void VerifyIndependentPanel()
    {
        byte[] contents = System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "material-alias-panel.json")).Replace("\r\n", "\n"));
        const string expected = "9258d7c12dd9232f6b8adc404dcb2215e9b655dd66b1d29b9feecc0d430a084e";
        if (!Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(contents))
                .Equals(expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("independent alias panel digest mismatch");
        var panel = JsonSerializer.Deserialize<ReplayInput>(contents)!;
        var matcher = new SafeMaterialDictionary(panel.Dictionary);
        bool Compatible(string? unit, int id) => panel.Units.GetValueOrDefault(unit ?? "") == id;
        foreach (var row in panel.Rows)
        {
            var actual = matcher.Decide(row.Name, row.Spec, row.Unit, row.Quantity, Compatible);
            var candidate = matcher.SuggestForReview(row.Name, row.Spec, row.Unit, row.Quantity, Compatible);
            if (actual.Match?.MaterialId != row.ExpectedAuto || candidate != row.ExpectedCandidate)
                throw new InvalidOperationException("independent alias panel: " + row.Id);
            Console.WriteLine("PASS: independent alias panel: " + row.Id);
        }
    }

    public static void Replay(string inputPath, string outputPath)
    {
        var input = JsonSerializer.Deserialize<ReplayInput>(File.ReadAllText(inputPath))!;
        var dictionary = new SafeMaterialDictionary(input.Dictionary);
        var baseline = input.Dictionary.OrderByDescending(x => x.Keyword.Length).ToArray();
        var records = input.Rows.Select(row =>
        {
            var old = baseline.FirstOrDefault(x => row.Name.Contains(x.Keyword, StringComparison.OrdinalIgnoreCase)
                || row.Spec.Contains(x.Keyword, StringComparison.OrdinalIgnoreCase));
            var next = dictionary.Decide(row.Name, row.Spec, row.Unit, row.Quantity,
                (unit, id) => input.Units.GetValueOrDefault(unit ?? "") == id);
            int? candidate = next.Code == "UNVERIFIED_SPEC"
                ? dictionary.SuggestForReview(row.Name, row.Spec, row.Unit, row.Quantity,
                    (unit, id) => input.Units.GetValueOrDefault(unit ?? "") == id)
                : null;
            bool priceEligible = TwoAScopePolicy.ResolveEffectiveMajorCategory(null, row.Category, null, null) == "結構體工程" &&
                (row.Amount > 0 || (row.Quantity > 0 && row.UnitPrice > 0));
            return new { row.Id, Before = old?.MaterialId, After = next.Match?.MaterialId, next.Code, Candidate = candidate,
                PriceEligible = priceEligible, ExplicitComposite = TwoAScopePolicy.IsExplicitSupplyAndInstall(row.Name, row.Spec) };
        }).ToArray();
        File.WriteAllText(outputPath, JsonSerializer.Serialize(records));
    }

    private sealed record ReplayInput(DictionaryMaterial[] Dictionary, ReplayRow[] Rows, Dictionary<string, int> Units);
    private sealed record ReplayRow(string Id, string Name, string Spec, string Unit, decimal? Quantity,
        int? ExpectedAuto = null, int? ExpectedCandidate = null, string? Category = null,
        decimal? Amount = null, decimal? UnitPrice = null);
}
