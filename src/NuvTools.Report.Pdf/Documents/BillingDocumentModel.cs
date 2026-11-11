namespace NuvTools.Report.Pdf.Documents;

/// <summary>
/// Everything a billing document prints — an invoice, a receipt or a credit note: the application decides
/// what it is called and fills it in; the layout is the package's.
/// </summary>
/// <param name="Title">What the document is, as printed at the top — <c>Invoice</c>, <c>Receipt</c>, <c>Credit note</c>.</param>
/// <param name="Number">Its number.</param>
/// <param name="IssuedOn">When it was issued.</param>
/// <param name="Issuer">Who issues it.</param>
/// <param name="Customer">Who it is issued to.</param>
/// <param name="CurrencyCode">ISO 4217; the amounts are written in it.</param>
/// <param name="Lines">What it charges or gives back.</param>
/// <param name="Total">Its total.</param>
/// <param name="CultureName">The culture dates and amounts are written in — <c>pt-BR</c>.</param>
/// <param name="Status">A stamp printed next to the title — <c>Paid</c> — when given.</param>
/// <param name="PeriodStart">The first day of the period it bills, when it bills one.</param>
/// <param name="PeriodEnd">The last day of that period.</param>
/// <param name="AmountPaid">What was paid of it, printed when given.</param>
/// <param name="AmountDue">What is still owed, printed when given.</param>
/// <param name="PaymentDescription">How it was paid — <c>Visa •••• 4242 on 10/11/2026</c> — when it was.</param>
/// <param name="Reference">Another document it refers to — the invoice a credit note credits — printed under the number.</param>
/// <param name="Notes">Free text printed after the totals.</param>
/// <param name="Labels">The fixed words, translated; English when not given.</param>
/// <param name="AccentColor">The colour of the title and the rules, as <c>#RRGGBB</c>.</param>
public record BillingDocumentModel(
    string Title,
    string Number,
    DateTimeOffset IssuedOn,
    BillingDocumentParty Issuer,
    BillingDocumentParty Customer,
    string CurrencyCode,
    IReadOnlyList<BillingDocumentLine> Lines,
    decimal Total,
    string CultureName = "en-US",
    string? Status = null,
    DateOnly? PeriodStart = null,
    DateOnly? PeriodEnd = null,
    decimal? AmountPaid = null,
    decimal? AmountDue = null,
    string? PaymentDescription = null,
    string? Reference = null,
    string? Notes = null,
    BillingDocumentLabels? Labels = null,
    string AccentColor = "#E96B20");
