using ClosedXML.Excel;
using NuvTools.Report.Table.Models;
using NuvTools.Report.Table.Models.Components;

namespace NuvTools.Report.Sheet.Excel;

/// <summary>
/// Exports documents to Excel (.xlsx) format using ClosedXML.
/// </summary>
/// <remarks>
/// Each table becomes a worksheet with the layout below, kept stable so readers of these files
/// can rely on the row positions:
/// <list type="bullet">
/// <item>Row 1: title, and row 2: company and URL, as a band in the table's header colors spanning the table width.</item>
/// <item>Row 4: filter description, and row 5: issue user and date.</item>
/// <item>Row 7: column labels (bold, gray, bordered, with auto-filter, frozen while scrolling).</item>
/// <item>Row 8 onwards: data.</item>
/// </list>
/// Column widths are fitted to the column labels and data (not to the title rows), within limits.
/// </remarks>
public class ExcelExporter : IExcelExporter
{
    /// <summary>Row of the column labels when the title rows are included.</summary>
    private const int ContentHeaderRow = 7;

    /// <summary>Narrowest column, in characters, so short values ("SP", "Sim") keep a readable label.</summary>
    private const double MinColumnWidth = 8;

    /// <summary>Widest column, in characters; longer text is cut on screen but kept whole in the cell.</summary>
    private const double MaxColumnWidth = 60;

    /// <summary>Data rows measured to fit the column widths.</summary>
    private const int AutoFitSampleRows = 2000;

    /// <inheritdoc />
    public string ExportToExcel(Document document)
    {
        using var xlWbook = BuildWorkbook(document, true);

        using MemoryStream ms = new();

        xlWbook.SaveAs(ms);

        return Convert.ToBase64String(ms.ToArray());
    }

    private static XLWorkbook BuildWorkbook(Document document, bool includeHeader)
    {
        var xlWbook = new XLWorkbook();

        foreach (var worksheet in document.Tables)
            AddWorksheet(xlWbook, worksheet, includeHeader);

        return xlWbook;
    }

    private static void AddWorksheet(XLWorkbook xlWbook, Table.Models.Table worksheet, bool includeHeader)
    {
        var xlWorksheet = xlWbook.Worksheets.Add(worksheet.Info.Name, worksheet.Info.Order);

        var columns = (worksheet.Content.Header?.Columns ?? []).OrderBy(a => a.Order).ToList();
        var columnCount = Math.Max(columns.Count, 1);

        var headerRow = 1;

        if (includeHeader)
        {
            // A table without a style gets the default colors rather than failing.
            var tableStyle = worksheet.Style ?? new Style();

            AddBandRow(xlWorksheet, 1, columnCount, worksheet.Info.Title ?? string.Empty, 14, true, tableStyle);
            AddBandRow(xlWorksheet, 2, columnCount,
                $"{worksheet.Info.CompanyAbbreviation} ({worksheet.Info.CompanyUrl})", 12, false, tableStyle);

            AddTextRow(xlWorksheet, 4, worksheet.Info.FilterDescription ?? string.Empty);
            AddTextRow(xlWorksheet, 5, $"{worksheet.Info.IssueUser} - {worksheet.Info.IssueDate}");

            headerRow = ContentHeaderRow;
        }

        AddContentHeader(xlWorksheet, headerRow, columns);

        var rowIndex = headerRow + 1;

        foreach (var row in worksheet.Content.Rows)
        {
            AddValuesRow(xlWorksheet, rowIndex, row.Cells);
            rowIndex++;
        }

        var lastRow = Math.Max(rowIndex - 1, headerRow);

        if (columns.Count > 0)
        {
            // Auto-filter and frozen labels: the list stays readable when sorted, filtered or scrolled.
            xlWorksheet.Range(headerRow, 1, lastRow, columns.Count).SetAutoFilter();
            xlWorksheet.SheetView.FreezeRows(headerRow);

            // Fitted to the labels and data only: the title rows are merged across the table,
            // so they must not widen the first column. Measuring is per cell, so large sheets
            // are sized by a sample of their first rows.
            var lastMeasuredRow = Math.Min(lastRow, headerRow + AutoFitSampleRows);
            xlWorksheet.Columns(1, columns.Count).AdjustToContents(headerRow, lastMeasuredRow, MinColumnWidth, MaxColumnWidth);
        }
    }

    /// <summary>
    /// Writes a title-band row: the text in a merged range as wide as the table, in the table's header colors.
    /// </summary>
    private static void AddBandRow(IXLWorksheet xlWorksheet, int row, int columnCount, string text, double fontSize, bool bold, Style tableStyle)
    {
        var range = xlWorksheet.Range(row, 1, row, columnCount);

        range.Merge();
        range.FirstCell().Value = text;

        range.Style.Font.FontSize = fontSize;
        range.Style.Font.Bold = bold;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        if (!string.IsNullOrEmpty(tableStyle.BackgroundHeaderColor))
            range.Style.Fill.SetBackgroundColor(XLColor.FromHtml(tableStyle.BackgroundHeaderColor));

        if (!string.IsNullOrEmpty(tableStyle.FontHeaderColor))
            range.Style.Font.SetFontColor(XLColor.FromHtml(tableStyle.FontHeaderColor));

        xlWorksheet.Row(row).Height = fontSize * 1.8;
    }

    /// <summary>
    /// Writes a plain informational line (filter, issue user and date). The cells to its right stay empty,
    /// so Excel lets the text overflow over them instead of cutting it at the first column.
    /// </summary>
    private static void AddTextRow(IXLWorksheet xlWorksheet, int row, string text)
    {
        var cell = xlWorksheet.Cell(row, 1);

        cell.Value = text;
        cell.Style.Font.FontSize = 10;
    }

    private static void AddContentHeader(IXLWorksheet xlWorksheet, int row, List<Column> columns)
    {
        for (var i = 0; i < columns.Count; i++)
        {
            var cell = xlWorksheet.Cell(row, i + 1);

            cell.Value = columns[i].Label;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.SetBackgroundColor(XLColor.LightGray);
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
    }

    private static void AddValuesRow(IXLWorksheet xlWorksheet, int xlRowNumber, List<Cell> cells)
    {
        // Columns are placed by Order; when the cells carry no order (all 0/1) the insertion order is kept.
        var ordered = cells.Max(a => (int?)a.Column.Order) > 1 ? cells.OrderBy(a => a.Column.Order).ToList() : cells;

        for (var i = 0; i < ordered.Count; i++)
        {
            var cell = ordered[i];

            // Same rule as the CSV exporter: only a column with a date Format reformats its dates. Without one the
            // value is written as given — reformatting it anyway turned "07/2026" into "01/07/2026 00:00:00".
            xlWorksheet.Cell(xlRowNumber, i + 1).Value = CellValueFormatter.Format(cell);
        }
    }
}
