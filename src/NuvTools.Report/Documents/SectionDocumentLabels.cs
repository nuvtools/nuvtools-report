namespace NuvTools.Report.Documents;

/// <summary>The fixed words of a <see cref="SectionDocumentModel"/>, for the application to translate.</summary>
public record SectionDocumentLabels
{
    /// <summary>Before the page number — <c>Page 2 / 5</c>.</summary>
    public string Page { get; init; } = "Page";

    /// <summary>Before the generation date in the footer.</summary>
    public string IssuedAt { get; init; } = "Generated on";

    /// <summary>Between the generation date and who generated it.</summary>
    public string IssuedBy { get; init; } = "by";

    /// <summary>Printed in a section that has no blocks.</summary>
    public string Empty { get; init; } = "Nothing recorded.";
}
