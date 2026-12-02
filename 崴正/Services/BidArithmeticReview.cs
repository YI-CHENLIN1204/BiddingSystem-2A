using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using 崴正.Models;

namespace 崴正.Services;

public static class BidArithmeticReview
{
    private static BidArithmeticReviewDto Skip(string reason)=>new("NotEvaluated",reason);
    // A local arithmetic check, not evidence of correct quantity, market price or fraud.
    public static BidArithmeticReviewDto Evaluate(string? evidence,int? row,string? unit,decimal? quantity,decimal? rate,decimal? amount)
    {
        if(string.IsNullOrWhiteSpace(evidence))return Skip("MissingEvidence");
        if(!row.HasValue||row<=0||string.IsNullOrWhiteSpace(unit)||unit.Trim() is "式" or "總價" or "LS" or "L.S.")return Skip("UnconfirmedScope");
        try
        {
            using var doc=JsonDocument.Parse(evidence);
            var root=doc.RootElement;
            if(root.GetProperty("Version").GetInt32()!=1||root.GetProperty("Source").GetString()!="WorkbookCells")return Skip("UnsupportedSource");
            var q=root.GetProperty("Quantity");var p=root.GetProperty("UnitPrice");var a=root.GetProperty("Amount");
            decimal? Val(JsonElement e)=>e.GetProperty("Value").ValueKind==JsonValueKind.Null?null:e.GetProperty("Value").GetDecimal();
            string? Kind(JsonElement e)=>e.GetProperty("Kind").GetString();
            string Addr(JsonElement e)=>(e.GetProperty("Address").GetString()??"").Replace("$","").ToUpperInvariant();
            if(Val(q)!=quantity||Val(p)!=rate||Val(a)!=amount)return Skip("ValuesChangedSinceImport");
            if(quantity is null or <=0||rate is null or <=0||amount is null or <0)return Skip("UnconfirmedScope");
            if(Kind(q)!="Number"||Kind(p)!="Number"||Kind(a)!="FormulaCachedNumber")return Skip("UnconfirmedFormula");
            if(q.GetProperty("Formula").ValueKind!=JsonValueKind.Null||p.GetProperty("Formula").ValueKind!=JsonValueKind.Null)return Skip("UnconfirmedFormula");
            string qa=Addr(q),pa=Addr(p),aa=Addr(a);
            bool SameRow(string s)=>Regex.IsMatch(s,@"^[A-Z]{1,3}[1-9][0-9]{0,6}$")&&s.TrimStart("ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray())==row.Value.ToString(CultureInfo.InvariantCulture);
            if(!SameRow(qa)||!SameRow(pa)||!SameRow(aa)||new[]{qa,pa,aa}.Distinct().Count()!=3)return Skip("UnconfirmedAddress");
            // Reject any syntax beyond direct same-row multiplication and explicit ROUND.
            string f=(a.GetProperty("Formula").GetString()??"").Replace("$","").Replace(" ","").ToUpperInvariant().TrimStart('=');
            var match=Regex.Match(f,@"^ROUND\(([^(),]+),([0-8])\)$");
            string expr=match.Success?match.Groups[1].Value:f;
            if(expr!=qa+"*"+pa&&expr!=pa+"*"+qa)return Skip("UnconfirmedFormula");
            decimal expected=quantity.Value*rate.Value;
            if(expected>1000000000000m)return Skip("UnsupportedMagnitude");
            if(match.Success){
                int digits=int.Parse(match.Groups[2].Value,CultureInfo.InvariantCulture);
                // Guard against binary Excel rounding ambiguity immediately around a midpoint.
                decimal scale=1m;for(int i=0;i<digits;i++)scale*=10;
                decimal scaled=expected*scale;
                decimal fraction=scaled-decimal.Truncate(scaled);
                decimal near= Math.Abs(fraction-.5m);
                if(near>0 && near<=Math.Max(.00000001m,Math.Abs(scaled)*.000000000001m))return Skip("RoundingBoundaryUncertain");
                expected=Math.Round(expected,digits,MidpointRounding.AwayFromZero);
            }
            decimal difference=amount.Value-expected;
            decimal tolerance=Math.Max(.00000001m,Math.Abs(expected)*.000000000001m);
            return Math.Abs(difference)<=tolerance
                ?new("Consistent","LocalFormulaMatches",expected,difference)
                :new("NeedsReview","LocalFormulaMismatch",expected,difference);
        }
        catch(Exception ex) when(ex is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException or ArgumentException)
        {return Skip("InvalidEvidence");}
    }
}
