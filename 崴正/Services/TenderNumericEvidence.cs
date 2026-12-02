using ClosedXML.Excel;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace 崴正.Services
{
    // Snapshot of selected source cells; current editable fields may later differ.
    internal static class TenderNumericEvidence
    {
        internal sealed record Cell(string? Address, string Kind, decimal? Value,
            string? Formula, string? Format, string? ObservedText);
        public static bool HasInput(IXLWorksheet ws,int row,int index)
        {
            if(index<0)return false;
            var c=ws.Cell(row,index+1);
            return c.HasFormula || !c.Value.IsBlank;
        }
        public static Cell Read(IXLWorksheet ws,int row,int index,IReadOnlyList<string> texts)
        {
            if(index<0)return new(null,"MissingColumn",null,null,null,null);
            var c=ws.Cell(row,index+1);
            bool formula=c.HasFormula;
            var v=formula?c.CachedValue:c.Value;
            string? f=formula?c.FormulaA1:null;
            string address=c.Address.ToString();
            string? fmt=c.Style.NumberFormat.Format;
            string text=texts[index];
            Cell Result(string kind,decimal? value)=>new(address,kind,value,f,fmt,text);
            InvalidDataException Invalid()=>new($"工作表「{ws.Name}」{address} 量價欄非有效數字或公式缺少數值結果，請核對原始標單並重新儲存。");
            if(v.IsBlank && !formula)return Result("Blank",null);
            if(v.IsNumber)
            {
                try{return Result(formula?"FormulaCachedNumber":"Number",(decimal)v.GetNumber());}
                catch(OverflowException){throw Invalid();}
            }
            if(!formula && v.IsText)
            {
                var s=v.GetText().Trim();
                if(s.Length==0)return Result("Blank",null);
                if(Regex.IsMatch(s,@"^[+-]?(?:\d+|\d{1,3}(?:,\d{3})+)(?:\.\d+)?(?:[eE][+-]?\d+)?$") &&
                   decimal.TryParse(s,NumberStyles.Number|NumberStyles.AllowExponent,CultureInfo.InvariantCulture,out var n))
                    return Result("NumericText",n);
            }
            throw Invalid();
        }
        public static string Serialize(Cell quantity,Cell unitPrice,Cell amount) =>
            JsonSerializer.Serialize(new { Version=1, Source="WorkbookCells", Quantity=quantity, UnitPrice=unitPrice, Amount=amount });
        public static string MarkConverted(string? json,string extension)
        {
            using var doc=JsonDocument.Parse(json!);
            var r=doc.RootElement;
            return JsonSerializer.Serialize(new { Version=1, Source="ConvertedValuesOnly", Extension=extension,
                Quantity=r.GetProperty("Quantity"), UnitPrice=r.GetProperty("UnitPrice"), Amount=r.GetProperty("Amount") });
        }
    }
}
