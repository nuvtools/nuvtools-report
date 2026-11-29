using System.Runtime.InteropServices;
using NUnit.Framework;
using NuvTools.Report.Documents;
using NuvTools.Report.Pdf.Documents;

namespace NuvTools.Report.Pdf.Tests;

[TestFixture]
public class SectionDocumentTests
{
    [SetUp]
    public void SetUp()
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.Arm64 &&
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            Assert.Ignore("QuestPDF does not support win-arm64.");
    }

    /// <summary>A 1x1 PNG: enough for the image block to be drawn.</summary>
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    private static SectionDocumentModel Record(int appointments, byte[]? logo = null) => new(
        "Prontuário",
        "Clínica Exemplo",
        [
            new SectionDocumentSection("Identificação",
            [
                new SectionDocumentField("Nome", "Paciente Exemplo"),
                new SectionDocumentField("Data de nascimento", "01/01/1990"),
                new SectionDocumentField("E-mail", null)
            ]),
            new SectionDocumentSection("Alertas", [new SectionDocumentParagraph("Alergia: dipirona", SectionDocumentTone.Warning)]),
            new SectionDocumentSection("Histórico",
            [
                .. Enumerable.Range(1, appointments).SelectMany(i => new SectionDocumentBlock[]
                {
                    new SectionDocumentHeading($"Consulta {i}", "Dra. Exemplo · Centro"),
                    new SectionDocumentParagraph($"Evolução {i}: paciente estável.\nRetorno em 30 dias."),
                    new SectionDocumentParagraph("Dra. Exemplo · 10/11/2026 14:00", SectionDocumentTone.Muted),
                    new SectionDocumentDivider()
                })
            ]),
            new SectionDocumentSection("Termos assinados",
            [
                new SectionDocumentImage(Png, "Assinado em 10/11/2026 · SHA-256 abc"),
                new SectionDocumentImage([1, 2, 3], "An unreadable picture is skipped, its caption is not")
            ]),
            new SectionDocumentSection("Arquivos", [])
        ],
        "pt-BR",
        Subtitle: "Paciente Exemplo · nº 1000",
        IssuerLogo: logo,
        IssuedAt: new DateTimeOffset(2026, 11, 28, 21, 0, 0, TimeSpan.Zero),
        IssuedBy: "Recepção",
        FooterNote: "Documento confidencial: contém dados de saúde.",
        Labels: new SectionDocumentLabels { Page = "Página", IssuedAt = "Gerado em", IssuedBy = "por", Empty = "Nada registrado." },
        AccentColor: "#00796B");

    [TestCase(2)]
    [TestCase(120)]
    public void ASectionDocument_RendersToAPdf_OverAsManyPagesAsItNeeds(int appointments)
    {
        var pdf = new SectionDocumentRenderer().Render(Record(appointments));

        Assert.That(pdf.Take(5), Is.EqualTo("%PDF-"u8.ToArray()));
        Assert.That(pdf.Length, Is.GreaterThan(1000));
    }

    [Test]
    public void ALogo_IsDrawn_AsSvgOrRaster_AndAnUnreadableOneFallsBackToTheName()
    {
        var svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\"><rect width=\"10\" height=\"10\"/></svg>"u8.ToArray();

        Assert.DoesNotThrow(() => new SectionDocumentRenderer().Render(Record(1, svg)));
        Assert.DoesNotThrow(() => new SectionDocumentRenderer().Render(Record(1, Png)));
        Assert.DoesNotThrow(() => new SectionDocumentRenderer().Render(Record(1, [0, 1, 2, 3])));
    }

    [Test]
    public void AnInvalidAccentColour_DoesNotFailTheDocument()
    {
        Assert.DoesNotThrow(() => new SectionDocumentRenderer().Render(Record(1) with { AccentColor = "teal" }));
    }
}
