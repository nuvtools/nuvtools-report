using System.Text;
using NUnit.Framework;
using NuvTools.Report.Parsing;
using NuvTools.Report.Sheet.Csv;
using NuvTools.Report.Sheet.Csv.Attributes;

namespace NuvTools.Report.Sheet.Tests;

[TestFixture]
public class CsvStreamReadingTests
{
    private readonly CsvReader _reader = new();

    private static MemoryStream Utf8(string content) => new(Encoding.UTF8.GetBytes(content));

    public class Row
    {
        [CsvField(0)]
        public string Code { get; set; } = "";

        [CsvField(1)]
        public string? Name { get; set; }

        [CsvField(2)]
        public int? Quantity { get; set; }
    }

    [Test]
    public void EnumerateRecords_SplitsQuotedAndUnquotedFields()
    {
        var records = _reader.EnumerateRecords(Utf8("a,\"b,c\",d\n1,2,3\n")).ToList();

        Assert.That(records, Has.Count.EqualTo(2));
        Assert.That(records[0], Is.EqualTo(new[] { "a", "b,c", "d" }));
        Assert.That(records[1], Is.EqualTo(new[] { "1", "2", "3" }));
    }

    [Test]
    public void EnumerateRecords_KeepsLineBreaksInsideQuotes()
    {
        var records = _reader.EnumerateRecords(Utf8("\"x\";\"first\nsecond\";\"y\"\r\n\"z\";\"w\";\"v\"\n"),
            new CsvReaderOptions { Delimiter = CsvDelimiter.Semicolon }).ToList();

        Assert.That(records, Has.Count.EqualTo(2));
        Assert.That(records[0][1], Is.EqualTo("first\nsecond"));
        Assert.That(records[1], Is.EqualTo(new[] { "z", "w", "v" }));
    }

    [Test]
    public void EnumerateRecords_UnescapesDoubledQuotes()
    {
        var records = _reader.EnumerateRecords(Utf8("\"say \"\"hi\"\"\",b")).ToList();

        Assert.That(records[0], Is.EqualTo(new[] { "say \"hi\"", "b" }));
    }

    [Test]
    public void EnumerateRecords_KeepsEmptyFieldsAndALastRecordWithoutLineBreak()
    {
        var records = _reader.EnumerateRecords(Utf8("a,,\"\"\n,b,")).ToList();

        Assert.That(records[0], Is.EqualTo(new[] { "a", "", "" }));
        Assert.That(records[1], Is.EqualTo(new[] { "", "b", "" }));
    }

    [Test]
    public void EnumerateRecords_SkipsBlankLinesAndHeaderWhenAsked()
    {
        var records = _reader.EnumerateRecords(Utf8("h1,h2\n\na,b\n\r\nc,d\n"),
            new CsvReaderOptions { SkipHeader = true }).ToList();

        Assert.That(records, Has.Count.EqualTo(2));
        Assert.That(records[0], Is.EqualTo(new[] { "a", "b" }));
        Assert.That(records[1], Is.EqualTo(new[] { "c", "d" }));
    }

    [Test]
    public void EnumerateRecords_DecodesTheGivenEncoding()
    {
        var bytes = Encoding.Latin1.GetBytes("\"Órgão\";\"Comércio\"\n");

        var records = _reader.EnumerateRecords(new MemoryStream(bytes),
            new CsvReaderOptions { Delimiter = CsvDelimiter.Semicolon, Encoding = Encoding.Latin1 }).ToList();

        Assert.That(records[0], Is.EqualTo(new[] { "Órgão", "Comércio" }));
    }

    [Test]
    public void EnumerateRecords_StripsAByteOrderMark()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("a,b")).ToArray();

        var records = _reader.EnumerateRecords(new MemoryStream(bytes)).ToList();

        Assert.That(records[0][0], Is.EqualTo("a"));
    }

    [Test]
    public void EnumerateRecords_SupportsAMultiCharacterDelimiter()
    {
        var records = _reader.EnumerateRecords(Utf8("a||b|c||\"d||e\""),
            new CsvReaderOptions { Delimiter = CsvDelimiter.Custom, CustomDelimiter = "||" }).ToList();

        Assert.That(records[0], Is.EqualTo(new[] { "a", "b|c", "d||e" }));
    }

    [Test]
    public void EnumerateRecords_ReadsRecordsLargerThanTheBuffer()
    {
        var longValue = new string('x', 200_000);
        var records = _reader.EnumerateRecords(Utf8($"\"{longValue}\",1\n2,\"{longValue}\"\n")).ToList();

        Assert.That(records, Has.Count.EqualTo(2));
        Assert.That(records[0][0], Has.Length.EqualTo(200_000));
        Assert.That(records[1][1], Has.Length.EqualTo(200_000));
    }

    [Test]
    public void EnumerateRecords_IsLazy()
    {
        var stream = new ThrowAfterStream(Encoding.UTF8.GetBytes("a,b\n"));

        using var enumerator = _reader.EnumerateRecords(stream).GetEnumerator();

        Assert.That(enumerator.MoveNext(), Is.True);
        Assert.That(enumerator.Current, Is.EqualTo(new[] { "a", "b" }));
    }

    [Test]
    public void EnumerateRecords_LeavesTheStreamOpen()
    {
        var stream = Utf8("a,b");

        _ = _reader.EnumerateRecords(stream).ToList();

        Assert.That(stream.CanRead, Is.True);
    }

    [Test]
    public void EnumerateStream_MapsEachRecord()
    {
        var rows = _reader.EnumerateStream<Row>(Utf8("A1,\"Widget, large\",3\nB2,,\n")).ToList();

        Assert.That(rows, Has.Count.EqualTo(2));
        Assert.That(rows[0].Code, Is.EqualTo("A1"));
        Assert.That(rows[0].Name, Is.EqualTo("Widget, large"));
        Assert.That(rows[0].Quantity, Is.EqualTo(3));
        Assert.That(rows[1].Quantity, Is.Null);
    }

    [Test]
    public void EnumerateStream_ReportsThePhysicalLineOfTheFailingRecord()
    {
        var content = "A,\"two\nlines\",1\nB,ok,not-a-number\n";

        var ex = Assert.Throws<ParseException>(() => _reader.EnumerateStream<Row>(Utf8(content)).ToList());

        Assert.That(ex!.LineNumber, Is.EqualTo(3));
    }

    /// <summary>A stream that serves its bytes once and then fails, to prove nothing reads ahead of need.</summary>
    private sealed class ThrowAfterStream(byte[] content) : Stream
    {
        private bool _served;

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_served)
                throw new InvalidOperationException("Read past the first record.");

            _served = true;
            Array.Copy(content, 0, buffer, offset, content.Length);
            return content.Length;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
