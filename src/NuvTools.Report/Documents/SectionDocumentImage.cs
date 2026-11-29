namespace NuvTools.Report.Documents;

/// <summary>A picture — a signature, a chart — kept at its proportions.</summary>
/// <param name="Content">PNG, JPEG or SVG bytes. One that cannot be drawn is skipped, with its caption still printed.</param>
/// <param name="Caption">Printed under the picture when given.</param>
/// <param name="MaxWidth">The widest it is drawn, in points (72 per inch).</param>
/// <param name="MaxHeight">The tallest it is drawn, in points.</param>
public record SectionDocumentImage(byte[] Content, string? Caption = null, float MaxWidth = 220, float MaxHeight = 90) : SectionDocumentBlock;
