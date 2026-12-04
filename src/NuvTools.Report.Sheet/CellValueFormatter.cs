using NuvTools.Report.Table.Models.Components;

namespace NuvTools.Report.Sheet;

/// <summary>
/// Applies a column's <see cref="Column.Format"/> to a cell value, with the same rule in the CSV and Excel exporters.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>No format: the value is written as given.</item>
/// <item>A composite format (with braces, such as <c>"{0}"</c>): the value is formatted as text through it,
/// so <c>"{0}"</c> keeps it unchanged. Callers use <c>"{0}"</c> to mean "do not reformat"; read as a date format,
/// it printed a literal "{0}" for any value that parsed as a date ("31/07/2026", "07/2026").</item>
/// <item>Any other format: a value that parses as a date is reformatted with it; other values are kept.</item>
/// </list>
/// </remarks>
internal static class CellValueFormatter
{
    public static string? Format(Cell cell)
    {
        var format = cell.Column.Format;

        if (string.IsNullOrEmpty(format))
            return cell.Value;

        if (format.Contains('{'))
            return string.Format(format, cell.Value);

        return DateTimeOffset.TryParse(cell.Value, out var date) ? date.ToString(format) : cell.Value;
    }
}
