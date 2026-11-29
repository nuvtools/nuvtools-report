namespace NuvTools.Report.Documents;

/// <summary>
/// One piece of a <see cref="SectionDocumentSection"/>: a <see cref="SectionDocumentHeading"/>, a
/// <see cref="SectionDocumentField"/>, a <see cref="SectionDocumentParagraph"/>, a
/// <see cref="SectionDocumentImage"/> or a <see cref="SectionDocumentDivider"/>.
/// </summary>
public abstract record SectionDocumentBlock;
