export type FeeComponentCategory =
  | 'Tuition'
  | 'Laboratory'
  | 'Library'
  | 'Examination'
  | 'Hostel'
  | 'Transport'
  | 'Development'
  | 'Registration'
  | 'Other';

export type TaxCalculationMode = 'Exclusive' | 'Inclusive';
export type DiscountType = 'Percentage' | 'FixedAmount';
export type ConcessionOrScholarshipKind = 'Concession' | 'Scholarship' | 'Grant' | 'Waiver';
export type LateFeeRuleType = 'None' | 'FlatOnce' | 'DailyFixed' | 'PercentageOfOverdue';
export type InvoiceStatus = 'Issued' | 'PartiallyPaid' | 'Paid' | 'Overdue' | 'Voided';
export type InstallmentStatus = 'Pending' | 'PartiallyPaid' | 'Paid' | 'Overdue';
export type PaymentChannel = 'OnlineGateway' | 'Cash' | 'BankTransfer' | 'Cheque' | 'Upi' | 'DemandDraft';
export type PaymentStatus = 'Initiated' | 'PendingVerification' | 'Verified' | 'Captured' | 'Failed' | 'Refunded' | 'PartiallyRefunded';
export type RefundStatus = 'PendingApproval' | 'Approved' | 'Processed' | 'Rejected';
export type LedgerAccountType = 'Asset' | 'Liability' | 'Equity' | 'Revenue' | 'Expense';
export type LedgerEntryDirection = 'Debit' | 'Credit';
export type ReconciliationStatus = 'Unreconciled' | 'Matched' | 'Discrepancy';
export type ReminderChannel = 'Email' | 'PortalNotice' | 'Both';

export interface TaxConfiguration {
  id: string;
  code: string;
  name: string;
  ratePercent: number;
  calculationMode: TaxCalculationMode;
  registrationNumber?: string | null;
  isDefault: boolean;
  isActive: boolean;
  description?: string | null;
}

export interface UpsertTaxConfigurationRequest {
  collegeId?: string | null;
  id?: string | null;
  code: string;
  name: string;
  ratePercent: number;
  calculationMode: TaxCalculationMode;
  registrationNumber?: string | null;
  isDefault: boolean;
  description?: string | null;
  isActive: boolean;
}

export interface FeeStructureLine {
  id: string;
  componentCode: string;
  componentName: string;
  category: FeeComponentCategory;
  amount: number;
  taxConfigurationId?: string | null;
  taxCode?: string | null;
  taxRatePercent?: number | null;
  isOptional: boolean;
  displayOrder: number;
}

export interface FeeStructure {
  id: string;
  code: string;
  name: string;
  courseId?: string | null;
  courseName?: string | null;
  branchId?: string | null;
  branchName?: string | null;
  academicYearId?: string | null;
  academicYearName?: string | null;
  semesterId?: string | null;
  semesterName?: string | null;
  currencyCode: string;
  dueDaysAfterAssignment: number;
  lateFeeGraceDays: number;
  lateFeeRuleType: LateFeeRuleType;
  lateFeeValue: number;
  lateFeeMaxCap?: number | null;
  totalBaseAmount: number;
  estimatedTaxAmount: number;
  totalScheduledAmount: number;
  isActive: boolean;
  description?: string | null;
  lines: FeeStructureLine[];
}

export interface FeeStructureLineInput {
  componentCode: string;
  componentName: string;
  category: FeeComponentCategory;
  amount: number;
  taxConfigurationId?: string | null;
  isOptional: boolean;
  displayOrder: number;
}

export interface UpsertFeeStructureRequest {
  collegeId?: string | null;
  id?: string | null;
  code: string;
  name: string;
  courseId?: string | null;
  branchId?: string | null;
  academicYearId?: string | null;
  semesterId?: string | null;
  currencyCode: string;
  dueDaysAfterAssignment: number;
  lateFeeGraceDays: number;
  lateFeeRuleType: LateFeeRuleType;
  lateFeeValue: number;
  lateFeeMaxCap?: number | null;
  description?: string | null;
  isActive: boolean;
  lines: FeeStructureLineInput[];
}

export interface InstallmentPlanTemplate {
  id: string;
  code: string;
  name: string;
  installmentCount: number;
  intervalDays: number;
  splitPercentagesCsv: string;
  isDefault: boolean;
  isActive: boolean;
  description?: string | null;
}

export interface UpsertInstallmentPlanRequest {
  collegeId?: string | null;
  id?: string | null;
  code: string;
  name: string;
  installmentCount: number;
  intervalDays: number;
  splitPercentagesCsv: string;
  isDefault: boolean;
  description?: string | null;
  isActive: boolean;
}

export interface ConcessionScholarshipScheme {
  id: string;
  code: string;
  name: string;
  kind: ConcessionOrScholarshipKind;
  discountType: DiscountType;
  discountValue: number;
  maxCapAmount?: number | null;
  sponsorName?: string | null;
  requiresApproval: boolean;
  isActive: boolean;
  description?: string | null;
}

export interface UpsertConcessionSchemeRequest {
  collegeId?: string | null;
  id?: string | null;
  code: string;
  name: string;
  kind: ConcessionOrScholarshipKind;
  discountType: DiscountType;
  discountValue: number;
  maxCapAmount?: number | null;
  sponsorName?: string | null;
  requiresApproval: boolean;
  description?: string | null;
  isActive: boolean;
}

export interface StudentFeeAssignment {
  id: string;
  assignmentCode: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  feeStructureId: string;
  feeStructureCode: string;
  feeStructureName: string;
  installmentPlanTemplateId?: string | null;
  installmentPlanName?: string | null;
  academicYearId?: string | null;
  academicYearName?: string | null;
  semesterId?: string | null;
  semesterName?: string | null;
  invoiceId?: string | null;
  invoiceNumber?: string | null;
  currencyCode: string;
  grossAmount: number;
  taxAmount: number;
  concessionAmount: number;
  lateFeeAmount: number;
  netPayableAmount: number;
  netCollectedAmount: number;
  balanceAmount: number;
  assignedDate: string;
  dueDate: string;
  notes?: string | null;
}

export interface AssignStudentFeeRequest {
  collegeId?: string | null;
  studentId: string;
  feeStructureId: string;
  installmentPlanTemplateId?: string | null;
  concessionSchemeId?: string | null;
  dueDate?: string | null;
  billingAddress?: string | null;
  notes?: string | null;
}

export interface BatchAssignCourseFeeRequest {
  collegeId?: string | null;
  feeStructureId: string;
  courseId: string;
  semesterId?: string | null;
  installmentPlanTemplateId?: string | null;
  dueDate?: string | null;
  notes?: string | null;
}

export interface StudentConcessionAward {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  studentFeeAssignmentId: string;
  schemeId: string;
  schemeName: string;
  kind: ConcessionOrScholarshipKind;
  discountAmount: number;
  awardedBy: string;
  awardedAtUtc: string;
  justification?: string | null;
}

export interface FeeInvoiceLine {
  id: string;
  componentCode: string;
  description: string;
  category: FeeComponentCategory;
  baseAmount: number;
  taxRatePercent: number;
  taxAmount: number;
  lineTotal: number;
}

export interface FeeInstallment {
  id: string;
  sequenceNumber: number;
  title: string;
  dueDate: string;
  scheduledAmount: number;
  paidAmount: number;
  lateFeeAmount: number;
  remainingAmount: number;
  status: InstallmentStatus;
}

export interface FeeInvoiceListItem {
  id: string;
  invoiceNumber: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  courseName?: string | null;
  semesterName?: string | null;
  currencyCode: string;
  issueDate: string;
  dueDate: string;
  subTotal: number;
  taxTotal: number;
  discountTotal: number;
  lateFeeTotal: number;
  grandTotal: number;
  netCollectedAmount: number;
  balanceAmount: number;
  status: InvoiceStatus;
}

export interface FeeInvoiceDetail {
  invoice: FeeInvoiceListItem;
  collegeName: string;
  studentEmail?: string | null;
  billingAddress?: string | null;
  notes?: string | null;
  lines: FeeInvoiceLine[];
  installments: FeeInstallment[];
  payments: FinancePayment[];
  concessions: StudentConcessionAward[];
}

export interface FinancePayment {
  id: string;
  paymentNumber: string;
  idempotencyKey: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  feeInvoiceId: string;
  invoiceNumber: string;
  feeInstallmentId?: string | null;
  channel: PaymentChannel;
  providerName: string;
  providerOrderId?: string | null;
  providerTransactionId?: string | null;
  paymentMethodSummary?: string | null;
  amount: number;
  refundedAmount: number;
  refundableAmount: number;
  currencyCode: string;
  status: PaymentStatus;
  receiptNumber?: string | null;
  verificationHash?: string | null;
  paidAtUtc?: string | null;
  verifiedBy?: string | null;
  verifiedAtUtc?: string | null;
  reconciliationStatus: ReconciliationStatus;
  reconciledAtUtc?: string | null;
  notes?: string | null;
}

export interface InitiateOnlinePaymentRequest {
  collegeId?: string | null;
  feeInvoiceId: string;
  feeInstallmentId?: string | null;
  amount: number;
  idempotencyKey: string;
  providerName?: string | null;
  returnUrl?: string | null;
  notes?: string | null;
}

export interface OnlineCheckoutSession {
  payment: FinancePayment;
  providerName: string;
  providerOrderId: string;
  checkoutUrl: string;
  expiresAtUtc: string;
  returnedFromIdempotencyCache: boolean;
}

export interface RecordOfflinePaymentRequest {
  collegeId?: string | null;
  feeInvoiceId: string;
  feeInstallmentId?: string | null;
  channel: PaymentChannel;
  amount: number;
  idempotencyKey: string;
  externalReference?: string | null;
  paymentMethodSummary?: string | null;
  paidAtUtc?: string | null;
  verifyImmediately: boolean;
  notes?: string | null;
}

export interface PaymentReceipt {
  paymentId: string;
  receiptNumber: string;
  paymentNumber: string;
  invoiceNumber: string;
  collegeName: string;
  studentIdNumber: string;
  studentName: string;
  courseName?: string | null;
  channel: PaymentChannel;
  providerName: string;
  providerTransactionId?: string | null;
  paymentMethodSummary?: string | null;
  amount: number;
  refundedAmount: number;
  currencyCode: string;
  paidAtUtc: string;
  verifiedBy?: string | null;
  verificationHash: string;
  invoiceLines: FeeInvoiceLine[];
}

export interface PaymentRefund {
  id: string;
  refundNumber: string;
  financePaymentId: string;
  paymentNumber: string;
  invoiceNumber: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  amount: number;
  currencyCode: string;
  reason: string;
  status: RefundStatus;
  requestedBy: string;
  requestedAtUtc: string;
  reviewedBy?: string | null;
  reviewedAtUtc?: string | null;
  reviewerNotes?: string | null;
  providerRefundReference?: string | null;
  processedAtUtc?: string | null;
}

export interface RefundRequestCommand {
  collegeId?: string | null;
  financePaymentId: string;
  amount: number;
  reason: string;
}

export interface OutstandingDueRow {
  invoiceId: string;
  invoiceNumber: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  email?: string | null;
  courseName?: string | null;
  issueDate: string;
  dueDate: string;
  daysOverdue: number;
  grandTotal: number;
  netCollectedAmount: number;
  balanceAmount: number;
  currencyCode: string;
  status: InvoiceStatus;
  lastReminderSentAtUtc?: string | null;
}

export interface FeeReminderLog {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  feeInvoiceId: string;
  invoiceNumber: string;
  channel: ReminderChannel;
  dueAmount: number;
  subject: string;
  sentBy: string;
  sentAtUtc: string;
  deliveryStatus: string;
}

export interface PaymentReconciliationSummary {
  executedAtUtc: string;
  totalChecked: number;
  matchedCount: number;
  discrepancyCount: number;
  pendingCount: number;
  items: {
    paymentId: string;
    paymentNumber: string;
    providerOrderId?: string | null;
    providerTransactionId?: string | null;
    recordedAmount: number;
    providerReportedAmount: number;
    recordedStatus: PaymentStatus;
    providerReportedStatus: string;
    reconciliationStatus: ReconciliationStatus;
    note: string;
  }[];
}

export interface LedgerAccount {
  id: string;
  accountCode: string;
  accountName: string;
  accountType: LedgerAccountType;
  isSystemAccount: boolean;
  isActive: boolean;
  debitTotal: number;
  creditTotal: number;
  netBalance: number;
}

export interface TrialBalance {
  collegeName: string;
  generatedAtUtc: string;
  totalDebit: number;
  totalCredit: number;
  isBalanced: boolean;
  accounts: LedgerAccount[];
}

export interface LedgerJournalEntry {
  id: string;
  journalNumber: string;
  entryDate: string;
  referenceType: string;
  referenceId?: string | null;
  description: string;
  totalDebit: number;
  totalCredit: number;
  postedBy: string;
  postedAtUtc: string;
  lines: {
    id: string;
    ledgerAccountId: string;
    accountCode: string;
    accountName: string;
    direction: LedgerEntryDirection;
    amount: number;
    narration?: string | null;
  }[];
}

export interface CreateManualJournalEntryRequest {
  collegeId?: string | null;
  entryDate: string;
  description: string;
  lines: {
    ledgerAccountId: string;
    direction: LedgerEntryDirection;
    amount: number;
    narration?: string | null;
  }[];
}

export interface FinanceDashboard {
  collegeId: string;
  collegeName: string;
  currencyCode: string;
  totalBilledAmount: number;
  totalCollectedNet: number;
  totalOutstandingAmount: number;
  totalOverdueAmount: number;
  totalConcessionsAwarded: number;
  totalRefundedAmount: number;
  collectionRatePercent: number;
  totalInvoicesCount: number;
  overdueInvoicesCount: number;
  pendingVerificationsCount: number;
  pendingRefundsCount: number;
  revenueTrend: {
    periodLabel: string;
    billedAmount: number;
    collectedAmount: number;
    refundedAmount: number;
  }[];
  channelBreakdown: {
    channelName: string;
    transactionCount: number;
    totalAmount: number;
  }[];
  recentPayments: FinancePayment[];
}
