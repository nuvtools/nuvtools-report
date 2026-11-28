namespace NuvTools.Report.Sheet.Excel;

/// <summary>
/// Options that control how <see cref="IExcelReader"/> reads a workbook.
/// </summary>
public sealed class ExcelReaderOptions
{
    /// <summary>
    /// Gets or sets the name of the worksheet to read. When <c>null</c> (the default), the first worksheet is read.
    /// </summary>
    public string? SheetName { get; set; }

    /// <summary>
    /// Gets or sets the 1-based number of the row that holds the column names. Defaults to <c>1</c>.
    /// Rows above it are ignored; every non-empty row below it becomes a record.
    /// </summary>
    public int HeaderRow { get; set; } = 1;
}
