export interface ArithmeticReview {
  status: string
  reason: string
  expectedAmount?: number | null
  difference?: number | null
}

export function arithmeticStatus(review?: ArithmeticReview | null): 'Consistent' | 'NeedsReview' | 'NotEvaluated' {
  return review?.status === 'Consistent' || review?.status === 'NeedsReview' ? review.status : 'NotEvaluated'
}
