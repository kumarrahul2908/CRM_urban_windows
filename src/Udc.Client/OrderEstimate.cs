namespace Udc.Client;

/// <summary>
/// Mirrors OrderService.computeTotals() in urban-dry-clean-crm-node exactly: subtotal,
/// discount, urgent charge as a percentage of the post-discount subtotal, then tax computed per
/// line on its proportional share of the resulting taxable base. Used by NewOrderWindow /
/// NewLaundryOrderWindow so the running total shown while building an order includes tax and the
/// urgent-level surcharge, not just the subtotal and discount - previously the only two pieces
/// computed client-side (see the README's Known gaps). Still labelled an estimate ("&#8776;") by
/// the caller: the server is the only source of truth once the order is actually submitted, and a
/// server-side discount cap (a counter user's permission-limited max discount) is not replicated
/// here.
/// </summary>
public static class OrderEstimate
{
    public sealed class Line
    {
        public decimal Subtotal { get; init; }
        public decimal TaxPercent { get; init; }
    }

    public sealed class Result
    {
        public decimal Subtotal { get; init; }
        public decimal DiscountAmount { get; init; }
        public decimal UrgentCharge { get; init; }
        public decimal TaxAmount { get; init; }
        public decimal GrandTotal { get; init; }
    }

    private static decimal Round2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    public static Result Compute(IReadOnlyList<Line> lines, string discountType, decimal discountValue, decimal urgentSurchargePercent, decimal deliveryCharge)
    {
        var subtotal = Round2(lines.Sum(l => l.Subtotal));
        var discountAmount = discountType == "Percent"
            ? Round2(subtotal * Math.Min(Math.Max(discountValue, 0m), 100m) / 100m)
            : Round2(Math.Min(Math.Max(discountValue, 0m), subtotal));
        var urgentCharge = Round2((subtotal - discountAmount) * urgentSurchargePercent / 100m);
        var taxableBase = Round2(subtotal - discountAmount + urgentCharge);

        var taxAmount = 0m;
        if (subtotal > 0)
        {
            foreach (var line in lines)
            {
                var share = line.Subtotal / subtotal;
                taxAmount += Round2(taxableBase * share * line.TaxPercent / 100m);
            }
        }
        taxAmount = Round2(taxAmount);

        return new Result
        {
            Subtotal = subtotal,
            DiscountAmount = discountAmount,
            UrgentCharge = urgentCharge,
            TaxAmount = taxAmount,
            GrandTotal = Round2(taxableBase + taxAmount + deliveryCharge),
        };
    }
}
