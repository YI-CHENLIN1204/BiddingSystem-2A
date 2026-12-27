using System.Text.Json.Nodes;
using 崴正.Models;

namespace 崴正.Services;

// Shared material scope decision; never modifies source quantity or price.
// Persist in the existing source evidence JSON as a separate server-generated field.
public static class TargetQuantityReview
{
    public static string[] Options(TenderImportRowDto row)
    {
        var options = new List<string>{"Exclude"};
        string auto = TenderImportInspectionService.ClassifyQuantityCandidate(row.ItemName,row.Spec);
        string text = (row.ItemName+" "+row.Spec).Replace(" ","");
        if (Blocked(row.ItemName,row.Spec,row.ExplicitNote,row.Unit,row.Qty) || (auto == "Excluded" && !Bundle(row.ItemName,row.Spec,row.ExplicitNote,row.Unit,row.Qty)) || new[]{"模板","模版","系統模","清水模"}.Any(text.Contains) || row.Qty is null or <=0)
            return options.ToArray();
        if (auto == "Excluded") auto = Family(row.ItemName,row.Spec) ?? "Excluded";
        string unit = (row.Unit ?? "").Trim().Replace(" ","").Replace("　","").ToUpperInvariant();
        if ((auto is "Rebar" or "Other") && unit is ("KG" or "公斤" or "千克" or "T" or "TON" or "MT" or "噸" or "公噸"))
            options.Add("Rebar");
        if ((auto is "Concrete" or "Other") && unit is ("M3" or "M³" or "M^3" or "立方公尺" or "立方米" or "㎥" or "CBM"))
            options.Add("Concrete");
        return options.ToArray();
    }

    public static bool IsAllowed(TenderImportRowDto row,string choice) =>
        TwoAScopePolicy.IsQuantityEstimableMajorCategory(TenderRowClassification.Effective(row)) &&
        Options(row).Contains(choice,StringComparer.Ordinal);

    private static string? Family(string? name,string? spec)
    {
        string t=(name+" "+spec).ToUpperInvariant();
        bool rebar=t.Contains("鋼筋")||t.Contains("SD420")||t.Contains("SD280");
        bool concrete=t.Contains("混凝土")||t.Contains("預拌");
        return rebar==concrete?null:rebar?"Rebar":"Concrete";
    }
    private static bool Blocked(string? name,string? spec,string? note,string? unit,decimal? qty)
    {
        var charge=TenderChargeEvidence.Classify(name,spec,note,unit,qty);
        return TwoAScopePolicy.IsExplicitNonMaterialCharge(name)||charge.Charge=="labor"||charge.Reason=="other_charge";
    }
    private static bool Bundle(string? name,string? spec,string? note,string? unit,decimal? qty) =>
        !Blocked(name,spec,note,unit,qty) && TenderChargeEvidence.Classify(name,spec,note,unit,qty).Charge=="bundle";
    public static string? WithNote(string? evidence,string? note)
    {
        var json=string.IsNullOrWhiteSpace(evidence)?new JsonObject():JsonNode.Parse(evidence)!.AsObject();
        json["ExplicitNote"]=note??"";
        return json.ToJsonString();
    }
    public static string? Note(string? evidence)
    {
        try { return string.IsNullOrWhiteSpace(evidence)?null:JsonNode.Parse(evidence)?["ExplicitNote"]?.GetValue<string>(); }
        catch(System.Text.Json.JsonException){return null;}
        catch(InvalidOperationException){return null;}
    }
    public static string? Clear(string? evidence)
    {
        if(string.IsNullOrWhiteSpace(evidence))return evidence;
        var json=JsonNode.Parse(evidence)!.AsObject();
        json.Remove("TargetQuantityDecision");
        return json.ToJsonString();
    }
    public static string? Effective(string? name,string? spec,string? unit,decimal? qty,string? evidence)
    {
        var explicitChoice=Read(evidence);
        if(explicitChoice=="Exclude") return explicitChoice;
        var note=Note(evidence);
        if(note==null) return explicitChoice; // legacy snapshots
        if(Blocked(name,spec,note,unit,qty))return "Exclude";
        if(explicitChoice!=null)return Bundle(name,spec,note,unit,qty) && Family(name,spec)==explicitChoice ? "Reviewed"+explicitChoice : explicitChoice;
        if(Bundle(name,spec,note,unit,qty)||TwoAScopePolicy.IsExplicitSupplyAndInstall(name,spec))return "Pending";
        return null;
    }
    public static bool HistoryBundle(FinalBidItem row) => Note(row.SourceEvidenceJson)!=null &&
        Bundle(row.ItemName,row.Spec,Note(row.SourceEvidenceJson),row.Unit,row.Qty);
    public static string? HistoryChoice(FinalBidItem row,string materialName) =>
        materialName=="鋼筋"?"Rebar":materialName=="混凝土"?"Concrete":null;
    public static bool CanConfirmBundle(FinalBidItem row,string materialName)
    {
        var choice=HistoryChoice(row,materialName);
        var dto=new TenderImportRowDto{ItemName=row.ItemName??"",Spec=row.Spec??"",ExplicitNote=Note(row.SourceEvidenceJson)??"",Unit=row.Unit??"",Qty=row.Qty};
        return HistoryBundle(row)&&choice!=null&&Family(row.ItemName,row.Spec)==choice&&Options(dto).Contains(choice)&&
            TwoAScopePolicy.IsQuantityEstimableMajorCategory(TwoAScopePolicy.ResolveEffectiveMajorCategory(row.MajorCategoryOverride,row.Category1,row.Category2,row.Category3));
    }
    public static bool HistoryPending(FinalBidItem row) => Note(row.SourceEvidenceJson)!=null &&
        Effective(row.ItemName,row.Spec,row.Unit,row.Qty,row.SourceEvidenceJson)=="Pending";
    public static bool HistoryExcluded(FinalBidItem row)
    {
        string? note=Note(row.SourceEvidenceJson);
        if(Read(row.SourceEvidenceJson)=="Exclude")return true;
        if(note==null)return TwoAScopePolicy.ExcludesMaterialQuantity(row.ItemName,row.Spec);
        var effective=Effective(row.ItemName,row.Spec,row.Unit,row.Qty,row.SourceEvidenceJson);
        if(effective is "Exclude" or "Pending")return true;
        if(TwoAScopePolicy.ExcludesMaterialQuantity(row.ItemName,row.Spec)||HistoryBundle(row))
            return !(HistoryBundle(row)&&(effective is "ReviewedRebar" or "ReviewedConcrete"));
        return false;
    }

    public static string? Save(string? evidence,string? choice)
    {
        if(choice==null)return evidence;
        var json=string.IsNullOrWhiteSpace(evidence)?new JsonObject():JsonNode.Parse(evidence)!.AsObject();
        json["TargetQuantityDecision"]=choice;
        return json.ToJsonString();
    }

    public static string? Read(string? evidence)
    {
        if(string.IsNullOrWhiteSpace(evidence))return null;
        try {
            var value=JsonNode.Parse(evidence)?["TargetQuantityDecision"]?.GetValue<string>();
            return value is "Rebar" or "Concrete" or "Exclude"?value:null;
        }catch(System.Text.Json.JsonException){return null;}
        catch(InvalidOperationException){return null;}
    }
}
