using ClosedXML.Excel;
using NUnit.Framework;
using NuvTools.Report.Sheet.Excel;
using NuvTools.Report.Table.Models;
using NuvTools.Report.Table.Models.Components;

namespace NuvTools.Report.Sheet.Tests;

[TestFixture]
public class ExcelExporterTests
{
    private ExcelExporter _exporter = null!;

    [SetUp]
    public void SetUp()
    {
        _exporter = new ExcelExporter();
    }

    [Test]
    public void ExportToExcel_SingleTable_ReturnsSingleWorksheet()
    {
        var document = CreateDocument(
        [
            CreateTable("Sheet1", 1, [["A1", "B1"], ["A2", "B2"]])
        ]);

        var base64 = _exporter.ExportToExcel(document);
        using var workbook = OpenWorkbook(base64);

        Assert.That(workbook.Worksheets, Has.Count.EqualTo(1));
    }

    [Test]
    public void ExportToExcel_MultipleTables_CreatesOneWorksheetPerTable()
    {
        var document = CreateDocument(
        [
            CreateTable("First", 1, [["A1"]]),
            CreateTable("Second", 2, [["B1"]])
        ]);

        var base64 = _exporter.ExportToExcel(document);
        using var workbook = OpenWorkbook(base64);

        Assert.That(workbook.Worksheets, Has.Count.EqualTo(2));
        Assert.That(workbook.Worksheets.Worksheet(1).Name, Is.EqualTo("First"));
        Assert.That(workbook.Worksheets.Worksheet(2).Name, Is.EqualTo("Second"));
    }

    [Test]
    public void ExportToExcel_DataRowsMatchInput()
    {
        var document = CreateDocument(
        [
            CreateTable("Data", 1, [["Val1", "Val2"], ["Val3", "Val4"]])
        ]);

        var base64 = _exporter.ExportToExcel(document);
        using var workbook = OpenWorkbook(base64);

        var ws = workbook.Worksheets.Worksheet(1);

        // Header rows: 1 (title), 2 (company), 3 (blank), 4 (filter), 5 (issue), 6-7 (blank), content header at 7, data starts at 8
        Assert.That(ws.Cell(8, 1).GetString(), Is.EqualTo("Val1"));
        Assert.That(ws.Cell(8, 2).GetString(), Is.EqualTo("Val2"));
        Assert.That(ws.Cell(9, 1).GetString(), Is.EqualTo("Val3"));
        Assert.That(ws.Cell(9, 2).GetString(), Is.EqualTo("Val4"));
    }

    [Test]
    public void ExportToExcel_IncludesHeaderRows()
    {
        var document = CreateDocument(
        [
            CreateTable("Report", 1, [["Data1"]])
        ]);

        var base64 = _exporter.ExportToExcel(document);
        using var workbook = OpenWorkbook(base64);

        var ws = workbook.Worksheets.Worksheet(1);

        // Row 1: Title
        Assert.That(ws.Cell(1, 1).GetString(), Is.EqualTo("Test Title"));
        // Row 2: Company info
        Assert.That(ws.Cell(2, 1).GetString(), Does.Contain("TestCorp"));
        // Row 4: Filter description
        Assert.That(ws.Cell(4, 1).GetString(), Is.EqualTo("All records"));
        // Row 5: Issue user and date
        Assert.That(ws.Cell(5, 1).GetString(), Does.Contain("admin"));
    }

    [Test]
    public void ExportToExcel_TableWithoutStyle_UsesTheDefaultColors()
    {
        var table = CreateTable("Plain", 1, [["Data1"]]);
        table.Style = null;

        var base64 = _exporter.ExportToExcel(CreateDocument([table]));
        using var workbook = OpenWorkbook(base64);

        var ws = workbook.Worksheets.Worksheet(1);
        Assert.That(ws.Cell(1, 1).GetString(), Is.EqualTo("Test Title"));
        Assert.That(ws.Cell(8, 1).GetString(), Is.EqualTo("Data1"));
    }

    [Test]
    public void ExportToExcel_ColumnHeaders_MatchLabels()
    {
        var col1 = new Column { Order = 1, Label = "Name", Name = "Name" };
        var col2 = new Column { Order = 2, Label = "Age", Name = "Age" };

        var table = new Table.Models.Table
        {
            Info = new Info
            {
                Name = "Sheet1",
                Order = 1,
                Title = "Test",
                CompanyAbbreviation = "Co",
                CompanyUrl = "co.com",
                FilterDescription = "None",
                IssueUser = "user",
                IssueDate = new DateTime(2026, 1, 1)
            },
            Style = new Style
            {
                BackgroundHeaderColor = "#336699",
                FontHeaderColor = "#FFFFFF"
            },
            Content = new Body
            {
                Header = new Header { Columns = [col1, col2] },
                Rows =
                [
                    new Row
                    {
                        Order = 1,
                        Cells =
                        [
                            new Cell { Column = col1, Value = "Alice" },
                            new Cell { Column = col2, Value = "30" }
                        ]
                    }
                ]
            }
        };

        var document = new Document { Tables = [table] };

        var base64 = _exporter.ExportToExcel(document);
        using var workbook = OpenWorkbook(base64);

        var ws = workbook.Worksheets.Worksheet(1);

        // Content header row is at row 7
        Assert.That(ws.Cell(7, 1).GetString(), Is.EqualTo("Name"));
        Assert.That(ws.Cell(7, 2).GetString(), Is.EqualTo("Age"));
    }

    [Test]
    public void ExportToExcel_TitleRows_AreMergedAcrossTheTableWidth()
    {
        var document = CreateDocument([CreateTable("Report", 1, [["A", "B", "C"]])]);

        using var workbook = OpenWorkbook(_exporter.ExportToExcel(document));
        var ws = workbook.Worksheets.Worksheet(1);

        // The title must not be cut at the first column: it spans the 3 table columns, in the band colors.
        var merged = ws.MergedRanges.Select(r => r.RangeAddress.ToString()).ToList();
        Assert.That(merged, Is.EquivalentTo(new[] { "A1:C1", "A2:C2" }));
        Assert.That(ws.Cell(1, 1).Style.Fill.BackgroundColor, Is.EqualTo(XLColor.FromHtml("#336699")));
        Assert.That(ws.Cell(1, 4).Style.Fill.BackgroundColor, Is.Not.EqualTo(XLColor.FromHtml("#336699")));
    }

    [Test]
    public void ExportToExcel_ColumnHeaderRow_IsBoldGrayFilteredAndFrozen()
    {
        var document = CreateDocument([CreateTable("Report", 1, [["A", "B"], ["C", "D"]])]);

        using var workbook = OpenWorkbook(_exporter.ExportToExcel(document));
        var ws = workbook.Worksheets.Worksheet(1);

        Assert.That(ws.Cell(7, 1).Style.Font.Bold, Is.True);
        Assert.That(ws.Cell(7, 2).Style.Fill.BackgroundColor, Is.EqualTo(XLColor.LightGray));
        Assert.That(ws.Cell(7, 3).Style.Fill.BackgroundColor, Is.Not.EqualTo(XLColor.LightGray));
        Assert.That(ws.SheetView.SplitRow, Is.EqualTo(7));
        Assert.That(ws.AutoFilter.Range.RangeAddress.ToString(), Is.EqualTo("A7:B9"));
    }

    [Test]
    public void ExportToExcel_ColumnWidths_FitTheDataNotTheTitle()
    {
        var table = CreateTable("Report", 1, [["SP", "9BWBH6BF5T4112382 CAIXA ECONOMICA FEDERAL"]]);
        table.Info.Title = "A title much longer than the first column of the table";

        using var workbook = OpenWorkbook(_exporter.ExportToExcel(CreateDocument([table])));
        var ws = workbook.Worksheets.Worksheet(1);

        // The short column keeps the minimum width instead of growing to the title; the long one grows.
        Assert.That(ws.Column(1).Width, Is.LessThan(12));
        Assert.That(ws.Column(2).Width, Is.GreaterThan(30));
    }

    [Test]
    public void ExportToExcel_DateLikeValues_AreReformattedOnlyWhenTheColumnHasAFormat()
    {
        var table = CreateTable("Report", 1, [["07/2026", "2026-07-31 10:30:00"]]);
        table.Content.Header!.Columns[1].Format = "dd/MM/yyyy";

        using var workbook = OpenWorkbook(_exporter.ExportToExcel(CreateDocument([table])));
        var ws = workbook.Worksheets.Worksheet(1);

        // Without a Format the value stays as given (a period is not a date); with one, the date is reformatted.
        Assert.That(ws.Cell(8, 1).GetString(), Is.EqualTo("07/2026"));
        Assert.That(ws.Cell(8, 2).GetString(), Is.EqualTo(new DateTime(2026, 7, 31).ToString("dd/MM/yyyy")));
    }

    [Test]
    public void ExportToExcel_CompositeFormat_KeepsADateLikeValueAsText()
    {
        // "{0}" means "write the value as is"; read as a date format it printed a literal "{0}".
        var date = new DateTime(2026, 7, 31).ToString("d");
        var table = CreateTable("Report", 1, [[date]]);
        table.Content.Header!.Columns[0].Format = "{0}";

        using var workbook = OpenWorkbook(_exporter.ExportToExcel(CreateDocument([table])));

        Assert.That(workbook.Worksheets.Worksheet(1).Cell(8, 1).GetString(), Is.EqualTo(date));
    }

    private static Document CreateDocument(List<Table.Models.Table> tables)
    {
        return new Document { Tables = tables };
    }

    private static Table.Models.Table CreateTable(string name, short order, List<string[]> rowData)
    {
        var columns = new List<Column>();
        short maxCols = rowData.Count > 0 ? (short)rowData.Max(r => r.Length) : (short)0;

        for (short i = 1; i <= maxCols; i++)
            columns.Add(new Column { Order = i, Label = $"Col{i}", Name = $"Col{i}" });

        var rows = new List<Row>();
        short rowOrder = 1;

        foreach (var cellValues in rowData)
        {
            var cells = new List<Cell>();
            short colOrder = 1;

            foreach (var value in cellValues)
            {
                cells.Add(new Cell
                {
                    Column = columns[colOrder - 1],
                    Value = value
                });
                colOrder++;
            }

            rows.Add(new Row { Order = rowOrder, Cells = cells });
            rowOrder++;
        }

        return new Table.Models.Table
        {
            Info = new Info
            {
                Name = name,
                Order = order,
                Title = "Test Title",
                CompanyAbbreviation = "TestCorp",
                CompanyUrl = "testcorp.com",
                FilterDescription = "All records",
                IssueUser = "admin",
                IssueDate = new DateTime(2026, 1, 1)
            },
            Style = new Style
            {
                BackgroundHeaderColor = "#336699",
                FontHeaderColor = "#FFFFFF"
            },
            Content = new Body
            {
                Header = new Header { Columns = columns },
                Rows = rows
            }
        };
    }

    private static XLWorkbook OpenWorkbook(string base64)
    {
        var bytes = Convert.FromBase64String(base64);
        var ms = new MemoryStream(bytes);
        return new XLWorkbook(ms);
    }
}
