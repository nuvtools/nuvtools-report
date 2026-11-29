namespace NuvTools.Report.Documents;

/// <summary>How a <see cref="SectionDocumentParagraph"/> stands out.</summary>
public enum SectionDocumentTone
{
    /// <summary>Like the text around it.</summary>
    Normal,

    /// <summary>Smaller and lighter: a note, evidence, metadata.</summary>
    Muted,

    /// <summary>In a shaded box with a warning colour: an alert the reader must not miss.</summary>
    Warning
}
