namespace NuvTools.Report.Documents;

/// <summary>A label and its value on one line — <c>Birth date: 01/01/1990</c>. A long value wraps under itself.</summary>
/// <param name="Label">What the value is.</param>
/// <param name="Value">The value; a dash is printed when it is empty.</param>
public record SectionDocumentField(string Label, string? Value) : SectionDocumentBlock;
