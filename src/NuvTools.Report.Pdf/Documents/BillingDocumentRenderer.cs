using NuvTools.Report.Documents;
using QuestPDF.Fluent;

namespace NuvTools.Report.Pdf.Documents;

/// <inheritdoc cref="IBillingDocumentRenderer" />
public class BillingDocumentRenderer : IBillingDocumentRenderer
{
    public byte[] Render(BillingDocumentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        return new BillingDocument(model).GeneratePdf();
    }
}
