using NuvTools.Report.Table.Models.Components;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NuvTools.Report.Pdf.Table;

/// <summary>
/// Renders the table content section of a PDF document, including column headers and data rows.
/// </summary>
internal class PdfTable(NuvTools.Report.Table.Models.Table model) : IComponent
{
    /// <summary>Font size of the column labels and data, reduced only for tables too wide for the page.</summary>
    internal const float FontSize = 9;

    /// <summary>Horizontal padding on each side of a cell.</summary>
    internal const float CellPaddingHorizontal = 3;

    /// <summary>Horizontal padding of the table inside the page.</summary>
    internal const float TablePaddingHorizontal = 22;

    /// <summary>
    /// Composes the table structure with column headers and data rows.
    /// </summary>
    /// <param name="container">The container to render the table into.</param>
    /// <remarks>
    /// Columns are ordered by Column.Order and sized from their content by <see cref="PdfColumnWidths"/>:
    /// values without spaces (codes, numbers, dates) get enough width not to break, and the free-text
    /// columns share the rest. The header row repeats on every page. DateTime values are formatted
    /// using the column's Format property if specified.
    /// </remarks>
    public void Compose(IContainer container)
    {
        var columns = (model.Content.Header?.Columns ?? []).OrderBy(a => a.Order).ToList();

        if (columns.Count == 0)
            return;

        var rows = model.Content.Rows.Select(row => FormatRow(row.Cells, columns.Count)).ToList();

        var availableWidth = PageSizes.A4.Landscape().Width - (2 * TablePaddingHorizontal);
        var layout = PdfColumnWidths.Compute(
            columns.Select(a => a.Label ?? string.Empty).ToList(), rows, FontSize, CellPaddingHorizontal, availableWidth);

        container
            .PaddingTop(10)
            .PaddingHorizontal(TablePaddingHorizontal)
            .DefaultTextStyle(x => x.FontSize(layout.FontSize))
            .Table(table =>
            {
                table.ColumnsDefinition(definition =>
                {
                    foreach (var width in layout.Widths)
                    {
                        if (width.IsConstant)
                            definition.ConstantColumn(width.Value);
                        else
                            definition.RelativeColumn(width.Value);
                    }
                });

                table.Header(header =>
                {
                    foreach (var column in columns)
                    {
                        header.Cell()
                            .BorderBottom(1)
                            .PaddingVertical(5)
                            .PaddingHorizontal(CellPaddingHorizontal)
                            .AlignCenter()
                            .AlignMiddle()
                            .Text(column.Label ?? string.Empty)
                            .Bold();
                    }
                });

                foreach (var row in rows)
                {
                    foreach (var value in row)
                    {
                        table.Cell()
                            .BorderBottom(1)
                            .BorderColor(Colors.Grey.Lighten3)
                            .PaddingVertical(4)
                            .PaddingHorizontal(CellPaddingHorizontal)
                            .AlignCenter()
                            .AlignMiddle()
                            .Text(value);
                    }
                }
            });
    }

    /// <summary>
    /// Returns the cell texts of a row in column order, formatted as they are printed,
    /// padded with empty cells when the row has fewer cells than the header.
    /// </summary>
    private static List<string> FormatRow(List<Cell> cells, int columnCount)
    {
        // Same ordering rule as the Excel exporter: by Order, or the insertion order when the cells carry none.
        var ordered = cells.Max(a => (int?)a.Column.Order) > 1 ? cells.OrderBy(a => a.Column.Order).ToList() : cells;

        var values = ordered
            .Take(columnCount)
            .Select(CellValueFormatter.Format)
            .ToList();

        while (values.Count < columnCount)
            values.Add(string.Empty);

        return values;
    }
}
