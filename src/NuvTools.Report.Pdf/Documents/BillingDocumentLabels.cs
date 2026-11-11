namespace NuvTools.Report.Pdf.Documents;

/// <summary>
/// The fixed words a billing document prints, in English by default. An application passes its own,
/// translated, so the document reads in the customer's language.
/// </summary>
public record BillingDocumentLabels
{
    public string Number { get; init; } = "Number";

    public string IssuedOn { get; init; } = "Issued on";

    public string Period { get; init; } = "Period";

    public string BilledTo { get; init; } = "Billed to";

    public string Description { get; init; } = "Description";

    public string Quantity { get; init; } = "Qty";

    public string Amount { get; init; } = "Amount";

    public string Total { get; init; } = "Total";

    public string AmountPaid { get; init; } = "Paid";

    public string AmountDue { get; init; } = "Due";

    public string Payment { get; init; } = "Payment";

    public string Page { get; init; } = "Page";
}
