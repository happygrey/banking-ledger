namespace HappyGrey.BankLedger.Domain.Common;

/// <summary>
/// The ledger's closed set of supported currencies. FX conversion is explicitly out of scope
/// (see BRD §4), so this is a closed enum rather than a free-text ISO-4217 code.
/// </summary>
public enum Currency
{
    Usd = 0,
    Eur = 1,
    Gbp = 2,
}
