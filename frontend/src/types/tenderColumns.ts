export interface TenderRowClassification {
  rowNumber: number
  rowToken: string
  majorCategory: string
  quantityDecision?: string
  detailDecision?: string
}
export interface TenderColumnSelection {
  sheetName: string
  headerRow: number
  nameColumn: number
  unitColumn: number
  quantityColumn: number
  priceColumn: number
  amountColumn: number
  codeColumn: number
  specColumn: number
  majorColumn: number
  noteColumn: number
  rowClassifications?: TenderRowClassification[]
}
