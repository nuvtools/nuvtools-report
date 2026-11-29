using NuvTools.Report.Documents;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace NuvTools.Report.Pdf.Documents;

/// <summary>
/// A document of sections on as many A4 pages as it needs: the issuer and the title on top, then each
/// section with its fields, paragraphs and images, and the page number at the foot. Rendered with
/// QuestPDF, whose license the application declares at startup.
/// </summary>
/// <remarks>
/// Lato, the font QuestPDF embeds, is used so the output does not depend on the fonts of the host. An
/// image or a logo that cannot be decoded is left out instead of failing the whole document.
/// </remarks>
public partial class SectionDocument(SectionDocumentModel model) : IDocument
{
    private const string FontFamily = "Lato";
    private const string Text = "#1F2937";
    private const string Muted = "#6B7280";
    private const string Rule = "#E5E7EB";
    private const string WarningText = "#92400E";
    private const string WarningShade = "#FEF3C7";
    private const float LabelWidth = 150;

    private readonly CultureInfo _culture = CultureInfo.GetCultureInfo(model.CultureName);
    private readonly SectionDocumentLabels _labels = model.Labels ?? new SectionDocumentLabels();
    private readonly string _accent = HexColor().IsMatch(model.AccentColor) ? model.AccentColor : Text;

    public SectionDocumentModel Model { get; } = model;

    public DocumentMetadata GetMetadata() => new()
    {
        Title = string.IsNullOrWhiteSpace(Model.Subtitle) ? Model.Title : $"{Model.Title} - {Model.Subtitle}",
        Author = Model.IssuerName,
        Creator = Model.IssuerName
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
            page.Content().PaddingTop(12).Element(ComposeContent);
            page.Footer().Element(ComposeFooter);
        });
    }

    private void ComposeHeader(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().AlignMiddle().Element(x => ComposeLogo(x));

                row.RelativeItem().AlignRight().AlignMiddle().Column(title =>
                {
                    title.Item().AlignRight().Text(Model.Title).Bold().FontSize(15).FontColor(_accent);

                    if (!string.IsNullOrWhiteSpace(Model.Subtitle))
                        title.Item().AlignRight().Text(Model.Subtitle).FontSize(11);
                });
            });

            column.Item().PaddingTop(8).LineHorizontal(1).LineColor(Rule);
        });
    }

    /// <summary>
    /// The logo, by its content and not its name: SVG through the SVG renderer, a raster format through
    /// the image one, anything else (or nothing) as the issuer's name.
    /// </summary>
    private void ComposeLogo(IContainer container)
    {
        var logo = Model.IssuerLogo;

        if (logo is { Length: > 0 })
        {
            if (IsSvg(logo))
            {
                container.Height(36).Svg(Encoding.UTF8.GetString(logo)).FitArea();
                return;
            }

            if (IsRaster(logo))
            {
                container.Height(36).Image(logo).FitArea();
                return;
            }
        }

        container.Text(Model.IssuerName).Bold().FontSize(13).FontColor(_accent);
    }

    private void ComposeContent(IContainer container)
    {
        container.Column(column =>
        {
            column.Spacing(14);

            foreach (var section in Model.Sections)
            {
                column.Item().Column(part =>
                {
                    part.Spacing(4);
                    part.Item().Text(section.Heading).Bold().FontSize(12).FontColor(_accent);
                    part.Item().PaddingBottom(2).LineHorizontal(0.5f).LineColor(Rule);

                    if (section.Blocks.Count == 0)
                    {
                        part.Item().Text(_labels.Empty).FontColor(Muted).Italic();
                        return;
                    }

                    foreach (var block in section.Blocks)
                        part.Item().Element(x => ComposeBlock(x, block));
                });
            }
        });
    }

    private void ComposeBlock(IContainer container, SectionDocumentBlock block)
    {
        switch (block)
        {
            case SectionDocumentHeading heading:
                container.PaddingTop(6).Text(text =>
                {
                    text.Span(heading.Text).SemiBold().FontSize(10.5f);

                    if (!string.IsNullOrWhiteSpace(heading.Detail))
                        text.Span($"  {heading.Detail}").FontSize(9).FontColor(Muted);
                });
                break;

            case SectionDocumentField field:
                container.Row(row =>
                {
                    row.ConstantItem(LabelWidth).Text(field.Label).FontColor(Muted);
                    row.RelativeItem().Text(string.IsNullOrWhiteSpace(field.Value) ? "-" : field.Value);
                });
                break;

            case SectionDocumentParagraph { Tone: SectionDocumentTone.Warning } warning:
                container.Background(WarningShade).Padding(6).Text(warning.Text).FontColor(WarningText);
                break;

            case SectionDocumentParagraph { Tone: SectionDocumentTone.Muted } muted:
                container.Text(muted.Text).FontSize(8.5f).FontColor(Muted);
                break;

            case SectionDocumentParagraph paragraph:
                container.Text(paragraph.Text).LineHeight(1.3f);
                break;

            case SectionDocumentImage image:
                // A picture and its caption stay on one page: a signature on one page and its evidence on
                // the next would read as two things.
                container.ShowEntire().Column(column =>
                {
                    if (IsSvg(image.Content))
                        column.Item().MaxWidth(image.MaxWidth).MaxHeight(image.MaxHeight).Svg(Encoding.UTF8.GetString(image.Content)).FitArea();
                    else if (IsRaster(image.Content))
                        column.Item().MaxWidth(image.MaxWidth).MaxHeight(image.MaxHeight).Image(image.Content).FitArea();

                    if (!string.IsNullOrWhiteSpace(image.Caption))
                        column.Item().Text(image.Caption).FontSize(8.5f).FontColor(Muted);
                });
                break;

            case SectionDocumentDivider:
                container.PaddingVertical(4).LineHorizontal(0.5f).LineColor(Rule);
                break;
        }
    }

    private void ComposeFooter(IContainer container)
    {
        container.Column(column =>
        {
            if (!string.IsNullOrWhiteSpace(Model.FooterNote))
                column.Item().AlignCenter().Text(Model.FooterNote).FontSize(7.5f).FontColor(Muted);

            column.Item().Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));

                    if (Model.IssuedAt is { } issuedAt)
                    {
                        text.Span($"{_labels.IssuedAt} {issuedAt.ToString("g", _culture)}");

                        if (!string.IsNullOrWhiteSpace(Model.IssuedBy))
                            text.Span($" {_labels.IssuedBy} {Model.IssuedBy}");
                    }
                });

                row.ConstantItem(90).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));
                    text.Span($"{_labels.Page} ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });
    }

    /// <summary>The raster formats QuestPDF decodes, by their first bytes: PNG, JPEG, GIF, BMP, WEBP.</summary>
    private static bool IsRaster(byte[] content)
    {
        if (content.Length < 12) return false;

        return (content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47)
            || (content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
            || (content[0] == 0x47 && content[1] == 0x49 && content[2] == 0x46)
            || (content[0] == 0x42 && content[1] == 0x4D)
            || (content[0] == 0x52 && content[1] == 0x49 && content[2] == 0x46 && content[3] == 0x46
                && content[8] == 0x57 && content[9] == 0x45 && content[10] == 0x42 && content[11] == 0x50);
    }

    private static bool IsSvg(byte[] content)
    {
        if (content.Length == 0) return false;

        var head = Encoding.UTF8.GetString(content, 0, Math.Min(content.Length, 200)).TrimStart('﻿', ' ', '\r', '\n', '\t');

        return head.StartsWith("<svg", StringComparison.OrdinalIgnoreCase)
            || (head.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) && head.Contains("<svg", StringComparison.OrdinalIgnoreCase));
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColor();
}
