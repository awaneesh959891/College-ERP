import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { PagedResponse } from '@core/models/pagination.model';
import {
  AssignStudentFeeRequest,
  BatchAssignCourseFeeRequest,
  ConcessionScholarshipScheme,
  CreateManualJournalEntryRequest,
  FeeInvoiceDetail,
  FeeInvoiceListItem,
  FeeReminderLog,
  FeeStructure,
  FinanceDashboard,
  FinancePayment,
  InitiateOnlinePaymentRequest,
  InstallmentPlanTemplate,
  InvoiceStatus,
  LedgerAccount,
  LedgerJournalEntry,
  OnlineCheckoutSession,
  OutstandingDueRow,
  PaymentChannel,
  PaymentReceipt,
  PaymentReconciliationSummary,
  PaymentRefund,
  PaymentStatus,
  RecordOfflinePaymentRequest,
  RefundRequestCommand,
  ReminderChannel,
  StudentConcessionAward,
  StudentFeeAssignment,
  TaxConfiguration,
  TrialBalance,
  UpsertConcessionSchemeRequest,
  UpsertFeeStructureRequest,
  UpsertInstallmentPlanRequest,
  UpsertTaxConfigurationRequest
} from './finance.models';

@Injectable({ providedIn: 'root' })
export class FinanceApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/finance`;

  private buildCollegeParams(collegeId?: string | null): HttpParams {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return params;
  }

  getDashboard(collegeId?: string | null): Observable<FinanceDashboard> {
    return this.http.get<FinanceDashboard>(`${this.baseUrl}/dashboard`, { params: this.buildCollegeParams(collegeId) });
  }

  getTaxes(collegeId?: string | null): Observable<TaxConfiguration[]> {
    return this.http.get<TaxConfiguration[]>(`${this.baseUrl}/taxes`, { params: this.buildCollegeParams(collegeId) });
  }

  upsertTax(request: UpsertTaxConfigurationRequest): Observable<TaxConfiguration> {
    return this.http.post<TaxConfiguration>(`${this.baseUrl}/taxes`, request);
  }

  getFeeStructures(collegeId?: string | null, courseId?: string | null): Observable<FeeStructure[]> {
    let params = this.buildCollegeParams(collegeId);
    if (courseId) params = params.set('courseId', courseId);
    return this.http.get<FeeStructure[]>(`${this.baseUrl}/fee-structures`, { params });
  }

  upsertFeeStructure(request: UpsertFeeStructureRequest): Observable<FeeStructure> {
    return this.http.post<FeeStructure>(`${this.baseUrl}/fee-structures`, request);
  }

  getInstallmentPlans(collegeId?: string | null): Observable<InstallmentPlanTemplate[]> {
    return this.http.get<InstallmentPlanTemplate[]>(`${this.baseUrl}/installment-plans`, {
      params: this.buildCollegeParams(collegeId)
    });
  }

  upsertInstallmentPlan(request: UpsertInstallmentPlanRequest): Observable<InstallmentPlanTemplate> {
    return this.http.post<InstallmentPlanTemplate>(`${this.baseUrl}/installment-plans`, request);
  }

  getConcessionSchemes(collegeId?: string | null): Observable<ConcessionScholarshipScheme[]> {
    return this.http.get<ConcessionScholarshipScheme[]>(`${this.baseUrl}/concession-schemes`, {
      params: this.buildCollegeParams(collegeId)
    });
  }

  upsertConcessionScheme(request: UpsertConcessionSchemeRequest): Observable<ConcessionScholarshipScheme> {
    return this.http.post<ConcessionScholarshipScheme>(`${this.baseUrl}/concession-schemes`, request);
  }

  getAssignments(collegeId?: string | null, studentId?: string | null): Observable<StudentFeeAssignment[]> {
    let params = this.buildCollegeParams(collegeId);
    if (studentId) params = params.set('studentId', studentId);
    return this.http.get<StudentFeeAssignment[]>(`${this.baseUrl}/assignments`, { params });
  }

  assignFee(request: AssignStudentFeeRequest): Observable<StudentFeeAssignment> {
    return this.http.post<StudentFeeAssignment>(`${this.baseUrl}/assignments`, request);
  }

  batchAssignCourseFee(
    request: BatchAssignCourseFeeRequest
  ): Observable<{ assignedCount: number; skippedExistingCount: number }> {
    return this.http.post<{ assignedCount: number; skippedExistingCount: number }>(
      `${this.baseUrl}/assignments/batch`,
      request
    );
  }

  awardConcession(
    assignmentId: string,
    body: { collegeId?: string | null; schemeId: string; justification?: string | null }
  ): Observable<StudentConcessionAward> {
    return this.http.post<StudentConcessionAward>(`${this.baseUrl}/assignments/${assignmentId}/concessions`, body);
  }

  applyOverdueLateFees(
    collegeId?: string | null
  ): Observable<{ invoicesEvaluated: number; invoicesUpdated: number; totalLateFeesAssessed: number }> {
    return this.http.post<{ invoicesEvaluated: number; invoicesUpdated: number; totalLateFeesAssessed: number }>(
      `${this.baseUrl}/late-fees/apply`,
      {},
      { params: this.buildCollegeParams(collegeId) }
    );
  }

  getInvoices(filter: {
    collegeId?: string | null;
    studentId?: string | null;
    status?: InvoiceStatus | null;
    search?: string;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<FeeInvoiceListItem>> {
    let params = this.buildCollegeParams(filter.collegeId);
    if (filter.studentId) params = params.set('studentId', filter.studentId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.pageNumber) params = params.set('pageNumber', filter.pageNumber);
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize);
    return this.http.get<PagedResponse<FeeInvoiceListItem>>(`${this.baseUrl}/invoices`, { params });
  }

  getInvoiceDetail(invoiceId: string, collegeId?: string | null): Observable<FeeInvoiceDetail> {
    return this.http.get<FeeInvoiceDetail>(`${this.baseUrl}/invoices/${invoiceId}`, {
      params: this.buildCollegeParams(collegeId)
    });
  }

  getPayments(filter: {
    collegeId?: string | null;
    status?: PaymentStatus | null;
    channel?: PaymentChannel | null;
    search?: string;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<FinancePayment>> {
    let params = this.buildCollegeParams(filter.collegeId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.channel) params = params.set('channel', filter.channel);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.pageNumber) params = params.set('pageNumber', filter.pageNumber);
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize);
    return this.http.get<PagedResponse<FinancePayment>>(`${this.baseUrl}/payments`, { params });
  }

  initiateOnlinePayment(request: InitiateOnlinePaymentRequest): Observable<OnlineCheckoutSession> {
    const headers = new HttpHeaders({ 'X-Idempotency-Key': request.idempotencyKey });
    return this.http.post<OnlineCheckoutSession>(`${this.baseUrl}/payments/online/initiate`, request, { headers });
  }

  recordOfflinePayment(request: RecordOfflinePaymentRequest): Observable<FinancePayment> {
    const headers = new HttpHeaders({ 'X-Idempotency-Key': request.idempotencyKey });
    return this.http.post<FinancePayment>(`${this.baseUrl}/payments/offline`, request, { headers });
  }

  verifyOfflinePayment(paymentId: string, body: { collegeId?: string | null; remarks?: string | null }): Observable<FinancePayment> {
    return this.http.post<FinancePayment>(`${this.baseUrl}/payments/${paymentId}/verify`, body);
  }

  getReceipt(paymentId: string, collegeId?: string | null): Observable<PaymentReceipt> {
    return this.http.get<PaymentReceipt>(`${this.baseUrl}/payments/${paymentId}/receipt`, {
      params: this.buildCollegeParams(collegeId)
    });
  }

  getRefunds(collegeId?: string | null): Observable<PaymentRefund[]> {
    return this.http.get<PaymentRefund[]>(`${this.baseUrl}/refunds`, { params: this.buildCollegeParams(collegeId) });
  }

  submitRefund(request: RefundRequestCommand): Observable<PaymentRefund> {
    return this.http.post<PaymentRefund>(`${this.baseUrl}/refunds`, request);
  }

  reviewRefund(
    refundId: string,
    body: { collegeId?: string | null; approve: boolean; reviewerNotes?: string | null }
  ): Observable<PaymentRefund> {
    return this.http.post<PaymentRefund>(`${this.baseUrl}/refunds/${refundId}/review`, body);
  }

  getOutstandingDues(filter: {
    collegeId?: string | null;
    overdueOnly?: boolean;
    search?: string;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<OutstandingDueRow>> {
    let params = this.buildCollegeParams(filter.collegeId);
    if (filter.overdueOnly) params = params.set('overdueOnly', 'true');
    if (filter.search) params = params.set('search', filter.search);
    if (filter.pageNumber) params = params.set('pageNumber', filter.pageNumber);
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize);
    return this.http.get<PagedResponse<OutstandingDueRow>>(`${this.baseUrl}/dues`, { params });
  }

  getReminderLogs(collegeId?: string | null): Observable<FeeReminderLog[]> {
    return this.http.get<FeeReminderLog[]>(`${this.baseUrl}/reminders`, {
      params: this.buildCollegeParams(collegeId)
    });
  }

  sendReminders(body: {
    collegeId?: string | null;
    invoiceIds: string[];
    channel: ReminderChannel;
    customSubject?: string | null;
    customMessage?: string | null;
  }): Observable<FeeReminderLog[]> {
    return this.http.post<FeeReminderLog[]>(`${this.baseUrl}/reminders/send`, body);
  }

  runReconciliation(body: { collegeId?: string | null; providerName?: string | null }): Observable<PaymentReconciliationSummary> {
    return this.http.post<PaymentReconciliationSummary>(`${this.baseUrl}/reconciliation/run`, body);
  }

  getLedgerAccounts(collegeId?: string | null): Observable<LedgerAccount[]> {
    return this.http.get<LedgerAccount[]>(`${this.baseUrl}/ledger/accounts`, {
      params: this.buildCollegeParams(collegeId)
    });
  }

  getTrialBalance(collegeId?: string | null): Observable<TrialBalance> {
    return this.http.get<TrialBalance>(`${this.baseUrl}/ledger/trial-balance`, {
      params: this.buildCollegeParams(collegeId)
    });
  }

  getJournalEntries(collegeId?: string | null): Observable<LedgerJournalEntry[]> {
    return this.http.get<LedgerJournalEntry[]>(`${this.baseUrl}/ledger/entries`, {
      params: this.buildCollegeParams(collegeId)
    });
  }

  createManualJournalEntry(request: CreateManualJournalEntryRequest): Observable<LedgerJournalEntry> {
    return this.http.post<LedgerJournalEntry>(`${this.baseUrl}/ledger/entries`, request);
  }

  exportAccounting(collegeId?: string | null, format: 'xlsx' | 'csv' = 'xlsx'): Observable<Blob> {
    const params = this.buildCollegeParams(collegeId).set('format', format);
    return this.http.get(`${this.baseUrl}/exports/accounting`, { params, responseType: 'blob' });
  }
}
