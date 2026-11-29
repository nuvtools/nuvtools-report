namespace NuvTools.Report.Documents;

/// <summary>
/// A document read top to bottom in sections — a record, a dossier, a report — each made of fields,
/// paragraphs and images. The application fills it in; the layout (A4, header with the issuer, page
/// numbers) is the package's.
/// </summary>
/// <param name="Title">What the document is, printed at the top — <c>Patient record</c>.</param>
/// <param name="IssuerName">Who issues it, printed in the header and used when the logo cannot be drawn.</param>
/// <param name="Sections">The content, in order.</param>
/// <param name="CultureName">The culture dates are written in — <c>pt-BR</c>.</param>
/// <param name="Subtitle">Printed under the title — the subject of the document, a name — when given.</param>
/// <param name="IssuerLogo">The issuer's logo, PNG, JPEG or SVG; the name is printed instead when it is missing or unreadable.</param>
/// <param name="IssuedAt">When it was generated, printed in the footer when given.</param>
/// <param name="IssuedBy">Who generated it, printed in the footer when given.</param>
/// <param name="FooterNote">A line printed on every page — a confidentiality notice, for instance.</param>
/// <param name="Labels">The fixed words, translated; English when not given.</param>
/// <param name="AccentColor">The colour of the title and the section headings, as <c>#RRGGBB</c>.</param>
public record SectionDocumentModel(
    string Title,
    string IssuerName,
    IReadOnlyList<SectionDocumentSection> Sections,
    string CultureName = "en-US",
    string? Subtitle = null,
    byte[]? IssuerLogo = null,
    DateTimeOffset? IssuedAt = null,
    string? IssuedBy = null,
    string? FooterNote = null,
    SectionDocumentLabels? Labels = null,
    string AccentColor = "#1F2937");
