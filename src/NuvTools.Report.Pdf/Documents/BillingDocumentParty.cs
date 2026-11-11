namespace NuvTools.Report.Pdf.Documents;

/// <summary>Who issues a billing document, or who it is issued to.</summary>
/// <param name="Name">The legal or display name.</param>
/// <param name="TaxId">The tax identifier as it should be printed, with its scheme — <c>CNPJ 12.345.678/0001-90</c>.</param>
/// <param name="AddressLines">The postal address, one printed line each.</param>
/// <param name="Email">Where to write to.</param>
/// <param name="Website">Printed under the issuer's name.</param>
public record BillingDocumentParty(
    string Name,
    string? TaxId = null,
    IReadOnlyList<string>? AddressLines = null,
    string? Email = null,
    string? Website = null);
