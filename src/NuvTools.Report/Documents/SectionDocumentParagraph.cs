namespace NuvTools.Report.Documents;

/// <summary>Running text. Line breaks in it are kept.</summary>
/// <param name="Text">The text.</param>
/// <param name="Tone">How it stands out from the text around it.</param>
public record SectionDocumentParagraph(string Text, SectionDocumentTone Tone = SectionDocumentTone.Normal) : SectionDocumentBlock;
