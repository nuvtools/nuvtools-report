namespace NuvTools.Report.Sheet.Csv;

/// <summary>
/// Reads CSV content and maps it to strongly-typed objects using attribute-based field mapping.
/// </summary>
public interface ICsvReader
{
    /// <summary>
    /// Reads CSV from a string and returns a list of mapped objects.
    /// </summary>
    List<T> ReadString<T>(string content, CsvReaderOptions? options = null) where T : new();

    /// <summary>
    /// Reads CSV from a base64-encoded string and returns a list of mapped objects.
    /// </summary>
    List<T> ReadBase64<T>(string base64Content, CsvReaderOptions? options = null) where T : new();

    /// <summary>
    /// Reads CSV from a byte array and returns a list of mapped objects.
    /// </summary>
    List<T> ReadBytes<T>(byte[] data, CsvReaderOptions? options = null) where T : new();

    /// <summary>
    /// Reads CSV from a stream and returns a list of mapped objects.
    /// </summary>
    List<T> ReadStream<T>(Stream stream, CsvReaderOptions? options = null) where T : new();

    /// <summary>
    /// Reads CSV from a stream lazily, one record at a time, and maps each to <typeparamref name="T"/>.
    /// Only the current record is held in memory, so a file of any size can be read. Quoted fields
    /// may contain the delimiter and line breaks (RFC 4180); a <see cref="Parsing.ParseException"/>
    /// names the physical line the failing record starts on.
    /// </summary>
    /// <remarks>
    /// The stream is decoded with <see cref="CsvReaderOptions.Encoding"/> and left open. The sequence
    /// can be enumerated once.
    /// </remarks>
    IEnumerable<T> EnumerateStream<T>(Stream stream, CsvReaderOptions? options = null) where T : new();

    /// <summary>
    /// Reads CSV from a stream lazily, one record at a time, and returns each record's raw field values,
    /// unquoted and untrimmed. Use it when the caller maps the fields itself, for example to count and
    /// skip malformed records instead of stopping at the first one.
    /// </summary>
    /// <remarks>
    /// The delimiter is <see cref="CsvReaderOptions.Delimiter"/>, or a comma when it is not set. The stream
    /// is decoded with <see cref="CsvReaderOptions.Encoding"/> and left open. The sequence can be
    /// enumerated once.
    /// </remarks>
    IEnumerable<string[]> EnumerateRecords(Stream stream, CsvReaderOptions? options = null);
}
