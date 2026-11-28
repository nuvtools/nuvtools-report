namespace NuvTools.Report.Sheet.Excel;

/// <summary>
/// Reads the rows of an Excel (.xlsx) worksheet as records keyed by the header row.
/// </summary>
/// <remarks>
/// Each record maps a column name (from the header row, compared case-insensitively) to the cell's text
/// as Excel displays it. Empty cells are left out of the record and empty rows are skipped, so a missing
/// key means "no value". Columns without a name are ignored; when two columns share a name, the first wins.
/// </remarks>
public interface IExcelReader
{
    /// <summary>
    /// Reads a workbook from a byte array.
    /// </summary>
    List<IReadOnlyDictionary<string, string>> ReadBytes(byte[] data, ExcelReaderOptions? options = null);

    /// <summary>
    /// Reads a workbook from a base64-encoded string.
    /// </summary>
    List<IReadOnlyDictionary<string, string>> ReadBase64(string base64Content, ExcelReaderOptions? options = null);

    /// <summary>
    /// Reads a workbook from a stream. The stream is not closed.
    /// </summary>
    List<IReadOnlyDictionary<string, string>> ReadStream(Stream stream, ExcelReaderOptions? options = null);
}
