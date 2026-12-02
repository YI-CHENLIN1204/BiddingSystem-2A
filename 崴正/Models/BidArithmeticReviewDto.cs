namespace 崴正.Models;
public sealed record BidArithmeticReviewDto(string Status, string Reason, decimal? ExpectedAmount=null, decimal? Difference=null);
