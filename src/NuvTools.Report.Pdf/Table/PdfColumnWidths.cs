namespace NuvTools.Report.Pdf.Table;

/// <summary>
/// A column width in a QuestPDF table: a fixed width in points or a share of the remaining width.
/// </summary>
/// <param name="Value">Points when <paramref name="IsConstant"/>; otherwise the relative weight.</param>
/// <param name="IsConstant">Whether the width is fixed.</param>
internal readonly record struct PdfColumnWidth(float Value, bool IsConstant);

/// <summary>
/// The table layout chosen by <see cref="PdfColumnWidths.Compute"/>: the font size and one width per column.
/// </summary>
/// <param name="FontSize">Font size of the column labels and data.</param>
/// <param name="Widths">One width per column, in column order.</param>
internal sealed record PdfTableLayout(float FontSize, IReadOnlyList<PdfColumnWidth> Widths);

/// <summary>
/// Sizes the columns of a table from their content, instead of giving every column the same width.
/// </summary>
/// <remarks>
/// Text width is estimated per character class (the exact glyph widths are only known while rendering).
/// A column whose values have no spaces (codes, numbers, document numbers), or are short and have no
/// letters (a date and time), asks for the width of its longest value, so it stays on one line; a
/// free-text column asks for the width of its longest value up to <see cref="MaxTextEms"/>, and at least
/// its longest word, so it wraps between words.
/// <list type="number">
/// <item>Everything fits: the widths are kept in proportion.</item>
/// <item>It does not: the one-line columns keep their width and the free-text columns share the rest.</item>
/// <item>Not even the one-line columns fit (a table with many columns): the font is reduced, down to
/// <see cref="MinFontSize"/>, until they do.</item>
/// <item>Still too wide at the smallest font: every column shrinks, none below <see cref="MinColumnEms"/>
/// (QuestPDF fails the whole document on a cell narrower than one character), and QuestPDF breaks the
/// words that do not fit.</item>
/// </list>
/// </remarks>
internal static class PdfColumnWidths
{
    /// <summary>Smallest font used to fit a table with many columns.</summary>
    internal const float MinFontSize = 6;

    /// <summary>Font size step when reducing the font.</summary>
    private const float FontSizeStep = 0.5f;

    /// <summary>Safety margin over the estimate, so a one-line value does not break its last character.</summary>
    private const float SafetyMargin = 1.08f;

    /// <summary>Extra width of the bold column labels over regular text.</summary>
    private const float BoldFactor = 1.08f;

    /// <summary>Longest free-text run asked for, in ems; longer text wraps.</summary>
    private const float MaxTextEms = 24;

    /// <summary>No-space values longer than this are treated as free text (they may break).</summary>
    private const int MaxTokenChars = 30;

    /// <summary>Values without letters up to this length stay on one line even with spaces ("31/07/2026 19:53:30").</summary>
    private const int MaxShortValueChars = 20;

    /// <summary>Share of the page the one-line columns may take as fixed widths.</summary>
    private const float MaxConstantShare = 0.85f;

    /// <summary>Narrowest column, in ems, when a table is too wide for the page.</summary>
    private const float MinColumnEms = 2;

    /// <summary>
    /// Chooses the font size and computes one width per column.
    /// </summary>
    /// <param name="labels">The column labels, in column order.</param>
    /// <param name="rows">The cell texts of each row, in column order.</param>
    /// <param name="fontSize">Font size of the table text, reduced only when the table is too wide.</param>
    /// <param name="cellPadding">Horizontal padding on each side of a cell.</param>
    /// <param name="availableWidth">Width available to the table, in points.</param>
    public static PdfTableLayout Compute(
        IReadOnlyList<string> labels, IReadOnlyList<IReadOnlyList<string>> rows, float fontSize, float cellPadding, float availableWidth)
    {
        var columnEms = new float[labels.Count];
        var isToken = new bool[labels.Count];

        for (var i = 0; i < labels.Count; i++)
        {
            var values = rows.Select(row => i < row.Count ? row[i] : string.Empty).Where(v => v.Length > 0).ToList();

            // Kept on one line: values without spaces (a chassis, a document number) and short values
            // without letters (a date and time). Names and descriptions wrap between words.
            isToken[i] = values.Count > 0
                && values.All(v => !v.Any(char.IsWhiteSpace)
                    ? v.Length <= MaxTokenChars
                    : v.Length <= MaxShortValueChars && !v.Any(char.IsLetter));

            // The label wraps between words, so only its longest word has to fit.
            var labelWord = Words(labels[i]).Select(Ems).DefaultIfEmpty(0).Max() * BoldFactor;
            var longestValue = values.Select(Ems).DefaultIfEmpty(0).Max();
            var longestWord = values.SelectMany(Words).Select(Ems).DefaultIfEmpty(0).Max();

            columnEms[i] = isToken[i]
                ? Math.Max(longestValue, labelWord)
                : Math.Max(Math.Max(longestWord, labelWord), Math.Min(longestValue, MaxTextEms));
        }

        for (var size = fontSize; size >= MinFontSize; size -= FontSizeStep)
        {
            var widths = TryFit(columnEms, isToken, size, cellPadding, availableWidth);

            if (widths is not null)
                return new PdfTableLayout(size, widths);
        }

        // Too wide even at the smallest font: every column shrinks, none below the minimum.
        var needs = columnEms.Select(ems => Width(ems, MinFontSize, cellPadding)).ToList();
        var shrunk = Shrink(needs, availableWidth, Width(MinColumnEms, MinFontSize, cellPadding));

        return new PdfTableLayout(MinFontSize, shrunk.Select(width => new PdfColumnWidth(width, false)).ToList());
    }

    /// <summary>
    /// The widths at the given font size, or <see langword="null"/> when the one-line columns do not fit.
    /// </summary>
    private static List<PdfColumnWidth>? TryFit(float[] columnEms, bool[] isToken, float fontSize, float cellPadding, float availableWidth)
    {
        var needs = columnEms.Select(ems => Width(ems, fontSize, cellPadding)).ToList();
        var total = needs.Sum();

        // Fits: every column gets at least what it asked for, the spare width shared in proportion.
        if (total <= availableWidth)
            return needs.Select(need => new PdfColumnWidth(need, false)).ToList();

        var minWidth = Width(MinColumnEms, fontSize, cellPadding);
        var tokenTotal = needs.Where((_, i) => isToken[i]).Sum();
        var textIndexes = Enumerable.Range(0, needs.Count).Where(i => !isToken[i]).ToList();

        // Too wide: the one-line columns keep their width when that leaves the free-text columns
        // a usable share of the page, and the free-text columns shrink, wrapping between words.
        if (tokenTotal > availableWidth * MaxConstantShare
            || availableWidth - tokenTotal < textIndexes.Count * minWidth)
            return null;

        var widths = needs.Select(need => new PdfColumnWidth(need, true)).ToList();

        if (textIndexes.Count > 0)
        {
            var shrunk = Shrink(textIndexes.Select(i => needs[i]).ToList(), availableWidth - tokenTotal, minWidth);

            for (var k = 0; k < textIndexes.Count; k++)
                widths[textIndexes[k]] = new PdfColumnWidth(shrunk[k], false);
        }

        return widths;
    }

    /// <summary>
    /// Fits the widths into <paramref name="space"/>: each gets <paramref name="minWidth"/> (or an equal
    /// share, when even that does not fit) and the rest is shared in proportion to what each asked above it.
    /// </summary>
    private static List<float> Shrink(IReadOnlyList<float> needs, float space, float minWidth)
    {
        var floor = Math.Min(minWidth, space / needs.Count);
        var extras = needs.Select(need => Math.Max(need - floor, 0)).ToList();
        var extraTotal = extras.Sum();
        var spare = space - (floor * needs.Count);

        return extras.Select(extra => floor + (extraTotal > 0 ? extra * spare / extraTotal : spare / needs.Count)).ToList();
    }

    /// <summary>Width in points of a text of the given width in ems, plus the cell padding.</summary>
    private static float Width(float ems, float fontSize, float cellPadding) =>
        (Math.Max(ems, 1) * fontSize * SafetyMargin) + (2 * cellPadding);

    /// <summary>
    /// Estimated width of a text in ems, by character class, close to the default font (Lato):
    /// capitals are the widest, then digits, lowercase, and spaces and punctuation.
    /// </summary>
    private static float Ems(string text)
    {
        float ems = 0;

        foreach (var c in text)
        {
            ems += c switch
            {
                'M' or 'W' or 'm' or 'w' => 0.85f,
                'I' or 'i' or 'l' or 'j' or '1' => 0.3f,
                _ when char.IsUpper(c) => 0.66f,
                _ when char.IsDigit(c) => 0.58f,
                _ when char.IsLower(c) => 0.52f,
                ' ' or '.' or ',' or ':' or ';' or '|' or '\'' => 0.27f,
                _ => 0.4f
            };
        }

        return ems;
    }

    private static string[] Words(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
}
