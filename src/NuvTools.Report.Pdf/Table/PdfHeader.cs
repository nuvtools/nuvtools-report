using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NuvTools.Report.Pdf.Table;

/// <summary>
/// Renders the header section of a PDF page, displaying the report title, filter description, and company information.
/// </summary>
internal class PdfHeader(NuvTools.Report.Table.Models.Table model) : IComponent
{
    /// <summary>
    /// Composes the header layout with report title, filter description, and company branding.
    /// </summary>
    /// <param name="container">The container to render the header into.</param>
    /// <remarks>
    /// The header displays the report title and filter description on the left side in white text.
    /// On the right side, it shows either the company logo (if provided as base64) with URL,
    /// or the company abbreviation with a clickable URL hyperlink. The background color is
    /// determined by the table's Style.BackgroundHeaderColor property, or a dark grey when the table
    /// has no style: the text is white, so the header always needs a dark background.
    /// </remarks>
    public void Compose(IContainer container)
    {
        Color background = model.Style is null || string.IsNullOrEmpty(model.Style.BackgroundHeaderColor)
            ? Colors.Grey.Darken3
            : model.Style.BackgroundHeaderColor;

        // MinHeight, not Height: a long title or company name wraps and grows the band
        // instead of overflowing a fixed height.
        // Vertical spacing is always positive: the former negative paddings pulled the second line
        // (filters / URL) up into the title, so the two lines overlapped.
        container
            .MinHeight(60)
            .Background(background)
            .PaddingHorizontal(16)
            .PaddingVertical(10)
            .Row(row =>
            {
                // Both sides are top-aligned: the title and the company name share the first line, whatever
                // the number of filter lines below the title (centered, the company drifted down as filters grew).
                row.RelativeItem(10).AlignTop().Column(column =>
                {
                    column.Spacing(SecondLineSpacing);

                    column.Item()
                        .Text(model.Info.Title?.ToUpper() ?? string.Empty)
                        .FontSize(18).Bold().FontColor(Colors.White);

                    if (!string.IsNullOrWhiteSpace(model.Info.FilterDescription))
                        column.Item()
                            .Text(model.Info.FilterDescription.ToUpper())
                            .FontSize(9).FontColor(Colors.White);
                });

                // Wide enough for a full legal name ("HD SOLUÇÕES E SISTEMAS LTDA") on one line.
                row.RelativeItem(6).AlignTop().AlignRight().Column(column =>
                {
                    column.Spacing(SecondLineSpacing);

                    // QuestPDF refuses an empty hyperlink, so the URL line exists only when there is one.
                    var url = model.Info.CompanyUrl;

                    if (!string.IsNullOrEmpty(model.Info.LogoImage))
                    {
                        // The logo keeps its former size (140pt wide) now that the column is wider.
                        column.Item().AlignRight().Width(140).Image(Convert.FromBase64String(model.Info.LogoImage)).FitWidth();

                        if (!string.IsNullOrWhiteSpace(url))
                            column.Item()
                                .AlignRight()
                                .Hyperlink(url)
                                .Text(url.ToLower())
                                .FontSize(10).FontColor(Colors.White);
                    }
                    else
                    {
                        column.Item().AlignRight()
                            .Text(model.Info.CompanyAbbreviation?.ToUpper() ?? string.Empty)
                            .FontSize(16).Bold().FontColor(Colors.White);

                        if (!string.IsNullOrWhiteSpace(url))
                            column.Item().AlignRight()
                                .Hyperlink(url)
                                .Text(url.ToLower())
                                .FontSize(10).FontColor(Colors.White);
                    }
                });
            });
    }

    /// <summary>Gap between a heading and the line below it (filters under the title, URL under the company).</summary>
    private const float SecondLineSpacing = 4;

}
