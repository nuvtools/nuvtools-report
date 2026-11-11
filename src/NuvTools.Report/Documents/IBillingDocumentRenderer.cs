namespace NuvTools.Report.Documents;

/// <summary>Renders a billing document — an invoice, a receipt, a credit note — to PDF.</summary>
public interface IBillingDocumentRenderer
{
    /// <summary>The PDF's bytes.</summary>
    byte[] Render(BillingDocumentModel model);
}
