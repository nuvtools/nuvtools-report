using NuvTools.Report.Documents;
using QuestPDF.Fluent;

namespace NuvTools.Report.Pdf.Documents;

/// <inheritdoc cref="ISectionDocumentRenderer" />
public class SectionDocumentRenderer : ISectionDocumentRenderer
{
    public byte[] Render(SectionDocumentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        return new SectionDocument(model).GeneratePdf();
    }
}
