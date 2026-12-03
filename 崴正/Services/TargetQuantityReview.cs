using System.Text.Json.Nodes;
using 崴正.Models;

namespace 崴正.Services;

// Explicit target-only material scope decision; never modifies source quantity or price.
// Persist in the existing source evidence JSON as a separate server-generated field.
public static class TargetQuantityReview
{
    public static string[] Options(TenderImportRowDto row)
    {
        var options = new List<string>{"Exclude"};
        string auto = TenderImportInspectionService.ClassifyQuantityCandidate(row.ItemName,row.Spec);
        string text = (row.ItemName+" "+row.Spec).Replace(" ","");
        if (auto == "Excluded" || new[]{"模板","模版","系統模","清水模"}.Any(text.Contains) || row.Qty is null or <=0)
            return options.ToArray();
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
