using NUnit.Framework;
using NuvTools.Report.Documents;

namespace NuvTools.Report.Pdf.Tests;

[TestFixture]
public class HtmlTextTests
{
    [Test]
    public void BlockElements_BecomeParagraphs_AndLineBreaksStay()
    {
        var paragraphs = HtmlText.ToParagraphs("<h2>Termo</h2><p>Primeira linha<br>segunda linha</p><p>  Outro   parágrafo </p>");

        Assert.That(paragraphs, Is.EqualTo(new[] { "Termo", "Primeira linha\nsegunda linha", "Outro parágrafo" }));
    }

    [Test]
    public void ListItems_GetABullet()
    {
        var paragraphs = HtmlText.ToParagraphs("<ul><li>Um</li><li><strong>Dois</strong></li></ul>");

        Assert.That(paragraphs, Is.EqualTo(new[] { "• Um", "• Dois" }));
    }

    [Test]
    public void EntitiesAreDecoded_AndScriptsAndStylesDropped()
    {
        var paragraphs = HtmlText.ToParagraphs("<style>p{color:red}</style><p>Jo&atilde;o &amp; Maria&nbsp;&lt;3</p><script>alert(1)</script>");

        Assert.That(paragraphs, Is.EqualTo(new[] { "João & Maria <3" }));
    }

    [Test]
    public void EmptyInput_HasNoParagraphs()
    {
        Assert.That(HtmlText.ToParagraphs(null), Is.Empty);
        Assert.That(HtmlText.ToParagraphs("<p> </p><div></div>"), Is.Empty);
        Assert.That(HtmlText.ToPlainText("<p>a</p><p>b</p>"), Is.EqualTo("a\n\nb"));
    }
}
