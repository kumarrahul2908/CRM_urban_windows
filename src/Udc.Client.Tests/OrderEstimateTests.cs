using Udc.Client;

namespace Udc.Client.Tests;

public class OrderEstimateTests
{
    private static OrderEstimate.Line L(decimal subtotal, decimal taxPercent = 0m) => new() { Subtotal = subtotal, TaxPercent = taxPercent };

    [Fact]
    public void EmptyCart_IsAllZeros_PlusDeliveryCharge()
    {
        var r = OrderEstimate.Compute(new List<OrderEstimate.Line>(), "Percent", 10m, 25m, 30m);

        Assert.Equal(0m, r.Subtotal);
        Assert.Equal(0m, r.DiscountAmount);
        Assert.Equal(0m, r.UrgentCharge);
        Assert.Equal(0m, r.TaxAmount);
        Assert.Equal(30m, r.GrandTotal);
    }

    [Fact]
    public void SubtotalOnly_NoDiscountUrgentOrTax_GrandTotalEqualsSubtotal()
    {
        var r = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(100m), L(50m) }, "Percent", 0m, 0m, 0m);

        Assert.Equal(150m, r.Subtotal);
        Assert.Equal(150m, r.GrandTotal);
    }

    [Fact]
    public void PercentDiscount_IsAppliedToSubtotal()
    {
        var r = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(200m) }, "Percent", 10m, 0m, 0m);

        Assert.Equal(20m, r.DiscountAmount);
        Assert.Equal(180m, r.GrandTotal);
    }

    [Fact]
    public void FlatDiscount_IsCappedAtSubtotal()
    {
        var r = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(80m) }, "Amount", 500m, 0m, 0m);

        Assert.Equal(80m, r.DiscountAmount);
        Assert.Equal(0m, r.GrandTotal);
    }

    [Fact]
    public void PercentDiscount_IsCappedAtOneHundredPercent_AndNegativeIsIgnored()
    {
        var capped = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(100m) }, "Percent", 250m, 0m, 0m);
        var negative = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(100m) }, "Percent", -5m, 0m, 0m);

        Assert.Equal(100m, capped.DiscountAmount);
        Assert.Equal(0m, negative.DiscountAmount);
        Assert.Equal(100m, negative.GrandTotal);
    }

    [Fact]
    public void UrgentCharge_IsPercentageOfThePostDiscountSubtotal()
    {
        // 200 - 10% (20) = 180; 25% urgent of 180 = 45; no tax -> 225
        var r = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(200m) }, "Percent", 10m, 25m, 0m);

        Assert.Equal(45m, r.UrgentCharge);
        Assert.Equal(225m, r.GrandTotal);
    }

    [Fact]
    public void Tax_IsComputedOnThePostDiscountPostUrgentTaxableBase()
    {
        // 200 - 10% (20) = 180; +25% urgent (45) = 225 taxable; 5% tax = 11.25; total 236.25
        var r = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(200m, 5m) }, "Percent", 10m, 25m, 0m);

        Assert.Equal(11.25m, r.TaxAmount);
        Assert.Equal(236.25m, r.GrandTotal);
    }

    [Fact]
    public void MixedTaxRates_AreSplitProportionallyByEachLinesShareOfSubtotal()
    {
        // 300 @ 5% + 100 @ 12%, 10% discount: subtotal 400, discount 40, taxable 360.
        // 300/400 of 360 = 270 -> 13.50 tax; 100/400 of 360 = 90 -> 10.80 tax; tax 24.30; total 384.30
        var r = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(300m, 5m), L(100m, 12m) }, "Percent", 10m, 0m, 0m);

        Assert.Equal(40m, r.DiscountAmount);
        Assert.Equal(24.30m, r.TaxAmount);
        Assert.Equal(384.30m, r.GrandTotal);
    }

    [Fact]
    public void DeliveryCharge_IsAddedAfterTax_AndIsNotTaxed()
    {
        // 100 @ 12% = 12 tax; + 50 delivery -> 162
        var r = OrderEstimate.Compute(new List<OrderEstimate.Line> { L(100m, 12m) }, "Percent", 0m, 0m, 50m);

        Assert.Equal(12m, r.TaxAmount);
        Assert.Equal(162m, r.GrandTotal);
    }
}
