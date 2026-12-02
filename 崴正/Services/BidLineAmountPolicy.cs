namespace 崴正.Services
{
    // Price amount provenance: explicit source amount (including signed adjustments and zero)
    // is distinct from a missing amount. This does not certify accounting intent or anomaly status.
    public static class BidLineAmountPolicy
    {
        public static decimal? Resolve(decimal? amount, decimal? quantity, decimal? unitPrice)
        {
            if (amount.HasValue) return amount.Value;
            if (quantity is > 0 && unitPrice is > 0) return quantity.Value * unitPrice.Value;
            return null;
        }
    }
}
