import { Injectable, inject, signal } from '@angular/core';
import {
  AdmissionApplicationDetail,
  AdmissionOfferLetter,
  AdmissionPayment
} from '@core/admissions/admissions.models';
import {
  ExamHallTicket,
  PrintableGradeCard,
  StudentTranscript
} from '@core/exams/exams.models';
import { FeeInvoiceDetail, PaymentReceipt } from '@core/finance/finance.models';
import { HrPayslipDto, PlacementOfferLetterDto } from '@core/hr-placement/hr-placement.models';
import { LmsCompletionCertificate } from '@core/lms/lms.models';
import { SubscriptionInvoiceDto } from '@core/saas-platform/saas-platform.models';
import { TenantContextService } from '@core/services/tenant-context.service';
import { VerifiableCertificateDto } from '@core/services-portal/services-portal.models';
import { StudentDetail, StudentIdCard } from '@core/students/students.models';
import {
  DocumentBranding,
  HallTicketRenderOptions,
  PortalFeeReceiptInput,
  buildAdmissionOfferLetterHtml,
  buildAdmissionPaymentReceiptHtml,
  buildBulkHallTicketsHtml,
  buildFeeInvoiceHtml,
  buildFeeReceiptHtml,
  buildGradeCardHtml,
  buildHallTicketHtml,
  buildLmsCertificateHtml,
  buildPayslipHtml,
  buildPlacementOfferLetterHtml,
  buildPortalFeeReceiptHtml,
  buildSaasSubscriptionInvoiceHtml,
  buildServiceCertificateHtml,
  buildStudentIdCardHtml,
  buildTranscriptHtml
} from './official-document.templates';

export interface OfficialDocumentPreviewRequest {
  title: string;
  subtitle: string;
  fileName: string;
  html: string;
}

@Injectable({ providedIn: 'root' })
export class OfficialDocumentService {
  private readonly tenantContext = inject(TenantContextService, { optional: true });
  private readonly activeDocSignal = signal<OfficialDocumentPreviewRequest | null>(null);

  readonly activeDocument = this.activeDocSignal.asReadonly();

  getBranding(overrides?: Partial<DocumentBranding>): DocumentBranding {
    const col = this.tenantContext?.activeCollege();
    const collegeId = overrides?.collegeId ?? col?.id ?? null;
    const hasLogo = overrides?.hasLogo ?? col?.hasLogo ?? false;
    const logoUrl =
      overrides?.logoUrl ??
      (hasLogo && collegeId ? `/api/v1/saas/colleges/${encodeURIComponent(collegeId)}/logo` : null);

    return {
      collegeId,
      collegeName: overrides?.collegeName || col?.name || 'CollegeERP Institution',
      collegeCode: overrides?.collegeCode ?? col?.code ?? null,
      city: overrides?.city ?? col?.city ?? null,
      country: overrides?.country ?? col?.country ?? 'India',
      email: overrides?.email ?? col?.primaryEmail ?? null,
      phone: overrides?.phone ?? null,
      primaryColor: overrides?.primaryColor ?? col?.primaryColor ?? '#0f766e',
      hasLogo,
      logoUrl
    };
  }

  openPreview(request: OfficialDocumentPreviewRequest): void {
    this.activeDocSignal.set(request);
  }

  close(): void {
    this.activeDocSignal.set(null);
  }

  openAdmissionOfferLetter(
    app: AdmissionApplicationDetail,
    offer: AdmissionOfferLetter,
    overrides?: Partial<DocumentBranding>
  ): void {
    const branding = this.getBranding({ collegeId: app.collegeId, collegeName: app.collegeName, ...overrides });
    this.openPreview({
      title: `Admission Offer Letter — ${offer.offerNumber}`,
      subtitle: `${app.firstName} ${app.lastName} · ${app.preferredCourseName}`,
      fileName: `Offer-Letter-${offer.offerNumber}.html`,
      html: buildAdmissionOfferLetterHtml(app, offer, branding)
    });
  }

  openAdmissionPaymentReceipt(
    app: AdmissionApplicationDetail,
    payment: AdmissionPayment,
    overrides?: Partial<DocumentBranding>
  ): void {
    const branding = this.getBranding({ collegeId: app.collegeId, collegeName: app.collegeName, ...overrides });
    this.openPreview({
      title: `Admission Receipt — ${payment.receiptNumber}`,
      subtitle: `${app.firstName} ${app.lastName} · ${payment.purpose}`,
      fileName: `Admission-Receipt-${payment.receiptNumber}.html`,
      html: buildAdmissionPaymentReceiptHtml(app, payment, branding)
    });
  }

  openFeeInvoice(detail: FeeInvoiceDetail, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding({ collegeName: detail.collegeName, ...overrides });
    this.openPreview({
      title: `Fee Invoice — ${detail.invoice.invoiceNumber}`,
      subtitle: `${detail.invoice.studentName} (${detail.invoice.studentIdNumber})`,
      fileName: `Fee-Invoice-${detail.invoice.invoiceNumber}.html`,
      html: buildFeeInvoiceHtml(detail, branding)
    });
  }

  openFeeReceipt(receipt: PaymentReceipt, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding({ collegeName: receipt.collegeName, ...overrides });
    this.openPreview({
      title: `Official Fee Receipt — ${receipt.receiptNumber}`,
      subtitle: `${receipt.studentName} · Invoice ${receipt.invoiceNumber}`,
      fileName: `Fee-Receipt-${receipt.receiptNumber}.html`,
      html: buildFeeReceiptHtml(receipt, branding)
    });
  }

  openPortalFeeReceipt(input: PortalFeeReceiptInput, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding(overrides);
    this.openPreview({
      title: `Fee Payment Receipt — ${input.receiptNumber}`,
      subtitle: `${input.studentName} (${input.studentIdNumber})`,
      fileName: `Fee-Receipt-${input.receiptNumber}.html`,
      html: buildPortalFeeReceiptHtml(input, branding)
    });
  }

  openHallTicket(
    ticket: ExamHallTicket,
    overrides?: Partial<DocumentBranding>,
    options?: HallTicketRenderOptions
  ): void {
    const branding = this.getBranding({
      collegeId: ticket.collegeId || undefined,
      collegeName: ticket.institutionName || undefined,
      hasLogo: ticket.institutionHasLogo,
      ...overrides
    });
    this.openPreview({
      title: `Examination Hall Ticket — ${ticket.ticketNumber}`,
      subtitle: `${ticket.studentName} (${ticket.studentIdNumber}) · ${ticket.examCycleName}`,
      fileName: `Hall-Ticket-${ticket.ticketNumber}.html`,
      html: buildHallTicketHtml(ticket, branding, {
        reprintDateUtc: new Date().toISOString(),
        ...options
      })
    });
  }

  openBulkHallTickets(
    tickets: ExamHallTicket[],
    cycleName: string,
    overrides?: Partial<DocumentBranding>,
    options?: HallTicketRenderOptions
  ): void {
    const first = tickets[0];
    const branding = this.getBranding({
      collegeId: first?.collegeId || undefined,
      collegeName: first?.institutionName || undefined,
      hasLogo: first?.institutionHasLogo,
      ...overrides
    });
    this.openPreview({
      title: `Bulk Hall Tickets (${tickets.length})`,
      subtitle: cycleName,
      fileName: `Hall-Tickets-${cycleName.replace(/[^a-zA-Z0-9]+/g, '-')}.html`,
      html: buildBulkHallTicketsHtml(tickets, branding, {
        reprintDateUtc: new Date().toISOString(),
        ...options
      })
    });
  }

  openGradeCard(
    card: PrintableGradeCard,
    student: { fullName: string; studentIdNumber: string; courseName: string; branchName?: string | null },
    overrides?: Partial<DocumentBranding>
  ): void {
    const branding = this.getBranding({ collegeName: card.collegeName, ...overrides });
    this.openPreview({
      title: `Official Grade Card — ${card.header.gradeCardNumber}`,
      subtitle: `${student.fullName} · ${card.header.semesterName}`,
      fileName: `Grade-Card-${card.header.gradeCardNumber}.html`,
      html: buildGradeCardHtml(card, student, branding)
    });
  }

  openTranscript(transcript: StudentTranscript, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding({ collegeName: transcript.collegeName, ...overrides });
    this.openPreview({
      title: `Official Academic Transcript — ${transcript.studentIdNumber}`,
      subtitle: `${transcript.fullName} · CGPA ${transcript.cumulativeGpa}`,
      fileName: `Transcript-${transcript.studentIdNumber}.html`,
      html: buildTranscriptHtml(transcript, branding)
    });
  }

  openPayslip(payslip: HrPayslipDto, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding(overrides);
    this.openPreview({
      title: `Employee Payslip — ${payslip.payslipNumber}`,
      subtitle: `${payslip.employeeName} (${payslip.year}-${String(payslip.month).padStart(2, '0')})`,
      fileName: `Payslip-${payslip.payslipNumber}.html`,
      html: buildPayslipHtml(payslip, branding)
    });
  }

  openPlacementOfferLetter(offer: PlacementOfferLetterDto, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding(overrides);
    this.openPreview({
      title: `Placement Offer Letter — ${offer.offerNumber}`,
      subtitle: `${offer.studentName} · ${offer.companyName} (${offer.jobTitle})`,
      fileName: `Placement-Offer-${offer.offerNumber}.html`,
      html: buildPlacementOfferLetterHtml(offer, branding)
    });
  }

  openServiceCertificate(cert: VerifiableCertificateDto, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding({ collegeName: cert.collegeName, ...overrides });
    this.openPreview({
      title: `${cert.certificateType} Certificate — ${cert.certificateNumber}`,
      subtitle: `${cert.studentFullName} (${cert.studentIdNumber})`,
      fileName: `Certificate-${cert.certificateNumber}.html`,
      html: buildServiceCertificateHtml(cert, branding)
    });
  }

  openStudentIdCard(
    student: StudentDetail,
    card: StudentIdCard,
    overrides?: Partial<DocumentBranding>
  ): void {
    const branding = this.getBranding({ collegeId: student.tenantId, ...overrides });
    this.openPreview({
      title: `Student ID Card — ${card.cardNumber}`,
      subtitle: `${student.fullName} (${student.studentIdNumber})`,
      fileName: `Student-ID-Card-${card.cardNumber}.html`,
      html: buildStudentIdCardHtml(student, card, branding)
    });
  }

  openLmsCertificate(cert: LmsCompletionCertificate, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding({ collegeName: cert.collegeName, ...overrides });
    this.openPreview({
      title: `Course Completion Certificate — ${cert.certificateNumber}`,
      subtitle: `${cert.studentName} · ${cert.courseCode}`,
      fileName: `LMS-Certificate-${cert.certificateNumber}.html`,
      html: buildLmsCertificateHtml(cert, branding)
    });
  }

  openSaasSubscriptionInvoice(inv: SubscriptionInvoiceDto, overrides?: Partial<DocumentBranding>): void {
    const branding = this.getBranding({ collegeId: inv.collegeId, ...overrides });
    this.openPreview({
      title: `SaaS Subscription Invoice — ${inv.invoiceNumber}`,
      subtitle: `${inv.planNameSnapshot} (${inv.billingCycle})`,
      fileName: `SaaS-Invoice-${inv.invoiceNumber}.html`,
      html: buildSaasSubscriptionInvoiceHtml(inv, branding)
    });
  }
}
