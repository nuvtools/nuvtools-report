namespace NuvTools.Report.Documents;

/// <summary>A titled part of a <see cref="SectionDocumentModel"/>.</summary>
/// <param name="Heading">The section's title.</param>
/// <param name="Blocks">What it contains, in order; <see cref="SectionDocumentLabels.Empty"/> is printed when there is nothing.</param>
public record SectionDocumentSection(string Heading, IReadOnlyList<SectionDocumentBlock> Blocks);
