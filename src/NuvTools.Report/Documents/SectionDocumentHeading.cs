namespace NuvTools.Report.Documents;

/// <summary>A title inside a section, for a group of blocks — one appointment, one form.</summary>
/// <param name="Text">The title.</param>
/// <param name="Detail">Printed after the title in a lighter tone — a date, an author — when given.</param>
public record SectionDocumentHeading(string Text, string? Detail = null) : SectionDocumentBlock;
