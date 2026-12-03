using System.Text.Json;
namespace 崴正.Services;

public sealed class TenderColumnSelection
{
    public string SheetName { get; set; } = "";
    public int HeaderRow { get; set; }
    public int NameColumn { get; set; }
    public int UnitColumn { get; set; }
    public int QuantityColumn { get; set; }
    public int PriceColumn { get; set; }
    public int AmountColumn { get; set; }
    public int CodeColumn { get; set; }
    public int SpecColumn { get; set; }
    public int MajorColumn { get; set; }
    public int NoteColumn { get; set; }
    // A sheet entry may carry only reviewed row classifications (HeaderRow=0).
    public List<TenderRowClassification>? RowClassifications { get; set; }

    public static List<TenderColumnSelection>? Read(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null :
        JsonSerializer.Deserialize<List<TenderColumnSelection>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

    public void Validate(int rows, int columns)
    {
        int[] indices = [NameColumn, UnitColumn, QuantityColumn, PriceColumn, AmountColumn, CodeColumn, SpecColumn, MajorColumn, NoteColumn];
        if (HeaderRow == 0 && indices.All(i => i == 0)) return;
        if (HeaderRow < 1 || HeaderRow >= rows || NameColumn < 1 || UnitColumn < 1 || QuantityColumn < 1 ||
            indices.Any(i => i < 0 || i > columns) || indices.Where(i => i > 0).Distinct().Count() != indices.Count(i => i > 0))
            throw new InvalidDataException("人工欄位指定超出工作表範圍、必要欄位缺漏或欄位重複。");
    }
}
