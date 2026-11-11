namespace NuvTools.Report.Pdf.Documents;

/// <summary>One line of a billing document.</summary>
/// <param name="Description">What is charged for.</param>
/// <param name="Amount">The line's whole amount, in the document's currency.</param>
/// <param name="Quantity">How many units, printed when given; it does not multiply <paramref name="Amount"/>.</param>
public record BillingDocumentLine(string Description, decimal Amount, decimal? Quantity = null);
