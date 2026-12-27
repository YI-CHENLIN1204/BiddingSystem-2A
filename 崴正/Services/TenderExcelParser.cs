using ClosedXML.Excel;
using System.Text.RegularExpressions;
using ExcelDataReader;
using 崴正.Models;
using System;
using System.Globalization;
using System.Text;

namespace 崴正.Services
{
    public class TenderExcelParser
    {
        public List<TenderImportRowDto> Parse(Stream excelStream, string fileName, IReadOnlyCollection<string>? includedSheetNames = null, long? maxScanCells = null, IReadOnlyCollection<TenderColumnSelection>? columnSelections = null, bool applyRowClassifications = true, bool allowUnresolvedDetailReview = false)
        {
            string extension =
                    Path.GetExtension(fileName)
                        .ToLowerInvariant();

                if (
                    extension == ".xls" ||
                    extension == ".xlsb" ||
                    extension == ".csv"
                )
                {
                    using var convertedStream =
                        ConvertToXlsx(
                            excelStream,
                            extension
                        );

                    var convertedFileName =
                        Path.ChangeExtension(
                            fileName,
                            ".xlsx"
                        );

                    var rows =
                        Parse(
                            convertedStream,
                            convertedFileName,
                            includedSheetNames, maxScanCells, columnSelections, false
                        );

                    // 保留使用者真正上傳的原始檔名
                    foreach (var row in rows)
                    {
                        row.SourceFileName =
                            fileName;
                        row.SourceEvidenceJson = TenderNumericEvidence.MarkConverted(row.SourceEvidenceJson, extension);
                    }

                    if (applyRowClassifications) ResolveDetailReview(rows, columnSelections, allowUnresolvedDetailReview);
                    return rows;
                }

                if (
                    extension != ".xlsx" &&
                    extension != ".xls" &&
                    extension != ".xlsm"&&
                    extension != ".xlsb"&&
                    extension != ".csv"
                )
                {
                    throw new InvalidDataException(
                        "不支援此檔案格式，請使用 .xlsx、.xls、.xlsm、.xlsb 或 .csv"
                    );
                }
            var result = new List<TenderImportRowDto>();

            using var workbook = new XLWorkbook(excelStream);

            var worksheetNames = workbook.Worksheets.Select(x => x.Name).ToList();
            if (includedSheetNames == null && worksheetNames.Count > 1)
                throw new InvalidDataException("此檔案包含多個工作表，請先預覽並明確選擇要匯入的工作表。");
            if (includedSheetNames != null &&
                (includedSheetNames.Count == 0 ||
                 includedSheetNames.Any(x => !worksheetNames.Contains(x, StringComparer.OrdinalIgnoreCase))))
                throw new InvalidDataException("工作表選擇無效，請重新預覽並至少選擇一張有效的工作表。");

            if (columnSelections != null && (columnSelections.Any(x => x == null || string.IsNullOrWhiteSpace(x.SheetName) ||
                !worksheetNames.Contains(x.SheetName, StringComparer.OrdinalIgnoreCase) ||
                (includedSheetNames != null && !includedSheetNames.Contains(x.SheetName, StringComparer.OrdinalIgnoreCase))) ||
                columnSelections.Select(x => x.SheetName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != columnSelections.Count))
                throw new InvalidDataException("人工欄位設定必須對應唯一已選取的工作表。");

            long scannedCells = 0;
            foreach (var ws in workbook.Worksheets)
            {
                if (includedSheetNames != null &&
                    !includedSheetNames.Contains(ws.Name, StringComparer.OrdinalIgnoreCase))
                    continue;

                
                // 使用者明確選擇的工作表依欄位及明細內容解析，不依名稱排除。
                string currentCategory1 = "";
                string currentCategory2 = "";
                string currentCategory3 = "";

                int lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
                int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;

                scannedCells += (long)lastRow * lastCol;
                if (maxScanCells.HasValue && scannedCells > maxScanCells.Value)
                    throw new InvalidDataException("工作表超出候選預覽掃描上限");

                // 用來記錄欄位位置
                int itemCodeCol = 0;   // 項次 / 項目
                int itemNameCol = 1;   // 名稱與說明 / 項目名稱
                int specCol = 2;       // 規格 / 工料編號
                int unitCol = 3;       // 單位
                int qtyCol = -1;       // 數量
                int priceCol = -1;     // 單價
                int amountCol = -1;    // 複價 / 金額
                int explicitMajorCategoryCol = -1; // 來源表中的逐列工程大項/工種分類
                int noteCol = -1;
                var selection = columnSelections?.SingleOrDefault(x => string.Equals(x.SheetName, ws.Name, StringComparison.OrdinalIgnoreCase));
                selection?.Validate(lastRow, lastCol);
                var manual = selection?.HeaderRow > 0 ? selection : null;
                bool headerDetected = false;
                var quantityColumns = new List<int>();
                var priceColumns = new List<int>();
                var amountColumns = new List<int>();

                for (int row = 1; row <= lastRow; row++)
                {
                    var values = new List<string>();

                    for (int col = 1; col <= lastCol; col++)
                    {
                        var cell = ws.Cell(row, col);
                        // Never evaluate source formulas during header/row discovery.
                        string text = (cell.HasFormula ? cell.CachedValue.ToString() : cell.GetFormattedString()).Trim();
                        values.Add(text);
                    }

                    if (values.All(string.IsNullOrWhiteSpace))
                    {
                    
                        continue;
                    }


                    // 如果這列是表頭，就辨識欄位位置
                    if (manual != null && row < manual.HeaderRow) continue;
                    if (manual != null && row == manual.HeaderRow)
                    {
                        headerDetected = true;
                        itemCodeCol = manual.CodeColumn - 1; itemNameCol = manual.NameColumn - 1;
                        specCol = manual.SpecColumn - 1; unitCol = manual.UnitColumn - 1;
                        qtyCol = manual.QuantityColumn - 1; priceCol = manual.PriceColumn - 1; amountCol = manual.AmountColumn - 1;
                        explicitMajorCategoryCol = manual.MajorColumn - 1; noteCol = manual.NoteColumn - 1;
                        continue;
                    }
                    if (IsHeaderRow(values))
                    {
                        if (manual != null) continue;
                    }
                    if (manual == null && IsHeaderRow(values))
                    {
                        headerDetected = true;
                   

                        explicitMajorCategoryCol = values.FindIndex(v =>
                            NormalizeText(v) is "工種分類" or "工程大項" or "大項分類");

                        noteCol = values.FindIndex(v => NormalizeText(v) is "備註" or "備考");
                        DetectColumns(
                            values,
                            ref itemCodeCol,
                            ref itemNameCol,
                            ref specCol,
                            ref unitCol,
                            ref qtyCol,
                            ref priceCol,
                            ref amountCol
                        );

                        quantityColumns = Enumerable.Range(0, values.Count).Where(i => IsQuantityHeader(NormalizeText(values[i]))).ToList();
                        priceColumns = Enumerable.Range(0, values.Count).Where(i => IsUnitPriceHeader(NormalizeText(values[i]))).ToList();
                        amountColumns = Enumerable.Range(0, values.Count).Where(i => IsAmountHeader(NormalizeText(values[i]))).ToList();
                        continue;
                    }

                    string col1 = GetCell(values, itemCodeCol);
                    string col2 = GetCell(values, itemNameCol);

                    // A declared remark may mention totals or a supplier. Preserve the
                    // original values for numeric evidence, ExplicitNote and Note.
                    var structuralValues = values;
                    if (noteCol >= 0 && noteCol < values.Count && noteCol != itemNameCol &&
                        noteCol != itemCodeCol && noteCol != specCol && noteCol != unitCol)
                    {
                        structuralValues = new List<string>(values);
                        structuralValues[noteCol] = "";
                    }
                    string normalizedRowText = NormalizeText(string.Join("", structuralValues));
                    // Metadata and unambiguous summaries retain the existing filter.
                    if (normalizedRowText.Contains("股份有限公司") ||
                        normalizedRowText.Contains("工程名稱") ||
                        normalizedRowText.Contains("總表"))
                        continue;

                    bool summaryWord = HasTotalWord(normalizedRowText);
                    string nameSpec = NormalizeText(col2 + "|" + GetCell(values, specCol));
                    string reviewUnit = NormalizeText(GetCell(values, unitCol)).ToUpperInvariant();
                    // A named material row with a physical unit and quantity input may
                    // be a priced detail OR a subtotal. Keep for explicit review only.
                    bool detailReview = summaryWord && headerDetected &&
                        !string.IsNullOrWhiteSpace(col2) && HasTotalWord(nameSpec) &&
                        (nameSpec.Contains("鋼筋") || nameSpec.Contains("混凝土") || nameSpec.Contains("預拌砼")) &&
                        (reviewUnit is "KG" or "公斤" or "千克" or "T" or "TON" or "MT" or "噸" or "公噸" or
                         "M3" or "M^3" or "立方公尺" or "立方米" or "CBM") &&
                        TenderNumericEvidence.HasInput(ws, row, qtyCol);
                    if (summaryWord && !detailReview) continue;

                    col1 = NormalizeText(col1).TrimEnd('、', '.', ':');
                    // 大分類：壹、貳、參...
                    if (Regex.IsMatch(col1, @"^[壹貳參肆伍陸柒捌玖拾]+$") && !string.IsNullOrWhiteSpace(col2))
                    {
                       

                        currentCategory1 = col2;
                        currentCategory2 = "";
                        currentCategory3 = "";
                        continue;
                    }

                    // 中分類：一、二、三 或 一.
                    if (Regex.IsMatch(col1, @"^\(?[一二三四五六七八九十]+\)?$") && !string.IsNullOrWhiteSpace(col2))
                    {
                       

                        currentCategory2 = col2;
                        currentCategory3 = "";
                        continue;
                    }

                    // 細分類：1.1、2.3...
                    if (Regex.IsMatch(col1, @"^[0-9]+\.[0-9]+$") && !string.IsNullOrWhiteSpace(col2) &&
                        !TenderNumericEvidence.HasInput(ws, row, qtyCol) &&
                        !TenderNumericEvidence.HasInput(ws, row, priceCol) &&
                        !TenderNumericEvidence.HasInput(ws, row, amountCol))
                    {
                       

                        currentCategory3 = col2;
                        continue;
                    }




                    decimal? qty = null;
                    decimal? price = null;
                    decimal? amount = null;

                    // 優先依照辨識到的欄位位置抓數量、單價、複價
                    if (!headerDetected || string.IsNullOrWhiteSpace(col2) || string.IsNullOrWhiteSpace(GetCell(values, unitCol)))
                        continue;
                    // 多欄位只接受明確的同列乘法引用；不以左欄、右欄或乘積巧合猜測。
                    var rowQtyCol = qtyCol;
                    var rowPriceCol = priceCol;
                    var rowAmountCol = amountCol;
                    if (quantityColumns.Count > 1 || priceColumns.Count > 1 || amountColumns.Count > 1)
                    {
                        var matches = new List<(int Qty, int Price, int Amount)>();
                        foreach (var ac in amountColumns)
                        foreach (var qc in quantityColumns)
                        foreach (var pc in priceColumns)
                        {
                            var formula = ws.Cell(row, ac + 1).FormulaA1.Replace("$", "").Replace(" ", "").TrimStart('=');
                            var q = ws.Cell(row, qc + 1).Address.ToString().Replace("$", "");
                            var p = ws.Cell(row, pc + 1).Address.ToString().Replace("$", "");
                            // Recognize one product only: direct, ROUND(product, integer), or SUM(product).
                            // A leading unary plus does not alter the referenced quantity/price pair.
                            var rounded = Regex.Match(formula, @"^ROUND\(([^(),]+),[0-9]+\)$", RegexOptions.IgnoreCase);
                            var summed = Regex.Match(formula, @"^SUM\(([^(),]+)\)$", RegexOptions.IgnoreCase);
                            if (rounded.Success) formula = rounded.Groups[1].Value;
                            else if (summed.Success) formula = summed.Groups[1].Value;
                            if (formula.StartsWith('+')) formula = formula[1..];
                            if (formula.Equals(q + "*" + p, StringComparison.OrdinalIgnoreCase) ||
                                formula.Equals(p + "*" + q, StringComparison.OrdinalIgnoreCase))
                                matches.Add((qc, pc, ac));
                        }
                        if (matches.Count == 1)
                            (rowQtyCol, rowPriceCol, rowAmountCol) = matches[0];
                        else if (quantityColumns.Concat(priceColumns).Concat(amountColumns).Any(i => TenderNumericEvidence.HasInput(ws, row, i)))
                            throw new InvalidDataException($"工作表「{ws.Name}」第 {row} 列有多個量價欄且無唯一複價公式，請確認最終量價欄後另存單一量價版本。");
                    }
                    // Read numeric evidence only after detail/summary filters below.

                    // 不再猜測「最後三個數字」。右側欄位可能是其他廠商報價。
                    if (!headerDetected || (qtyCol < 0 && priceCol < 0 && amountCol < 0))
                        continue;

                    string itemName = GetCell(values, itemNameCol);
                    string spec = GetCell(values, specCol);
                    string unit = GetCell(values, unitCol);

                    if (string.IsNullOrWhiteSpace(itemName))
                    {
                    
                        continue;
                    }

                    // Numeric parsing is deferred until after summary filters.

                    // Known summary headings with a lump-sum unit are not detail rows.
                    if (!detailReview && NormalizeText(unit) == "式" && IsSummaryOrCategoryRow(itemName, spec, unit, structuralValues))
                    {
                        continue;
                    }

                    // 避免把純分類編號列加入結果
                    if (Regex.IsMatch(col1, @"^[壹貳參肆伍陸柒捌玖拾一二三四五六七八九十]+$"))
                    {
                        continue;
                    }

                    var qe = TenderNumericEvidence.Read(ws, row, rowQtyCol, values);
                    var pe = TenderNumericEvidence.Read(ws, row, rowPriceCol, values);
                    var ae = TenderNumericEvidence.Read(ws, row, rowAmountCol, values);
                    qty = qe.Value; price = pe.Value; amount = ae.Value;
                    if (!qty.HasValue && !price.HasValue && !amount.HasValue) continue;

                    result.Add(new TenderImportRowDto
                    {
                        SourceFileName = fileName,
                        RequiresDetailReview = detailReview,
                        SheetName = ws.Name,
                        RowNumber = row,
                        ItemCode = col1,
                        Category1 = !string.IsNullOrWhiteSpace(GetCell(values, explicitMajorCategoryCol))
                            ? GetCell(values, explicitMajorCategoryCol)
                            : currentCategory1,
                        Category2 = currentCategory2,
                        Category3 = currentCategory3,
                        ItemName = itemName,
                        Spec = spec,
                        Unit = unit,
                        Qty = qty,
                        UnitPrice = price,
                        Amount = amount,
                        SourceEvidenceJson = TenderNumericEvidence.Serialize(qe, pe, ae),
                        ExplicitNote = GetCell(values, noteCol),
                        Note = string.Join(" | ", values) + (manual == null ? "" : $" | 人工欄位：表頭{manual.HeaderRow}、數量{manual.QuantityColumn}、單價{manual.PriceColumn}、複價{manual.AmountColumn}")
                    });
                }
            }

            if (applyRowClassifications) ResolveDetailReview(result, columnSelections, allowUnresolvedDetailReview);
            return result;
        }

        private static bool HasTotalWord(string text) =>
            text.Contains("小計") || text.Contains("合計") || text.Contains("總計");

        private static void ResolveDetailReview(List<TenderImportRowDto> rows,
            IReadOnlyCollection<TenderColumnSelection>? selections, bool preview)
        {
            TenderRowClassification.Apply(rows, selections);
            if (preview) return;
            var unresolved = rows.FirstOrDefault(r => r.RequiresDetailReview && r.ConfirmedDetailDecision == null);
            if (unresolved != null)
                throw new InvalidDataException($"工作表「{unresolved.SheetName}」第 {unresolved.RowNumber} 列可能是工程明細或摘要，請先在候選明細預檢確認明細／摘要。");
            rows.RemoveAll(r => r.ConfirmedDetailDecision == "Exclude");
        }

        public List<string> GetSheetNames(Stream sourceStream, string fileName)
        {
            string extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (extension == ".xls" || extension == ".xlsb" || extension == ".csv")
            {
                using var converted = ConvertToXlsx(sourceStream, extension);
                return GetSheetNames(converted, Path.ChangeExtension(fileName, ".xlsx"));
            }
            if (extension != ".xlsx" && extension != ".xlsm")
                throw new InvalidDataException("不支援的標單格式");
            if (sourceStream.CanSeek) sourceStream.Position = 0;
            using var workbook = new XLWorkbook(sourceStream);
            return workbook.Worksheets.Select(x => x.Name).ToList();
        }

        private static MemoryStream ConvertToXlsx(
            Stream sourceStream,
            string extension)
        {
            if (sourceStream.CanSeek)
            {
                sourceStream.Position = 0;
            }

            IExcelDataReader reader;

            if (extension == ".csv")
            {
                reader =
                    ExcelReaderFactory.CreateCsvReader(
                        sourceStream,
                        new ExcelReaderConfiguration
                        {
                            // 台灣常見舊 CSV / Big5
                            FallbackEncoding =
                                Encoding.GetEncoding(950),

                            AutodetectSeparators =
                                new[]
                                {
                                    ',',
                                    ';',
                                    '\t',
                                    '|'
                                }
                        }
                    );
            }
            else
            {
                reader =
                    ExcelReaderFactory.CreateReader(
                        sourceStream
                    );
            }

            using (reader)
            using (var workbook =
                new XLWorkbook())
            {
                int sheetIndex = 1;

                do
                {
                    string sheetName =
                        CreateSafeWorksheetName(
                            reader.Name,
                            sheetIndex,
                            workbook
                        );

                    var worksheet =
                        workbook.Worksheets
                            .Add(sheetName);

                    int rowNumber = 1;

                    while (reader.Read())
                    {
                        for (
                            int columnIndex = 0;
                            columnIndex <
                            reader.FieldCount;
                            columnIndex++)
                        {
                            object? value =
                                reader.GetValue(
                                    columnIndex
                                );

                            worksheet.Cell(
                                rowNumber,
                                columnIndex + 1
                            ).Value =
                                ConvertCellValueToText(
                                    value
                                );
                        }

                        rowNumber++;
                    }

                    sheetIndex++;
                }
                while (reader.NextResult());

                var output =
                    new MemoryStream();

                workbook.SaveAs(
                    output
                );

                output.Position = 0;

                return output;
            }
        }

        private static string ConvertCellValueToText(
            object? value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            if (value is DateTime dateTime)
            {
                return dateTime.ToString(
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture
                );
            }

            if (value is IFormattable formattable)
            {
                return formattable.ToString(
                    null,
                    CultureInfo.InvariantCulture
                ) ?? string.Empty;
            }

            return value.ToString()?.Trim()
                ?? string.Empty;
        }

        private static string CreateSafeWorksheetName(
            string? originalName,
            int sheetIndex,
            XLWorkbook workbook)
        {
            string name =
                string.IsNullOrWhiteSpace(
                    originalName
                )
                    ? $"工作表{sheetIndex}"
                    : originalName.Trim();

            char[] invalidCharacters =
            {
                ':',
                '\\',
                '/',
                '?',
                '*',
                '[',
                ']'
            };

            foreach (
                char invalidCharacter
                in invalidCharacters)
            {
                name =
                    name.Replace(
                        invalidCharacter,
                        '_'
                    );
            }

            if (name.Length > 31)
            {
                name =
                    name[..31];
            }

            string baseName =
                name;

            int number = 2;

            while (
                workbook.Worksheets.Any(x =>
                    string.Equals(
                        x.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            )
            {
                string suffix =
                    $"_{number}";

                int maxBaseLength =
                    31 - suffix.Length;

                name =
                    baseName[
                        ..Math.Min(
                            baseName.Length,
                            maxBaseLength
                        )
                    ] +
                    suffix;

                number++;
            }

            return name;
        }

        public decimal? ExtractTotalFloorArea(Stream excelStream)
        {
            using var workbook = new XLWorkbook(excelStream);

            var layoutSheets = workbook.Worksheets
                .Where(ws => NormalizeText(ws.Name).Contains("放樣"))
                .ToList();

            foreach (var ws in layoutSheets)
            {
                var area = ExtractTotalFloorAreaFromWorksheet(ws);

                if (area.HasValue)
                    return area.Value;
            }

            return null;
        }

        private static decimal? ExtractTotalFloorAreaFromWorksheet(IXLWorksheet ws)
        {
            int lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;

            for (int row = 1; row <= lastRow; row++)
            {
                for (int col = 1; col <= lastCol; col++)
                {
                    var label = NormalizeText(ws.Cell(row, col).GetFormattedString());

                    if (!IsFloorAreaLabel(label))
                        continue;

                    var inlineValue = TryExtractDecimalFromText(label);

                    if (inlineValue.HasValue)
                        return inlineValue.Value;

                    var nearbyValue = FindNearbyDecimal(ws, row, col, lastRow, lastCol);

                    if (nearbyValue.HasValue)
                        return nearbyValue.Value;
                }
            }

            return null;
        }

        private static bool IsFloorAreaLabel(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            return text.Contains("總樓地板面積") ||
                   text.Contains("總樓板面積") ||
                   text.Contains("樓地板總面積") ||
                   (text.Contains("樓地板") && text.Contains("面積")) ||
                   text.Contains("放樣面積");
        }

        private static decimal? FindNearbyDecimal(IXLWorksheet ws, int row, int col, int lastRow, int lastCol)
        {
            var candidates = new List<string>();

            for (int targetCol = col + 1; targetCol <= Math.Min(col + 5, lastCol); targetCol++)
            {
                candidates.Add(ws.Cell(row, targetCol).GetFormattedString());
            }

            for (int targetRow = row + 1; targetRow <= Math.Min(row + 2, lastRow); targetRow++)
            {
                for (int targetCol = col; targetCol <= Math.Min(col + 5, lastCol); targetCol++)
                {
                    candidates.Add(ws.Cell(targetRow, targetCol).GetFormattedString());
                }
            }

            foreach (var candidate in candidates)
            {
                var value = TryExtractDecimalFromText(candidate);

                if (value.HasValue && value.Value > 0)
                    return value.Value;
            }

            return null;
        }

        private static decimal? TryExtractDecimalFromText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            var match = Regex.Match(
                text.Replace(",", ""),
                @"[-+]?\d+(?:\.\d+)?");

            if (match.Success && decimal.TryParse(match.Value, out var value))
                return value;

            return null;
        }

        private static bool IsHeaderRow(List<string> values)
        {
            var cells = values.Select(NormalizeText).ToList();
            bool hasName = cells.Any(IsNameHeader);
            bool hasQty = cells.Any(IsQuantityHeader);
            bool hasUnit = cells.Any(x => x == "單位" || x == "計量單位");
            bool hasPrice = cells.Any(x => IsUnitPriceHeader(x) || IsAmountHeader(x));
            bool hasCode = cells.Any(x => x == "項次" || x == "項目" || x == "編號" || x == "序號");
            return hasName && (hasQty || hasPrice) && (hasUnit || hasCode || (hasQty && hasPrice));
        }

        private static bool IsNameHeader(string text) =>
            text is "名稱" or "名稱規格" or "名稱‧規格" or "名稱·規格" or "名稱.規格" or "名稱.規範" or
                "名稱‧說明" or "名稱及規格" or "項目及規格" or "工程內容" or "明細" or "工項" ||
            text.Contains("項目名稱") || text.Contains("項目及說明") ||
            text.Contains("名稱與說明") || text.Contains("工項名稱") ||
            text.Contains("工作項目") || text.Contains("工程項目") ||
            text.Contains("品名") || text.Contains("工料名稱");

        private static bool IsQuoteHeader(string text) =>
            text.Contains("廠商") || text.Contains("詢價") ||
            text.Contains("比價") || text.Contains("報價") ||
            text.Contains("優惠") || text.Contains("議價");

        private static bool IsQuantityHeader(string text) =>
            !IsQuoteHeader(text) && (
                text == "數量" || text == "工程數量" ||
                text == "自估數量" || text == "原數量" ||
                text == "合約數量" || text == "決標數量" ||
                text == "核定數量" || text == "計價數量" || text == "崴正數量" || text == "崴正" || text == "成本數量" || text == "最終數量");

        private static bool IsUnitPriceHeader(string text) =>
            !IsQuoteHeader(text) && (
                text == "單價" || text == "自估單價" ||
                text == "決標單價" || text == "合約單價" ||
                text == "核定單價" || text == "最終單價" || text == "成本單價" || text == "工程單價" || text == "單價(元)" ||
                text == "單價（元）");

        private static bool IsAmountHeader(string text) =>
            !IsQuoteHeader(text) && (
                text == "複價" || text == "自估複價" ||
                text == "決標複價" || text == "合約複價" ||
                text == "金額" || text == "總價" ||
                text == "工程金額" || text == "複價(元)" || text == "最終複價" || text == "核定複價" || text == "成本複價");

        private static void DetectColumns(
            List<string> values,
            ref int itemCodeCol,
            ref int itemNameCol,
            ref int specCol,
            ref int unitCol,
            ref int qtyCol,
            ref int priceCol,
            ref int amountCol)
        {
            // 同名欄位取左側第一欄；右側廠商欄不能覆蓋主標單的基準價格。
            itemCodeCol = -1;
            itemNameCol = -1;
            specCol = -1;
            unitCol = -1;
            qtyCol = -1;
            priceCol = -1;
            amountCol = -1;
            for (int i = 0; i < values.Count; i++)
            {
                string text = NormalizeText(values[i]);
                if (string.IsNullOrWhiteSpace(text)) continue;
                if (itemCodeCol < 0 && (text == "項次" || text == "項目" || text == "編號" || text == "序號"))
                    itemCodeCol = i;
                if (itemNameCol < 0 && IsNameHeader(text))
                    itemNameCol = i;
                if (specCol < 0 && (text.Contains("規格") || text.Contains("工料編號") || text.Contains("材料編號")))
                    specCol = i;
                if (unitCol < 0 && (text == "單位" || text == "計量單位"))
                    unitCol = i;
                if (qtyCol < 0 && IsQuantityHeader(text)) qtyCol = i;
                if (priceCol < 0 && IsUnitPriceHeader(text)) priceCol = i;
                if (amountCol < 0 && IsAmountHeader(text)) amountCol = i;
            }
        }

        private static bool IsSummaryOrCategoryRow(string itemName, string spec, string unit, List<string> values)
        {
            string text = NormalizeText(string.Join("", values));
            string normalizedItemName = NormalizeText(itemName);
            string normalizedSpec = NormalizeText(spec);
            string normalizedUnit = NormalizeText(unit);

            if (text.Contains("總表") ||
                text.Contains("小計") ||
                text.Contains("合計") ||
                text.Contains("總計"))
            {
                return true;
            }

            // 常見工程分類名稱，通常不是材料明細
            var categoryKeywords = new[]
            {
                "假設工程",
                "土方工程",
                "基礎工程",
                "安全觀測工程",
                "結構體工程",
                "裝修工程",
                "水電工程",
                "消防工程",
                "景觀工程",
                "電梯工程",
                "門窗工程",
                "防水工程",
                "金屬工程",
                "油漆工程",
                "雜項工程",
                "工程保險費",
                "工程管理費",
                "品質管理",
                "營業稅",
                "勞工安全衛生管理及設備費"
            };

            if (categoryKeywords.Any(k => normalizedItemName == k || normalizedSpec == k))
            {
                return true;
            }

            // 總表分類列常見型態：
            // 品名 = 規格，單位 = 式
            // 例如：假設工程 / 假設工程 / 式 / 1
            if (!string.IsNullOrWhiteSpace(normalizedItemName) &&
                normalizedItemName == normalizedSpec &&
                normalizedUnit == "式")
            {
                return true;
            }

            return false;
        }

        private static decimal? TryGetDecimal(List<string> values, int index)
        {
            if (index < 0 || index >= values.Count)
                return null;

            string text = values[index].Replace(",", "").Trim();

            if (decimal.TryParse(text, out decimal value))
                return value;

            return null;
        }

        private static string GetCell(List<string> values, int index)
        {
            return index >= 0 && index < values.Count ? values[index] : "";
        }

        private static string NormalizeText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            return text.Normalize(NormalizationForm.FormKC)
                .Replace(" ", "")
                .Replace("　", "")
                .Replace("\r", "")
                .Replace("\n", "")
                .Trim();
        }
    }
}
