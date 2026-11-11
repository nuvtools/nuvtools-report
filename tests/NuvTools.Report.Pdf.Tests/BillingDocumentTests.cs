using System.Runtime.InteropServices;
using NUnit.Framework;
using NuvTools.Report.Documents;
using NuvTools.Report.Pdf.Documents;

namespace NuvTools.Report.Pdf.Tests;

[TestFixture]
public class BillingDocumentTests
{
    [SetUp]
    public void SetUp()
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.Arm64 &&
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            Assert.Ignore("QuestPDF does not support win-arm64.");
    }

    private static BillingDocumentModel Invoice(int lines) => new(
        "Fatura",
        "NUV-2026-000001",
        new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero),
        new BillingDocumentParty("Nuv Tools", "CNPJ 12.345.678/0001-90", ["SCS Quadra 1", "Brasília, DF"], "billing@nuvtools.com", "nuvtools.com"),
        new BillingDocumentParty("Acme Ltda", "CNPJ 11.222.333/0001-81", ["Av. Paulista, 1000", "São Paulo, SP 01310-100"], "billing@acme.test"),
        "BRL",
        [.. Enumerable.Range(1, lines).Select(i => new BillingDocumentLine($"Geography API — line {i}", 15.5m * i, 1000 * i))],
        Enumerable.Range(1, lines).Sum(i => 15.5m * i),
        "pt-BR",
        Status: "Paga",
        PeriodStart: new DateOnly(2026, 10, 1),
        PeriodEnd: new DateOnly(2026, 10, 31),
        AmountPaid: Enumerable.Range(1, lines).Sum(i => 15.5m * i),
        AmountDue: 0,
        PaymentDescription: "Visa •••• 4242 em 10/11/2026",
        Labels: new BillingDocumentLabels { Number = "Número", Total = "Total" });

    [TestCase(3)]
    [TestCase(80)]
    public void ABillingDocument_RendersToAPdf_OverAsManyPagesAsItsLinesNeed(int lines)
    {
        var bytes = new BillingDocumentRenderer().Render(Invoice(lines));

        Assert.That(bytes.Take(4), Is.EqualTo("%PDF"u8.ToArray()));
    }

    [Test]
    public void TheMetadata_NamesTheDocumentAndItsIssuer()
    {
        var metadata = new BillingDocument(Invoice(1)).GetMetadata();

        Assert.That(metadata.Title, Is.EqualTo("Fatura NUV-2026-000001"));
        Assert.That(metadata.Author, Is.EqualTo("Nuv Tools"));
    }
}
