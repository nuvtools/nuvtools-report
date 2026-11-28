using ClosedXML.Excel;

namespace NuvTools.Report.Sheet.Excel;

/// <summary>
/// Reads Excel (.xlsx) worksheets with ClosedXML, one record per row keyed by the header row.
/// </summary>
public class ExcelReader : IExcelReader
{
    /// <inheritdoc />
    public List<IReadOnlyDictionary<string, string>> ReadBytes(byte[] data, ExcelReaderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(data);

        using var stream = new MemoryStream(data, writable: false);
        return ReadStream(stream, options);
    }

    /// <inheritdoc />
    public List<IReadOnlyDictionary<string, string>> ReadBase64(string base64Content, ExcelReaderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(base64Content);

        return ReadBytes(Convert.FromBase64String(base64Content), options);
    }

    /// <inheritdoc />
    public List<IReadOnlyDictionary<string, string>> ReadStream(Stream stream, ExcelReaderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var opts = options ?? new ExcelReaderOptions();

        if (opts.HeaderRow < 1)
            throw new ArgumentOutOfRangeException(nameof(options), opts.HeaderRow, "HeaderRow is 1-based.");

        using var workbook = new XLWorkbook(stream);

        var worksheet = opts.SheetName is null
            ? workbook.Worksheets.First()
            : workbook.Worksheets.TryGetWorksheet(opts.SheetName, out var named)
                ? named
                : throw new ArgumentException($"The workbook has no worksheet named '{opts.SheetName}'.", nameof(options));

        var used = worksheet.RangeUsed();

        if (used is null || used.LastRow().RowNumber() <= opts.HeaderRow)
            return [];

        var lastColumn = used.LastColumn().ColumnNumber();
        var columns = ReadHeader(worksheet.Row(opts.HeaderRow), lastColumn);

        var records = new List<IReadOnlyDictionary<string, string>>();

        for (var rowNumber = opts.HeaderRow + 1; rowNumber <= used.LastRow().RowNumber(); rowNumber++)
        {
            var row = worksheet.Row(rowNumber);
            var record = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (columnNumber, name) in columns)
            {
                var text = row.Cell(columnNumber).GetFormattedString();

                if (!string.IsNullOrEmpty(text))
                    record[name] = text;
            }

            // An empty row is a gap in the sheet, not a record.
            if (record.Count > 0)
                records.Add(record);
        }

        return records;
    }

    /// <summary>Column number → name, for the named columns of the header row (first wins on a repeated name).</summary>
    private static List<(int ColumnNumber, string Name)> ReadHeader(IXLRow header, int lastColumn)
    {
        var columns = new List<(int, string)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var columnNumber = 1; columnNumber <= lastColumn; columnNumber++)
        {
            var name = header.Cell(columnNumber).GetFormattedString().Trim();

            if (name.Length > 0 && seen.Add(name))
                columns.Add((columnNumber, name));
        }

        return columns;
    }
}
