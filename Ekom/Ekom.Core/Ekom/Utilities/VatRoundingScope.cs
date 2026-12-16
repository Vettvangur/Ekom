namespace Ekom.Utilities;

public enum VatRoundingScope
{
    /// <summary>VAT is rounded per unit, then multiplied by the quantity (default).</summary>
    PerUnit,
    /// <summary>VAT is rounded once on the line total.</summary>
    PerTotal,
    /// <summary>
    /// For ISK stores whose prices exclude VAT: the line net is rounded to 2 decimals (half away from zero),
    /// then the line VAT (net x rate) is rounded to whole ISK with VatCalcRounding, once per line
    /// (left unrounded when VatCalcRounding is None).
    /// Other currencies, and stores whose prices include VAT, calculate as PerTotal.
    /// </summary>
    PerLineVat,
}
