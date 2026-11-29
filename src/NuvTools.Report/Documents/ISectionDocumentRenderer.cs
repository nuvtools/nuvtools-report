namespace NuvTools.Report.Documents;

/// <summary>Renders a document of sections — a record, a dossier — to PDF.</summary>
public interface ISectionDocumentRenderer
{
    /// <summary>The PDF's bytes.</summary>
    byte[] Render(SectionDocumentModel model);
}
