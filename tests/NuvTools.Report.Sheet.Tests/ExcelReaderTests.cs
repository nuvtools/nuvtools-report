using ClosedXML.Excel;
using NUnit.Framework;
using NuvTools.Report.Sheet.Excel;

namespace NuvTools.Report.Sheet.Tests;

[TestFixture]
public class ExcelReaderTests
{
    private ExcelReader _reader = null!;

    [SetUp]
    public void SetUp()
    {
        _reader = new ExcelReader();
    }

    [Test]
    public void ReadBytes_KeysEachRowByTheHeader()
    {
        var data = Workbook(("Data", [["Id", "Name"], ["1", "Ana"], ["2", "Bia"]]));

        var rows = _reader.ReadBytes(data);

        Assert.That(rows, Has.Count.EqualTo(2));
        Assert.That(rows[0]["Id"], Is.EqualTo("1"));
        Assert.That(rows[1]["Name"], Is.EqualTo("Bia"));
    }

    [Test]
    public void ReadBytes_HeaderIsCaseInsensitive()
    {
        var rows = _reader.ReadBytes(Workbook(("Data", [["state"], ["DF"]])));

        Assert.That(rows[0]["State"], Is.EqualTo("DF"));
    }

    [Test]
    public void ReadBytes_LeavesEmptyCellsOutAndSkipsEmptyRows()
    {
        var rows = _reader.ReadBytes(Workbook(("Data", [["A", "B"], ["x", ""], ["", ""], ["", "y"]])));

        Assert.That(rows, Has.Count.EqualTo(2));
        Assert.That(rows[0].ContainsKey("B"), Is.False);
        Assert.That(rows[1]["B"], Is.EqualTo("y"));
    }

    [Test]
    public void ReadBytes_ReturnsNumbersAndDatesAsDisplayed()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Data");
        sheet.Cell(1, 1).Value = "Amount";
        sheet.Cell(1, 2).Value = "When";
        sheet.Cell(2, 1).Value = 12.5;
        sheet.Cell(2, 1).Style.NumberFormat.Format = "0.00";
        sheet.Cell(2, 2).Value = new DateTime(2026, 7, 23);
        sheet.Cell(2, 2).Style.DateFormat.Format = "yyyy-MM-dd";

        var rows = _reader.ReadBytes(Save(workbook));

        Assert.That(rows[0]["When"], Is.EqualTo("2026-07-23"));
        Assert.That(rows[0]["Amount"].Replace(',', '.'), Is.EqualTo("12.50"));
    }

    [Test]
    public void ReadBytes_IgnoresUnnamedColumnsAndKeepsTheFirstOfARepeatedName()
    {
        var rows = _reader.ReadBytes(Workbook(("Data", [["Id", "", "Id"], ["1", "orphan", "2"]])));

        Assert.That(rows[0], Has.Count.EqualTo(1));
        Assert.That(rows[0]["Id"], Is.EqualTo("1"));
    }

    [Test]
    public void ReadBytes_ReadsTheNamedSheet()
    {
        var data = Workbook(("First", [["A"], ["1"]]), ("Second", [["B"], ["2"]]));

        var rows = _reader.ReadBytes(data, new ExcelReaderOptions { SheetName = "Second" });

        Assert.That(rows[0]["B"], Is.EqualTo("2"));
    }

    [Test]
    public void ReadBytes_UnknownSheet_Throws()
    {
        var data = Workbook(("Data", [["A"], ["1"]]));

        Assert.Throws<ArgumentException>(() => _reader.ReadBytes(data, new ExcelReaderOptions { SheetName = "Missing" }));
    }

    [Test]
    public void ReadBytes_HeaderRowSkipsTheRowsAboveIt()
    {
        var data = Workbook(("Data", [["Report title"], ["Id", "Name"], ["7", "Caio"]]));

        var rows = _reader.ReadBytes(data, new ExcelReaderOptions { HeaderRow = 2 });

        Assert.That(rows, Has.Count.EqualTo(1));
        Assert.That(rows[0]["Name"], Is.EqualTo("Caio"));
    }

    [Test]
    public void ReadBytes_HeaderOnly_ReturnsNoRecords()
    {
        Assert.That(_reader.ReadBytes(Workbook(("Data", [["A", "B"]]))), Is.Empty);
    }

    [Test]
    public void ReadBase64_ReadsTheSameAsBytes()
    {
        var data = Workbook(("Data", [["A"], ["1"]]));

        var rows = _reader.ReadBase64(Convert.ToBase64String(data));

        Assert.That(rows[0]["A"], Is.EqualTo("1"));
    }

    private static byte[] Workbook(params (string Name, string[][] Rows)[] sheets)
    {
        using var workbook = new XLWorkbook();

        foreach (var (name, rows) in sheets)
        {
            var sheet = workbook.Worksheets.Add(name);

            for (var r = 0; r < rows.Length; r++)
                for (var c = 0; c < rows[r].Length; c++)
                    if (rows[r][c].Length > 0)
                        sheet.Cell(r + 1, c + 1).Value = rows[r][c];
        }

        return Save(workbook);
    }

    private static byte[] Save(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
