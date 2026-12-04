using 崴正.Services;

internal static class ExperimentalIdentityChecks
{
    public static void Run()
    {
        // Invented general examples; no customer workbook strings or prices.
        DictionaryMaterial[] catalog=[new("鋼筋",51,10,true),new("混凝土",52,11,true)];
        var d=new SafeMaterialDictionary([],catalog);
        bool Unit(string? unit,int id)=>(unit,id) is ("kg" or "t",10) or ("m3",11);
        int count=0;
        void Check(bool b,string label)
        {
            if(!b) throw new InvalidOperationException("FAIL "+label);
            count++; Console.WriteLine("PASS "+label);
        }
        foreach(var (name,unit,id) in new[]{
            ("3250 PSI 預拌混凝土含澆灌","m3",52),
            ("預拌混凝土工料含澆置 32 MPA","m3",52),
            ("4650 PSI 預拌混凝土及壓送搗實","m3",52),
            ("預拌混凝土含澆置 3650 PSI TH=27CM","m3",52),
            ("SD490W 竹節鋼筋及彎紮組立 D22","kg",51),
            ("普通鋼筋含綁紮 #7以上 (SD490)","t",51),
            ("SD-490 高拉力鋼筋與加工及組立 (D18-D22)","kg",51)
        })
        {
            var baseline=d.Decide(name,null,unit,3,Unit);
            var x=d.DecideExperimentalIdentity(name,null,unit,3,Unit);
            Check(baseline.Match is null && x.Match?.MaterialId==id &&
                SafeMaterialDictionary.IsIdentityOnly(x.Match?.Keyword) &&
                x.Code=="QUANTITY_REVIEW_REQUIRED","new research-only identity "+count);
        }
        foreach(var (name,spec,unit,qty) in new (string,string?,string?,decimal?)[]{
            ("3250 PSI 預拌混凝土澆灌人工",null,"m3",3),
            ("3250 PSI 預拌混凝土含澆灌 純工資",null,"m3",3),
            ("3250 PSI 預拌混凝土含澆灌 拆除運棄",null,"m3",3),
            ("3250 PSI 預拌混凝土含澆灌",null,"kg",3),
            ("3250 PSI 預拌混凝土含澆灌",null,"m3",0),
            ("3250 PSI 預拌混凝土含澆灌",null,"m3",null),
            ("3250 PSI 預拌混凝土含澆灌","其他規格","m3",3),
            ("3250 PSI 4200 PSI 預拌混凝土含澆灌",null,"m3",3),
            ("3250 PSI 輕質預拌混凝土含澆灌",null,"m3",3),
            ("3250 PSI 預拌混凝土供料及施工",null,"m3",3),
            ("SD490W 竹節鋼筋彎紮組立 D22",null,"kg",3),
            ("SD490W 竹節鋼筋及彎紮組立 D22 工資",null,"kg",3),
            ("SD490W 竹節鋼筋及彎紮組立 D22 續接器",null,"kg",3),
            ("SD490W SD420 竹節鋼筋及彎紮組立 D22",null,"kg",3),
            ("SD490W 竹節鋼筋及彎紮組立 D22 D25",null,"kg",3),
            ("SD490W 竹節鋼筋及彎紮組立 D22",null,null,3),
            ("SD490W 竹節鋼筋及彎紮組立 D22",null,"kg",-1),
            ("SD490W 竹節鋼筋及彎紮組立 D22 混凝土",null,"kg",3)
        })
            Check(d.DecideExperimentalIdentity(name,spec,unit,qty,Unit).Match is null,"reject unsafe/ambiguous research candidate "+count);
        const string sample="3250 PSI 預拌混凝土含澆灌";
        Check(new SafeMaterialDictionary([new("預拌混凝土",51,10,true)],catalog)
            .DecideExperimentalIdentity(sample,null,"m3",3,Unit).Code=="DICTIONARY_CONFLICT","conflicting dictionary rejected");
        Check(new SafeMaterialDictionary([], [catalog[1],catalog[1] with {MaterialId=53}])
            .DecideExperimentalIdentity(sample,null,"m3",3,Unit).Code=="DICTIONARY_CONFLICT","ambiguous catalog rejected");
        Check(new SafeMaterialDictionary([], [catalog[1] with {IsActive=false}])
            .DecideExperimentalIdentity(sample,null,"m3",3,Unit).Code=="MATERIAL_UNAVAILABLE","inactive material rejected");
        var old=d.Decide("3250 PSI 預拌混凝土",null,"m3",3,Unit);
        Check(old.Match is not null && old==d.DecideExperimentalIdentity("3250 PSI 預拌混凝土",null,"m3",3,Unit),"existing identity unchanged");
        Check(d.Decide(sample,null,"m3",3,Unit).Match is null,"production matcher still abstains");
        Console.WriteLine($"E01-R01 EXPERIMENTAL IDENTITY CONTRACT PASS: {count} checks; synthetic fixtures, not real accuracy");
        var previousCount=count;
        // Invented work-location and nominal label examples; no company rows.
        foreach(var (name,unit,id) in new[]{
            ("擋土柱 3450 PSI 預拌混凝土含澆置","m3",52),
            ("4650 PSI 預拌混凝土及壓送搗築,3F柱牆(含)以上~RF","m3",52),
            ("3850 PSI 預拌混凝土及壓送搗築,-2F版(不含)以上","m3",52),
            ("SD490W 竹節鋼筋及彎紮組立(FY=4900KG/CM2)","kg",51),
            ("景觀結構-SD490 鋼筋及綁紮 D17","t",51),
            ("3250 PSI 預拌混凝土澆置及搗實","m3",52),
            ("SD490 高拉力鋼筋 #7以上","kg",51),
            ("回填 3750 PSI 混凝土","m3",52)
        })
        {
            var prior=d.DecideExperimentalIdentity(name,null,unit,3,Unit);
            var next=d.DecideExperimentalIdentityV2(name,null,unit,3,Unit);
            Check(prior.Match is null && next.Match?.MaterialId==id &&
                SafeMaterialDictionary.IsIdentityOnly(next.Match?.Keyword) &&
                next.Code=="QUANTITY_REVIEW_REQUIRED" && d.Decide(name,null,unit,3,Unit).Match is null,
                "R02 new identity only "+count);
        }
        foreach(var (name,spec,unit,qty) in new (string,string?,string?,decimal?)[]{
            ("SD490W 竹節鋼筋及彎紮組立(FY=4200KG/CM2)",null,"kg",3),
            ("SD490W 竹節鋼筋及彎紮組立(FY=4900KG/CM2)(FY=4900KG/CM2)",null,"kg",3),
            ("SD490W SD420 竹節鋼筋及彎紮組立(FY=4900KG/CM2)",null,"kg",3),
            ("SD490W 竹節鋼筋彎紮組立(FY=4900KG/CM2)",null,"kg",3),
            ("景觀結構-SD490 鋼筋及綁紮 D17 工資",null,"kg",3),
            ("回填 3750 PSI 混凝土 拆除",null,"m3",3),
            ("回填 3750 PSI 混凝土或砂",null,"m3",3),
            ("回填 3750 PSI 混凝土 4500 PSI",null,"m3",3),
            ("回填 3750 PSI 混凝土",null,"kg",3),
            ("回填 3750 PSI 混凝土",null,"m3",0),
            ("回填 3750 PSI 混凝土","不同規格","m3",3),
            ("未知用途 3750 PSI 混凝土",null,"m3",3),
            ("3850 PSI 預拌混凝土及壓送搗築,3F版(不含材料)",null,"m3",3),
            ("3850 PSI 預拌混凝土及壓送搗築,3F版(含)以上 工資",null,"m3",3),
            ("景觀結構-SD490 鋼筋及綁紮 D17 D20",null,"kg",3),
            ("景觀結構-SD490 鋼筋供料及施工 D17",null,"kg",3)
        })
            Check(d.DecideExperimentalIdentityV2(name,spec,unit,qty,Unit).Match is null,"R02 abstain "+count);
        var priorExample=d.DecideExperimentalIdentity(sample,null,"m3",3,Unit);
        Check(priorExample.Match is not null && priorExample==d.DecideExperimentalIdentityV2(sample,null,"m3",3,Unit),
            "R01 decision preserved");
        const string locationExample="擋土柱 3450 PSI 預拌混凝土含澆置";
        Check(new SafeMaterialDictionary([new("預拌混凝土",51,10,true)],catalog)
            .DecideExperimentalIdentityV2(locationExample,null,"m3",3,Unit).Code=="DICTIONARY_CONFLICT",
            "R02 dictionary conflict");
        Check(new SafeMaterialDictionary([], [catalog[1],catalog[1] with {MaterialId=53}])
            .DecideExperimentalIdentityV2(locationExample,null,"m3",3,Unit).Code=="DICTIONARY_CONFLICT",
            "R02 catalog conflict");
        Check(new SafeMaterialDictionary([], [catalog[1] with {IsActive=false}])
            .DecideExperimentalIdentityV2(locationExample,null,"m3",3,Unit).Code=="MATERIAL_UNAVAILABLE",
            "R02 inactive material");
        Console.WriteLine($"E01-R02 EXPERIMENTAL IDENTITY CONTRACT PASS: {count-previousCount} new checks; synthetic fixtures, not real accuracy");
        var d112Start=count;
        bool LocationUnit(string? unit,int id)=>(unit,id) is ("kg" or "噸",10) or ("m3" or "立方公尺",11);
        string[] locations=["基礎底版","1F柱牆","1F梁版","2F柱牆","2F梁版","3F柱牆","3F梁版","4F柱牆","4F梁版","屋頂女兒牆"];
        for(int i=0;i<locations.Length;i++)
        {
            string loc=locations[i];
            foreach(var (name,spec,unit,id) in new[]{
                ("竹節鋼筋材料 "+loc,"SD420 D19/D22",i%2==0?"kg":"噸",51),
                ("預拌混凝土 "+loc,"3500psi",i%2==0?"m3":"立方公尺",52)})
            {
                var before=d.Decide(name,spec,unit,3,LocationUnit);
                var evidence=d.ReviewSeparatedCoreLocation(name,spec,unit,3,LocationUnit);
                Check(before.Match is null && evidence?.MaterialId==id &&
                    evidence.Scope=="MATERIAL_SCOPE_UNCONFIRMED" &&
                    before==d.Decide(name,spec,unit,3,LocationUnit),"D112 positive identity only "+count);
            }
            Check(d.ReviewSeparatedCoreLocation("鋼筋綁紮工資 "+loc,"不含材料","kg",3,LocationUnit) is null,"D112 labor rebar "+i);
            Check(d.ReviewSeparatedCoreLocation("混凝土澆置人工 "+loc,"不含材料","m3",3,LocationUnit) is null,"D112 labor concrete "+i);
            Check(d.ReviewSeparatedCoreLocation("鋼筋續接器 "+loc,"D22","kg",3,LocationUnit) is null,"D112 coupler "+i);
        }
        foreach(var (name,spec,unit,qty) in new (string,string?,string?,decimal?)[]{
            ("竹節鋼筋材料 1F柱牆","SD420 SD490 D19","kg",3),
            ("竹節鋼筋材料 1F柱牆","SD420 D19/D22","m3",3),
            ("竹節鋼筋材料 1F柱牆","SD420 D19/D22","kg",0),
            ("竹節鋼筋材料 1F柱牆","SD420 D19/D22",null,3),
            ("竹節鋼筋材料 1F柱牆","SD420 D19/D22 不含材料","kg",3),
            ("竹節鋼筋材料 型號4F","SD420 D19/D22","kg",3),
            ("預拌混凝土 1F柱牆","3500psi 4500psi","m3",3),
            ("預拌混凝土 1F柱牆",null,"m3",3),
            ("預拌混凝土供料施工 1F柱牆","3500psi","m3",3),
            ("預拌混凝土 1F柱牆","3500psi","kg",3),
            ("墊層混凝土 基礎底版","140kgf/cm2","m3",3),
            ("普通模板 1F柱牆","木模板","m2",3)})
            Check(d.ReviewSeparatedCoreLocation(name,spec,unit,qty,LocationUnit) is null,"D112 reject "+count);
        const string d112Name="預拌混凝土 1F柱牆";
        Check(new SafeMaterialDictionary([new("預拌混凝土",51,10,true)],catalog)
            .ReviewSeparatedCoreLocation(d112Name,"3500psi","m3",3,LocationUnit) is null,"D112 dictionary conflict");
        Check(new SafeMaterialDictionary([], [catalog[1],catalog[1] with {MaterialId=53}])
            .ReviewSeparatedCoreLocation(d112Name,"3500psi","m3",3,LocationUnit) is null,"D112 catalog ambiguity");
        Check(new SafeMaterialDictionary([], [catalog[1] with {IsActive=false}])
            .ReviewSeparatedCoreLocation(d112Name,"3500psi","m3",3,LocationUnit) is null,"D112 inactive catalog");
        Console.WriteLine($"D112 SEPARATED LOCATION CONTRACT PASS: {count-d112Start} checks; identity only, not automatic mapping or accuracy");
        var d122Start=count;
        foreach(var (name,unit,id) in new[]{
            ("3250 PSI 預拌混凝土及壓送搗築(梁下回填)","m3",52),
            ("3750 PSI 預拌混凝土含澆置(浴室地坪加築)","m3",52),
            ("SD490高拉力鋼筋及綁紮-#4~#6 (閉合箍)","kg",51),
            ("7CMTH 2750 PSI 混凝土","m3",52),
            ("8 CM TH 2250 PSI 混凝土","m3",52)})
        {
            var before=d.Decide(name,null,unit,3,LocationUnit);
            var e=d.ReviewBoundedCoreAnnotation(name,null,unit,3,LocationUnit);
            Check(before.Match is null && e?.MaterialId==id && before==d.Decide(name,null,unit,3,LocationUnit),"D122 review only "+count);
        }
        foreach(var (name,spec,unit,qty) in new (string,string?,string?,decimal?)[]{
            ("3250 PSI 預拌混凝土及壓送搗築(梁下回填) 純工資",null,"m3",3),
            ("3250 PSI 預拌混凝土及壓送搗築(梁下回填)",null,"kg",3),
            ("3250 PSI 預拌混凝土及壓送搗築(梁下回填)",null,"m3",0),
            ("3250 PSI 預拌混凝土及壓送搗築(未知位置)",null,"m3",3),
            ("3250 PSI 4500 PSI 預拌混凝土及壓送搗築(梁下回填)",null,"m3",3),
            ("3250 PSI 預拌混凝土及壓送搗築(梁下回填)","不同規格","m3",3),
            ("SD490高拉力鋼筋及綁紮-#4~#6 (閉合箍) 續接器",null,"kg",3),
            ("SD490 SD420高拉力鋼筋及綁紮-#4~#6 (閉合箍)",null,"kg",3),
            ("SD490高拉力鋼筋及綁紮-#4~#6 (閉合箍)",null,"m3",3),
            ("7CMTH 2750 PSI 混凝土或砂",null,"m3",3)})
            Check(d.ReviewBoundedCoreAnnotation(name,spec,unit,qty,LocationUnit) is null,"D122 abstain "+count);
        const string annotation="3250 PSI 預拌混凝土及壓送搗築(梁下回填)";
        Check(new SafeMaterialDictionary([new("預拌混凝土",51,10,true)],catalog)
            .ReviewBoundedCoreAnnotation(annotation,null,"m3",3,LocationUnit) is null,"D122 conflict");
        Check(new SafeMaterialDictionary([], [catalog[1],catalog[1] with {MaterialId=53}])
            .ReviewBoundedCoreAnnotation(annotation,null,"m3",3,LocationUnit) is null,"D122 ambiguity");
        Check(new SafeMaterialDictionary([], [catalog[1] with {IsActive=false}])
            .ReviewBoundedCoreAnnotation(annotation,null,"m3",3,LocationUnit) is null,"D122 inactive");
        Console.WriteLine($"D122 ANNOTATION REVIEW CONTRACT PASS: {count-d122Start} checks");
        var d125Start=count;
        foreach(var (name,spec,unit,id) in new (string,string?,string,int)[]{
            ("3250 PSI 預拌混凝土含澆灌",null,"m3",52),
            ("回填 3750 PSI 混凝土",null,"m3",52),
            ("預拌混凝土 1F柱牆","3500psi","m3",52),
            ("竹節鋼筋材料 1F柱牆","SD420 D19/D22","kg",51),
            ("7CMTH 2750 PSI 混凝土",null,"m3",52)})
        {
            var before=d.Decide(name,spec,unit,3,LocationUnit);
            var e=d.ReviewPendingCoreIdentity(true,false,"Pending",null,
                before.Code,name,spec,unit,3,LocationUnit);
            Check(before.Match is null && e?.MaterialId==id &&
                before==d.Decide(name,spec,unit,3,LocationUnit),"D125 pending evidence "+count);
        }
        foreach(var (draft,ignored,status,material,code) in new (bool,bool,string,int?,string?)[]{
            (false,false,"Pending",null,"MAPPING_CONTEXT_REQUIRED"),
            (true,true,"Pending",null,"MAPPING_CONTEXT_REQUIRED"),
            (true,false,"Auto",null,"MAPPING_CONTEXT_REQUIRED"),
            (true,false,"Manual",null,"MAPPING_CONTEXT_REQUIRED"),
            (true,false,"Pending",52,"MAPPING_CONTEXT_REQUIRED"),
            (true,false,"Pending",null,"DICTIONARY_CONFLICT"),
            (true,false,"Pending",null,"MAPPING_UNIT_MISMATCH"),
            (true,false,"Pending",null,"COMPOSITE_QUANTITY_EXCLUDED"),
            (true,false,"Pending",null,null)})
            Check(d.ReviewPendingCoreIdentity(draft,ignored,status,material,code,
                annotation,null,"m3",3,LocationUnit) is null,"D125 state gate "+count);
        Check(d.ReviewPendingCoreIdentity(true,false,"Pending",null,"MAPPING_CONTEXT_REQUIRED",
            annotation,null,"kg",3,LocationUnit) is null,"D125 physical unit");
        Check(d.ReviewPendingCoreIdentity(true,false,"Pending",null,"MAPPING_CONTEXT_REQUIRED",
            annotation+" 純工資",null,"m3",3,LocationUnit) is null,"D125 labor veto");
        Check(new SafeMaterialDictionary([new("預拌混凝土",51,10,true)],catalog)
            .ReviewPendingCoreIdentity(true,false,"Pending",null,"MAPPING_CONTEXT_REQUIRED",
            annotation,null,"m3",3,LocationUnit) is null,"D125 conflict");
        Console.WriteLine($"D125 DISPLAY ONLY CONTRACT PASS: {count-d125Start} checks");



    }
}
