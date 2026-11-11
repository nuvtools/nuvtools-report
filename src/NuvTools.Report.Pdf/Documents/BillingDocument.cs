using NuvTools.Report.Documents;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace NuvTools.Report.Pdf.Documents;

/// <summary>
/// A billing document on one A4 page or more: the issuer and the customer, the lines, the totals and how
/// it was paid. Rendered with QuestPDF, whose license the application declares at startup.
/// </summary>
/// <remarks>
/// Lato, the font QuestPDF embeds, is used so the output does not depend on the fonts of the host.
/// </remarks>
public class BillingDocument(BillingDocumentModel model) : IDocument
{
    private const string FontFamily = "Lato";
    private const string Text = "#1F2937";
    private const string Muted = "#6B7280";
    private const string Rule = "#E5E7EB";
    private const string Shade = "#F5F5F5";

    private readonly CultureInfo _culture = CultureInfo.GetCultureInfo(model.CultureName);
    private readonly BillingDocumentLabels _labels = model.Labels ?? new BillingDocumentLabels();

    public BillingDocumentModel Model { get; } = model;

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"{Model.Title} {Model.Number}",
        Author = Model.Issuer.Name,
        Creator = Model.Issuer.Name
    };

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.MarginVertical(36);
            page.MarginHorizontal(40);
            page.DefaultTextStyle(x => x.FontFamily(FontFamily).FontSize(10).FontColor(Text));

            page.Header().Element(ComposeHeader);
            page.Content().PaddingTop(16).Element(ComposeContent);
            page.Footer().AlignCenter().Text(text =>
            {
                text.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));
                text.Span($"{_labels.Page} ");
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        });
    }

    private void ComposeHeader(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(issuer =>
                {
                    issuer.Item().Text(Model.Issuer.Name).Bold().FontSize(16).FontColor(Model.AccentColor);
                    Party(issuer, Model.Issuer, showName: false);
                });

                row.ConstantItem(200).AlignRight().Column(title =>
                {
                    title.Item().AlignRight().Text(Model.Title.ToUpper(_culture)).Bold().FontSize(18);

                    if (!string.IsNullOrWhiteSpace(Model.Status))
                        title.Item().AlignRight().PaddingTop(2).Text(Model.Status.ToUpper(_culture)).Bold().FontSize(10).FontColor(Model.AccentColor);

                    title.Item().AlignRight().PaddingTop(6).Text($"{_labels.Number}: {Model.Number}").FontSize(9);

                    if (!string.IsNullOrWhiteSpace(Model.Reference))
                        title.Item().AlignRight().Text(Model.Reference).FontSize(9).FontColor(Muted);

                    title.Item().AlignRight().Text($"{_labels.IssuedOn}: {Model.IssuedOn.ToString("d", _culture)}").FontSize(9);

                    if (Model.PeriodStart is { } start && Model.PeriodEnd is { } end)
                        title.Item().AlignRight().Text($"{_labels.Period}: {start.ToString("d", _culture)} – {end.ToString("d", _culture)}").FontSize(9);
                });
            });

            column.Item().PaddingTop(10).LineHorizontal(2).LineColor(Model.AccentColor);
        });
    }

    private void ComposeContent(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().Background(Shade).Padding(10).Column(customer =>
            {
                customer.Item().Text(_labels.BilledTo.ToUpper(_culture)).FontSize(8).Bold().FontColor(Muted);
                Party(customer, Model.Customer, showName: true);
            });

            column.Item().PaddingTop(16).Element(ComposeLines);
            column.Item().PaddingTop(8).Element(ComposeTotals);

            if (!string.IsNullOrWhiteSpace(Model.PaymentDescription))
            {
                column.Item().PaddingTop(16).Text(_labels.Payment.ToUpper(_culture)).FontSize(8).Bold().FontColor(Muted);
                column.Item().Text(Model.PaymentDescription);
            }

            if (!string.IsNullOrWhiteSpace(Model.Notes))
                column.Item().PaddingTop(16).Text(Model.Notes).FontSize(9).FontColor(Muted);
        });
    }

    private void ComposeLines(IContainer container)
    {
        var showQuantity = Model.Lines.Any(e => e.Quantity is not null);

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                if (showQuantity) columns.ConstantColumn(60);
                columns.ConstantColumn(110);
            });

            table.Header(header =>
            {
                header.Cell().Element(HeaderCell).Text(_labels.Description);
                if (showQuantity) header.Cell().Element(HeaderCell).AlignRight().Text(_labels.Quantity);
                header.Cell().Element(HeaderCell).AlignRight().Text(_labels.Amount);
            });

            foreach (var line in Model.Lines)
            {
                table.Cell().Element(BodyCell).Text(line.Description);
                if (showQuantity) table.Cell().Element(BodyCell).AlignRight().Text(line.Quantity?.ToString("N0", _culture) ?? string.Empty);
                table.Cell().Element(BodyCell).AlignRight().Text(Money(line.Amount));
            }
        });

        static IContainer HeaderCell(IContainer cell) =>
            cell.DefaultTextStyle(x => x.Bold().FontSize(9).FontColor(Muted)).PaddingVertical(6).BorderBottom(1).BorderColor(Rule);

        static IContainer BodyCell(IContainer cell) => cell.PaddingVertical(5).BorderBottom(0.5f).BorderColor(Rule);
    }

    private void ComposeTotals(IContainer container)
    {
        container.AlignRight().Width(240).Column(column =>
        {
            Total(column, _labels.Total, Model.Total, emphasized: true);

            if (Model.AmountPaid is { } paid) Total(column, _labels.AmountPaid, paid, emphasized: false);
            if (Model.AmountDue is { } due) Total(column, _labels.AmountDue, due, emphasized: false);
        });

        void Total(ColumnDescriptor column, string label, decimal amount, bool emphasized) =>
            column.Item().PaddingVertical(3).Row(row =>
            {
                var name = row.RelativeItem().Text(label);
                var value = row.RelativeItem().AlignRight().Text(Money(amount));

                if (!emphasized) return;

                name.Bold().FontSize(12);
                value.Bold().FontSize(12).FontColor(Model.AccentColor);
            });
    }

    private static void Party(ColumnDescriptor column, BillingDocumentParty party, bool showName)
    {
        if (showName) column.Item().Text(party.Name).Bold();
        if (!string.IsNullOrWhiteSpace(party.TaxId)) column.Item().Text(party.TaxId).FontSize(9);

        foreach (var line in party.AddressLines ?? [])
            column.Item().Text(line).FontSize(9).FontColor(Muted);

        if (!string.IsNullOrWhiteSpace(party.Email)) column.Item().Text(party.Email).FontSize(9).FontColor(Muted);
        if (!string.IsNullOrWhiteSpace(party.Website)) column.Item().Text(party.Website).FontSize(9).FontColor(Muted);
    }

    private string Money(decimal amount)
    {
        var format = (NumberFormatInfo)_culture.NumberFormat.Clone();
        format.CurrencySymbol = Model.CurrencyCode.ToUpperInvariant() switch
        {
            "BRL" => "R$",
            "USD" => "US$",
            "EUR" => "€",
            var other => other
        };

        return amount.ToString("C", format);
    }
}
