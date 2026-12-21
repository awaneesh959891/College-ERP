import {
  AdmissionApplicationDetail,
  AdmissionOfferLetter,
  AdmissionPayment
} from '@core/admissions/admissions.models';
import {
  ExamHallTicket,
  HallTicketSettings,
  HallTicketTemplateKind,
  PrintableGradeCard,
  StudentTranscript
} from '@core/exams/exams.models';
import { FeeInvoiceDetail, PaymentReceipt } from '@core/finance/finance.models';
import { HrPayslipDto, PlacementOfferLetterDto } from '@core/hr-placement/hr-placement.models';
import { LmsCompletionCertificate } from '@core/lms/lms.models';
import { SubscriptionInvoiceDto } from '@core/saas-platform/saas-platform.models';
import { VerifiableCertificateDto } from '@core/services-portal/services-portal.models';
import { StudentDetail, StudentIdCard } from '@core/students/students.models';
import { formatInr } from '@shared/pipes/inr-currency.pipe';
import {
  amountToIndianRupeesWords,
  escapeHtml,
  formatDocDate,
  formatDocDateTime,
  renderQrSvgString
} from './indian-rupees-words.util';

export interface DocumentBranding {
  collegeId?: string | null;
  collegeName: string;
  collegeCode?: string | null;
  city?: string | null;
  country?: string | null;
  email?: string | null;
  phone?: string | null;
  primaryColor?: string | null;
  hasLogo?: boolean;
  logoUrl?: string | null;
}

export interface PortalFeeReceiptInput {
  receiptNumber: string;
  referenceNumber: string;
  studentName: string;
  studentIdNumber: string;
  courseName?: string | null;
  feeTitle: string;
  channelOrMethod: string;
  amount: number;
  currencyCode: string;
  paidAtUtc: string;
  status: string;
}

function getBrandAccent(branding: DocumentBranding): string {
  const candidate = (branding.primaryColor || '').trim();
  return /^#[0-9a-fA-F]{3,8}$/.test(candidate) ? candidate : '#0f766e';
}

function getCollegeInitials(branding: DocumentBranding): string {
  const code = (branding.collegeCode || '').trim();
  if (code) return code.slice(0, 4).toUpperCase();
  const words = (branding.collegeName || 'CE').trim().split(/\s+/).filter(Boolean);
  return words.slice(0, 2).map((w) => w[0]).join('').toUpperCase() || 'CE';
}

function renderCrestHtml(branding: DocumentBranding): string {
  const accent = getBrandAccent(branding);
  const initials = escapeHtml(getCollegeInitials(branding));
  if (branding.logoUrl) {
    return `
      <div class="doc-crest" style="border-color:${accent}33;">
        <img src="${escapeHtml(branding.logoUrl)}" alt="${escapeHtml(branding.collegeName)} logo"
             onerror="this.style.display='none';this.nextElementSibling.style.display='flex';" />
        <div class="doc-crest-fallback" style="display:none;background:${accent};">${initials}</div>
      </div>`;
  }
  return `<div class="doc-crest-fallback" style="background:${accent};">${initials}</div>`;
}

function renderLetterhead(
  branding: DocumentBranding,
  docCategory: string,
  docNumber: string,
  issuedDateLabel: string,
  statusLabel?: string,
  statusTone: 'success' | 'info' | 'warning' | 'danger' = 'info'
): string {
  const location = [branding.city, branding.country].filter(Boolean).join(', ');
  const contact = [branding.email, branding.phone].filter(Boolean).join(' · ');
  const badgeHtml = statusLabel
    ? `<span class="doc-pill doc-pill-${statusTone}">${escapeHtml(statusLabel)}</span>`
    : '';

  return `
    <header class="doc-header">
      <div class="doc-brand">
        ${renderCrestHtml(branding)}
        <div>
          <div class="doc-college-name">${escapeHtml(branding.collegeName)}</div>
          ${location ? `<div class="doc-college-meta">${escapeHtml(location)}</div>` : ''}
          ${contact ? `<div class="doc-college-meta">${escapeHtml(contact)}</div>` : ''}
        </div>
      </div>
      <div class="doc-meta-right">
        <div class="doc-kicker">${escapeHtml(docCategory)}</div>
        <div class="doc-number">${escapeHtml(docNumber)}</div>
        <div class="doc-date">Issued: ${escapeHtml(issuedDateLabel)}</div>
        ${badgeHtml}
      </div>
    </header>`;
}

function renderQrVerificationFooter(
  qrPayload: string,
  caption: string,
  hashOrRef: string,
  leftSignTitle: string,
  rightSignTitle: string,
  leftSignName?: string | null
): string {
  const qrSvg = renderQrSvgString(qrPayload, 84);
  return `
    <footer class="doc-footer">
      <div class="doc-qr-box">
        <div class="doc-qr-svg">${qrSvg}</div>
        <div class="doc-qr-meta">
          <div class="doc-qr-title">${escapeHtml(caption)}</div>
          <div class="doc-qr-hash">${escapeHtml(hashOrRef)}</div>
          <div class="doc-qr-note">Computer-generated official institution record. Scan QR to verify authenticity.</div>
        </div>
      </div>
      <div class="doc-signatures">
        <div class="doc-sig-block">
          <div class="doc-sig-line"></div>
          ${leftSignName ? `<div class="doc-sig-name">${escapeHtml(leftSignName)}</div>` : ''}
          <div class="doc-sig-role">${escapeHtml(leftSignTitle)}</div>
        </div>
        <div class="doc-sig-block">
          <div class="doc-sig-seal">OFFICIAL SEAL</div>
          <div class="doc-sig-line"></div>
          <div class="doc-sig-role">${escapeHtml(rightSignTitle)}</div>
        </div>
      </div>
    </footer>`;
}

function wrapA4Document(
  title: string,
  branding: DocumentBranding,
  bodyHtml: string,
  options?: { landscape?: boolean; extraCss?: string; multiPage?: boolean }
): string {
  const accent = getBrandAccent(branding);
  const orientation = options?.landscape ? 'landscape' : 'portrait';
  const pageWidth = options?.landscape ? '297mm' : '210mm';
  const pageMinHeight = options?.landscape ? '210mm' : '297mm';

  return `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>${escapeHtml(title)}</title>
  <style>
    @page {
      size: A4 ${orientation};
      margin: 0;
    }
    * { box-sizing: border-box; }
    html, body {
      margin: 0;
      padding: 0;
      background: #e2e8f0;
      color: #0f172a;
      font-family: "Segoe UI", "Inter", -apple-system, BlinkMacSystemFont, Arial, sans-serif;
      -webkit-print-color-adjust: exact !important;
      print-color-adjust: exact !important;
      font-size: 11.5px;
      line-height: 1.48;
    }
    .sheet-stack {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 18px;
      padding: 18px;
    }
    .sheet {
      position: relative;
      width: ${pageWidth};
      min-height: ${pageMinHeight};
      background: #ffffff;
      padding: 14mm 16mm;
      box-shadow: 0 12px 34px rgba(15, 23, 42, 0.14);
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      overflow: hidden;
      page-break-after: always;
      break-after: page;
    }
    .sheet:last-child {
      page-break-after: auto;
      break-after: auto;
    }
    .sheet-top-bar {
      position: absolute;
      top: 0; left: 0; right: 0;
      height: 5px;
      background: linear-gradient(90deg, ${accent}, #0f2942);
    }
    .sheet-watermark {
      position: absolute;
      top: 50%;
      left: 50%;
      transform: translate(-50%, -50%) rotate(-30deg);
      font-size: 56px;
      font-weight: 800;
      letter-spacing: 8px;
      color: rgba(15, 23, 42, 0.032);
      pointer-events: none;
      white-space: nowrap;
      user-select: none;
    }
    .doc-content {
      position: relative;
      z-index: 1;
      flex: 1;
    }
    .doc-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 16px;
      padding-bottom: 12px;
      border-bottom: 2px solid ${accent};
      margin-bottom: 16px;
    }
    .doc-brand {
      display: flex;
      align-items: center;
      gap: 12px;
    }
    .doc-crest {
      width: 54px;
      height: 54px;
      border-radius: 10px;
      border: 1px solid #cbd5e1;
      display: flex;
      align-items: center;
      justify-content: center;
      overflow: hidden;
      background: #ffffff;
      flex-shrink: 0;
    }
    .doc-crest img {
      width: 100%;
      height: 100%;
      object-fit: contain;
    }
    .doc-crest-fallback {
      width: 52px;
      height: 52px;
      border-radius: 10px;
      color: #ffffff;
      font-weight: 800;
      font-size: 16px;
      letter-spacing: 0.5px;
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }
    .doc-college-name {
      font-size: 17px;
      font-weight: 800;
      color: #0f172a;
      letter-spacing: -0.01em;
    }
    .doc-college-meta {
      font-size: 10.5px;
      color: #475569;
      margin-top: 1px;
    }
    .doc-meta-right {
      text-align: right;
      flex-shrink: 0;
    }
    .doc-kicker {
      font-size: 10px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.12em;
      color: ${accent};
    }
    .doc-number {
      font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
      font-size: 13px;
      font-weight: 700;
      color: #0f172a;
      margin-top: 2px;
    }
    .doc-date {
      font-size: 10.5px;
      color: #475569;
      margin-top: 2px;
    }
    .doc-pill {
      display: inline-block;
      margin-top: 5px;
      padding: 2px 9px;
      border-radius: 999px;
      font-size: 9.5px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.06em;
    }
    .doc-pill-success { background: #dcfce7; color: #166534; border: 1px solid #86efac; }
    .doc-pill-info { background: #e0f2fe; color: #075985; border: 1px solid #7dd3fc; }
    .doc-pill-warning { background: #fef3c7; color: #92400e; border: 1px solid #fcd34d; }
    .doc-pill-danger { background: #fee2e2; color: #991b1b; border: 1px solid #fca5a5; }
    .doc-title-banner {
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-left: 4px solid ${accent};
      border-radius: 8px;
      padding: 10px 14px;
      margin-bottom: 14px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 12px;
    }
    .doc-title-banner h1 {
      margin: 0;
      font-size: 15px;
      font-weight: 800;
      color: #0f172a;
    }
    .doc-title-banner p {
      margin: 2px 0 0;
      font-size: 10.5px;
      color: #475569;
    }
    .info-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 10px;
      margin-bottom: 14px;
    }
    .info-grid-3 {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 10px;
      margin-bottom: 14px;
    }
    .info-card {
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 10px 12px;
      background: #ffffff;
    }
    .info-card-title {
      font-size: 9.5px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.08em;
      color: #64748b;
      margin-bottom: 5px;
    }
    .kv-row {
      display: flex;
      justify-content: space-between;
      gap: 8px;
      padding: 2px 0;
      font-size: 11px;
    }
    .kv-label { color: #64748b; }
    .kv-val { font-weight: 600; color: #0f172a; text-align: right; }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace; }
    table.doc-table {
      width: 100%;
      border-collapse: collapse;
      margin-bottom: 14px;
      font-size: 11px;
    }
    table.doc-table th {
      background: #0f2942;
      color: #ffffff;
      text-align: left;
      padding: 7px 9px;
      font-size: 10px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }
    table.doc-table td {
      padding: 7px 9px;
      border-bottom: 1px solid #e2e8f0;
      vertical-align: top;
    }
    table.doc-table tbody tr:nth-child(even) {
      background: #f8fafc;
    }
    .text-right { text-align: right !important; }
    .text-center { text-align: center !important; }
    .totals-box {
      margin-left: auto;
      width: 300px;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      padding: 10px 12px;
      background: #f8fafc;
    }
    .totals-row {
      display: flex;
      justify-content: space-between;
      padding: 3px 0;
      font-size: 11px;
    }
    .totals-row.grand {
      border-top: 1.5px solid #94a3b8;
      margin-top: 5px;
      padding-top: 6px;
      font-size: 13px;
      font-weight: 800;
      color: ${accent};
    }
    .words-banner {
      margin-top: 12px;
      padding: 8px 12px;
      border-radius: 7px;
      background: #f0fdfa;
      border: 1px solid #99f6e4;
      font-size: 11px;
    }
    .letter-body {
      font-family: Georgia, "Times New Roman", serif;
      font-size: 12.5px;
      line-height: 1.65;
      color: #1e293b;
      white-space: pre-wrap;
      padding: 14px 16px;
      border-radius: 8px;
      border: 1px solid #e2e8f0;
      background: #ffffff;
      margin-bottom: 14px;
    }
    .stamp-verified {
      display: inline-block;
      border: 2.5px solid #16a34a;
      color: #15803d;
      padding: 4px 12px;
      border-radius: 6px;
      font-weight: 800;
      font-size: 11px;
      letter-spacing: 0.14em;
      text-transform: uppercase;
      transform: rotate(-4deg);
    }
    .doc-footer {
      position: relative;
      z-index: 1;
      margin-top: 18px;
      padding-top: 12px;
      border-top: 1.5px solid #cbd5e1;
      display: flex;
      justify-content: space-between;
      align-items: flex-end;
      gap: 16px;
    }
    .doc-qr-box {
      display: flex;
      align-items: center;
      gap: 10px;
      max-width: 60%;
    }
    .doc-qr-svg {
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      padding: 3px;
      background: #ffffff;
      line-height: 0;
      flex-shrink: 0;
    }
    .doc-qr-title { font-size: 10.5px; font-weight: 700; color: #0f172a; }
    .doc-qr-hash { font-family: ui-monospace, Menlo, monospace; font-size: 9px; color: #475569; word-break: break-all; margin-top: 2px; }
    .doc-qr-note { font-size: 9px; color: #64748b; margin-top: 3px; }
    .doc-signatures {
      display: flex;
      gap: 24px;
      align-items: flex-end;
    }
    .doc-sig-block {
      text-align: center;
      min-width: 118px;
    }
    .doc-sig-seal {
      display: inline-block;
      border: 1.5px dashed ${accent};
      color: ${accent};
      border-radius: 999px;
      padding: 4px 10px;
      font-size: 8.5px;
      font-weight: 800;
      letter-spacing: 0.1em;
      margin-bottom: 10px;
    }
    .doc-sig-line {
      border-top: 1px solid #475569;
      margin-bottom: 4px;
    }
    .doc-sig-name { font-size: 10px; font-weight: 700; color: #0f172a; }
    .doc-sig-role { font-size: 9.5px; color: #475569; font-weight: 600; }
    .notes-box {
      border: 1px dashed #cbd5e1;
      border-radius: 8px;
      padding: 9px 12px;
      font-size: 10.5px;
      color: #475569;
      background: #fafafa;
      margin-top: 10px;
    }
    .notes-box ul { margin: 4px 0 0 16px; padding: 0; }
    ${options?.extraCss ?? ''}
    @media print {
      html, body { background: #ffffff !important; }
      .sheet-stack { padding: 0; gap: 0; }
      .sheet { box-shadow: none !important; margin: 0 !important; }
    }
  </style>
</head>
<body>
  <div class="sheet-stack">
    ${options?.multiPage ? bodyHtml : `<section class="sheet"><div class="sheet-top-bar"></div><div class="sheet-watermark">${escapeHtml(getCollegeInitials(branding))}</div><div class="doc-content">${bodyHtml}</div></section>`}
  </div>
</body>
</html>`;
}

// 1. ADMISSION OFFER LETTER
export function buildAdmissionOfferLetterHtml(
  app: AdmissionApplicationDetail,
  offer: AdmissionOfferLetter,
  branding: DocumentBranding
): string {
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: app.collegeName || branding.collegeName };
  const fullName = `${app.firstName} ${app.lastName}`.trim();
  const statusTone = offer.status === 'Accepted' ? 'success' : offer.status === 'Declined' ? 'danger' : 'info';

  const body = `
    ${renderLetterhead(effectiveBrand, 'Official Admission Offer', offer.offerNumber, formatDocDate(offer.issuedAtUtc), offer.status, statusTone)}
    <div class="doc-title-banner">
      <div>
        <h1>${escapeHtml(offer.subjectLine)}</h1>
        <p>${escapeHtml(app.admissionCycleTitle)} · Application #${escapeHtml(app.applicationNumber)}</p>
      </div>
      <div class="mono" style="font-size:11px;font-weight:700;">Valid Until: ${escapeHtml(formatDocDate(offer.validUntilUtc))}</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Candidate Details</div>
        <div class="kv-row"><span class="kv-label">Applicant Name</span><span class="kv-val">${escapeHtml(fullName)}</span></div>
        <div class="kv-row"><span class="kv-label">Application No.</span><span class="kv-val mono">${escapeHtml(app.applicationNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Email / Phone</span><span class="kv-val">${escapeHtml(app.email)} · ${escapeHtml(app.phoneNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Address</span><span class="kv-val">${escapeHtml([app.city, app.state, app.country].filter(Boolean).join(', '))}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Program & Seat Allocation</div>
        <div class="kv-row"><span class="kv-label">Offered Program</span><span class="kv-val">${escapeHtml(app.seatAllocation?.courseName || app.preferredCourseName)}</span></div>
        <div class="kv-row"><span class="kv-label">Specialization</span><span class="kv-val">${escapeHtml(app.seatAllocation?.branchName || app.preferredBranchName || 'General')}</span></div>
        <div class="kv-row"><span class="kv-label">Allotted Category</span><span class="kv-val">${escapeHtml(app.seatAllocation?.allocatedCategory || app.category)}</span></div>
        <div class="kv-row"><span class="kv-label">Merit Rank</span><span class="kv-val mono">${app.seatAllocation?.meritRankSnapshot ? `#${app.seatAllocation.meritRankSnapshot}` : app.meritRank ? `#${app.meritRank}` : 'Merit Qualified'}</span></div>
      </div>
    </div>

    <div class="letter-body">${escapeHtml(offer.renderedBody)}</div>

    <div class="words-banner">
      <strong>Tuition & Enrollment Fee Summary:</strong> ${escapeHtml(offer.tuitionFeeSummary)}
      ${app.requiredAdmissionFee > 0 ? ` · Required Seat Acceptance Deposit: <strong>${escapeHtml(formatInr(app.requiredAdmissionFee, app.currencyCode))}</strong> (${escapeHtml(amountToIndianRupeesWords(app.requiredAdmissionFee))})` : ''}
    </div>

    <div class="notes-box">
      <strong>Enrollment Terms & Verification Instructions:</strong>
      <ul>
        <li>Acceptance of this provisional offer must be recorded before <strong>${escapeHtml(formatDocDate(offer.validUntilUtc))}</strong>.</li>
        <li>Original qualifying marksheets, transfer certificate, and category proof are verified at campus reporting.</li>
      </ul>
    </div>
    ${renderQrVerificationFooter(
      `ADMISSION-OFFER|${offer.offerNumber}|${app.applicationNumber}|${app.collegeName}`,
      `Offer Ref: ${offer.offerNumber}`,
      `Application: ${app.applicationNumber} · Cycle: ${app.admissionCycleTitle}`,
      'Admissions Chairperson',
      'Registrar / Principal'
    )}`;

  return wrapA4Document(`Offer Letter - ${offer.offerNumber}`, effectiveBrand, body);
}

// 2. ADMISSION PAYMENT RECEIPT
export function buildAdmissionPaymentReceiptHtml(
  app: AdmissionApplicationDetail,
  payment: AdmissionPayment,
  branding: DocumentBranding
): string {
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: app.collegeName || branding.collegeName };
  const fullName = `${app.firstName} ${app.lastName}`.trim();
  const body = `
    ${renderLetterhead(effectiveBrand, 'Admissions Fee Receipt', payment.receiptNumber, formatDocDateTime(payment.paidAtUtc), payment.status, payment.status === 'Paid' ? 'success' : 'warning')}
    <div class="doc-title-banner">
      <div>
        <h1>Official Admission Payment Receipt</h1>
        <p>${escapeHtml(app.admissionCycleTitle)} · Application #${escapeHtml(app.applicationNumber)}</p>
      </div>
      <div class="stamp-verified">${escapeHtml(payment.status)}</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Received From</div>
        <div class="kv-row"><span class="kv-label">Applicant</span><span class="kv-val">${escapeHtml(fullName)}</span></div>
        <div class="kv-row"><span class="kv-label">Application #</span><span class="kv-val mono">${escapeHtml(app.applicationNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Program</span><span class="kv-val">${escapeHtml(app.preferredCourseName)}</span></div>
        <div class="kv-row"><span class="kv-label">Contact</span><span class="kv-val">${escapeHtml(app.email)}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Transaction Metadata</div>
        <div class="kv-row"><span class="kv-label">Receipt No.</span><span class="kv-val mono">${escapeHtml(payment.receiptNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Payment Method</span><span class="kv-val">${escapeHtml(payment.paymentMethod)}</span></div>
        <div class="kv-row"><span class="kv-label">Transaction Ref</span><span class="kv-val mono">${escapeHtml(payment.transactionReference)}</span></div>
        <div class="kv-row"><span class="kv-label">Paid On</span><span class="kv-val">${escapeHtml(formatDocDateTime(payment.paidAtUtc))}</span></div>
      </div>
    </div>

    <table class="doc-table">
      <thead>
        <tr>
          <th>#</th>
          <th>Fee Description</th>
          <th>Application / Purpose</th>
          <th class="text-right">Amount (${escapeHtml(payment.currencyCode || 'INR')})</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td>1</td>
          <td><strong>${escapeHtml(payment.purpose)}</strong></td>
          <td>${escapeHtml(app.preferredCourseName)} (${escapeHtml(app.applicationNumber)})</td>
          <td class="text-right mono"><strong>${escapeHtml(formatInr(payment.amount, payment.currencyCode))}</strong></td>
        </tr>
      </tbody>
    </table>

    <div class="totals-box">
      <div class="totals-row grand">
        <span>Total Received</span>
        <span class="mono">${escapeHtml(formatInr(payment.amount, payment.currencyCode))}</span>
      </div>
    </div>
    <div class="words-banner"><strong>Amount in Words:</strong> ${escapeHtml(amountToIndianRupeesWords(payment.amount))}</div>
    ${renderQrVerificationFooter(
      `ADM-RECEIPT|${payment.receiptNumber}|${payment.transactionReference}|${payment.amount}`,
      `Receipt: ${payment.receiptNumber}`,
      `Txn Ref: ${payment.transactionReference}`,
      'Admissions Accounts Desk',
      'Authorized Signatory'
    )}`;

  return wrapA4Document(`Admission Receipt - ${payment.receiptNumber}`, effectiveBrand, body);
}

// 3. FINANCE FEE INVOICE
export function buildFeeInvoiceHtml(detail: FeeInvoiceDetail, branding: DocumentBranding): string {
  const inv = detail.invoice;
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: detail.collegeName || branding.collegeName };
  const tone = inv.status === 'Paid' ? 'success' : inv.status === 'Overdue' ? 'danger' : 'warning';

  const lineRows = detail.lines
    .map(
      (ln, idx) => `
      <tr>
        <td>${idx + 1}</td>
        <td><strong>${escapeHtml(ln.description)}</strong><div style="font-size:9.5px;color:#64748b;">${escapeHtml(ln.componentCode)} · ${escapeHtml(ln.category)}${ln.taxRatePercent > 0 ? ` · Tax ${ln.taxRatePercent}%` : ''}</div></td>
        <td class="text-right mono">${escapeHtml(formatInr(ln.baseAmount, inv.currencyCode))}</td>
        <td class="text-right mono">${escapeHtml(formatInr(ln.taxAmount, inv.currencyCode))}</td>
        <td class="text-right mono"><strong>${escapeHtml(formatInr(ln.lineTotal, inv.currencyCode))}</strong></td>
      </tr>`
    )
    .join('');

  const installmentRows = detail.installments.length
    ? `
      <h3 style="font-size:11px;text-transform:uppercase;letter-spacing:0.06em;color:#475569;margin:10px 0 6px;">Installment Schedule</h3>
      <table class="doc-table">
        <thead><tr><th>#</th><th>Installment</th><th>Due Date</th><th class="text-right">Scheduled</th><th class="text-right">Paid</th><th class="text-right">Remaining</th><th>Status</th></tr></thead>
        <tbody>
          ${detail.installments
            .map(
              (ins) => `
            <tr>
              <td>${ins.sequenceNumber}</td>
              <td>${escapeHtml(ins.title)}</td>
              <td class="mono">${escapeHtml(formatDocDate(ins.dueDate))}</td>
              <td class="text-right mono">${escapeHtml(formatInr(ins.scheduledAmount, inv.currencyCode))}</td>
              <td class="text-right mono">${escapeHtml(formatInr(ins.paidAmount, inv.currencyCode))}</td>
              <td class="text-right mono">${escapeHtml(formatInr(ins.remainingAmount, inv.currencyCode))}</td>
              <td>${escapeHtml(ins.status)}</td>
            </tr>`
            )
            .join('')}
        </tbody>
      </table>`
    : '';

  const body = `
    ${renderLetterhead(effectiveBrand, 'Tax / Fee Invoice', inv.invoiceNumber, formatDocDate(inv.issueDate), inv.status, tone)}
    <div class="doc-title-banner">
      <div>
        <h1>Student Fee Demand Invoice</h1>
        <p>${escapeHtml([inv.courseName, inv.semesterName].filter(Boolean).join(' · ') || 'Academic Fee Billing')}</p>
      </div>
      <div class="mono" style="font-size:11px;font-weight:700;">Due Date: ${escapeHtml(formatDocDate(inv.dueDate))}</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Billed Student</div>
        <div class="kv-row"><span class="kv-label">Student Name</span><span class="kv-val">${escapeHtml(inv.studentName)}</span></div>
        <div class="kv-row"><span class="kv-label">Student ID</span><span class="kv-val mono">${escapeHtml(inv.studentIdNumber)}</span></div>
        ${detail.studentEmail ? `<div class="kv-row"><span class="kv-label">Email</span><span class="kv-val">${escapeHtml(detail.studentEmail)}</span></div>` : ''}
        ${detail.billingAddress ? `<div class="kv-row"><span class="kv-label">Address</span><span class="kv-val">${escapeHtml(detail.billingAddress)}</span></div>` : ''}
      </div>
      <div class="info-card">
        <div class="info-card-title">Invoice Summary</div>
        <div class="kv-row"><span class="kv-label">Invoice Number</span><span class="kv-val mono">${escapeHtml(inv.invoiceNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Issue Date</span><span class="kv-val">${escapeHtml(formatDocDate(inv.issueDate))}</span></div>
        <div class="kv-row"><span class="kv-label">Payment Due Date</span><span class="kv-val">${escapeHtml(formatDocDate(inv.dueDate))}</span></div>
        <div class="kv-row"><span class="kv-label">Currency</span><span class="kv-val mono">${escapeHtml(inv.currencyCode || 'INR')}</span></div>
      </div>
    </div>

    <table class="doc-table">
      <thead>
        <tr>
          <th>#</th>
          <th>Fee Component</th>
          <th class="text-right">Base</th>
          <th class="text-right">Tax</th>
          <th class="text-right">Line Total</th>
        </tr>
      </thead>
      <tbody>${lineRows}</tbody>
    </table>

    <div class="totals-box">
      <div class="totals-row"><span>Subtotal</span><span class="mono">${escapeHtml(formatInr(inv.subTotal, inv.currencyCode))}</span></div>
      <div class="totals-row"><span>Applicable Taxes</span><span class="mono">${escapeHtml(formatInr(inv.taxTotal, inv.currencyCode))}</span></div>
      <div class="totals-row"><span>Scholarships / Concessions</span><span class="mono">-${escapeHtml(formatInr(inv.discountTotal, inv.currencyCode))}</span></div>
      ${inv.lateFeeTotal > 0 ? `<div class="totals-row"><span>Late Fee</span><span class="mono">${escapeHtml(formatInr(inv.lateFeeTotal, inv.currencyCode))}</span></div>` : ''}
      <div class="totals-row"><span>Grand Total</span><span class="mono"><strong>${escapeHtml(formatInr(inv.grandTotal, inv.currencyCode))}</strong></span></div>
      <div class="totals-row"><span>Net Collected</span><span class="mono" style="color:#15803d;">-${escapeHtml(formatInr(inv.netCollectedAmount, inv.currencyCode))}</span></div>
      <div class="totals-row grand"><span>Balance Payable</span><span class="mono">${escapeHtml(formatInr(inv.balanceAmount, inv.currencyCode))}</span></div>
    </div>

    <div class="words-banner">
      <strong>Total Billed in Words:</strong> ${escapeHtml(amountToIndianRupeesWords(inv.grandTotal))}
    </div>
    ${installmentRows}
    ${detail.notes ? `<div class="notes-box"><strong>Notes:</strong> ${escapeHtml(detail.notes)}</div>` : ''}
    ${renderQrVerificationFooter(
      `FEE-INVOICE|${inv.invoiceNumber}|${inv.studentIdNumber}|${inv.grandTotal}`,
      `Invoice: ${inv.invoiceNumber}`,
      `Student ID: ${inv.studentIdNumber} · Balance: ${formatInr(inv.balanceAmount, inv.currencyCode)}`,
      'Accounts Officer',
      'Chief Finance Officer'
    )}`;

  return wrapA4Document(`Invoice - ${inv.invoiceNumber}`, effectiveBrand, body);
}

// 4. FINANCE PAYMENT RECEIPT
export function buildFeeReceiptHtml(receipt: PaymentReceipt, branding: DocumentBranding): string {
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: receipt.collegeName || branding.collegeName };
  const lineRows = (receipt.invoiceLines || [])
    .map(
      (ln, idx) => `
      <tr>
        <td>${idx + 1}</td>
        <td><strong>${escapeHtml(ln.description)}</strong> <span style="font-size:9.5px;color:#64748b;">(${escapeHtml(ln.componentCode)})</span></td>
        <td class="text-right mono">${escapeHtml(formatInr(ln.baseAmount, receipt.currencyCode))}</td>
        <td class="text-right mono">${escapeHtml(formatInr(ln.taxAmount, receipt.currencyCode))}</td>
        <td class="text-right mono"><strong>${escapeHtml(formatInr(ln.lineTotal, receipt.currencyCode))}</strong></td>
      </tr>`
    )
    .join('');

  const netPaid = Math.max(0, receipt.amount - receipt.refundedAmount);
  const body = `
    ${renderLetterhead(effectiveBrand, 'Official Fee Receipt', receipt.receiptNumber, formatDocDateTime(receipt.paidAtUtc), 'VERIFIED / PAID', 'success')}
    <div class="doc-title-banner">
      <div>
        <h1>Student Fee Payment Receipt</h1>
        <p>${escapeHtml(receipt.courseName || 'Academic Fee Settlement')} · Invoice #${escapeHtml(receipt.invoiceNumber)}</p>
      </div>
      <div class="stamp-verified">PAID IN INR</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Student Particulars</div>
        <div class="kv-row"><span class="kv-label">Student Name</span><span class="kv-val">${escapeHtml(receipt.studentName)}</span></div>
        <div class="kv-row"><span class="kv-label">Student ID</span><span class="kv-val mono">${escapeHtml(receipt.studentIdNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Course</span><span class="kv-val">${escapeHtml(receipt.courseName || 'Enrolled Program')}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Payment Verification</div>
        <div class="kv-row"><span class="kv-label">Payment Number</span><span class="kv-val mono">${escapeHtml(receipt.paymentNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Channel / Provider</span><span class="kv-val">${escapeHtml(receipt.channel)} · ${escapeHtml(receipt.providerName)}</span></div>
        ${receipt.providerTransactionId ? `<div class="kv-row"><span class="kv-label">Gateway / UTR Ref</span><span class="kv-val mono">${escapeHtml(receipt.providerTransactionId)}</span></div>` : ''}
        <div class="kv-row"><span class="kv-label">Method</span><span class="kv-val">${escapeHtml(receipt.paymentMethodSummary || receipt.channel)}</span></div>
      </div>
    </div>

    ${
      lineRows
        ? `<table class="doc-table">
            <thead><tr><th>#</th><th>Fee Component</th><th class="text-right">Base</th><th class="text-right">Tax</th><th class="text-right">Line Total</th></tr></thead>
            <tbody>${lineRows}</tbody>
          </table>`
        : ''
    }

    <div class="totals-box">
      <div class="totals-row"><span>Gross Payment Received</span><span class="mono">${escapeHtml(formatInr(receipt.amount, receipt.currencyCode))}</span></div>
      ${receipt.refundedAmount > 0 ? `<div class="totals-row"><span>Refunded Amount</span><span class="mono">-${escapeHtml(formatInr(receipt.refundedAmount, receipt.currencyCode))}</span></div>` : ''}
      <div class="totals-row grand"><span>Net Paid</span><span class="mono">${escapeHtml(formatInr(netPaid, receipt.currencyCode))}</span></div>
    </div>

    <div class="words-banner"><strong>Amount in Words:</strong> ${escapeHtml(amountToIndianRupeesWords(netPaid))}</div>
    ${renderQrVerificationFooter(
      `FIN-RECEIPT|${receipt.receiptNumber}|${receipt.invoiceNumber}|${receipt.verificationHash}`,
      `Receipt: ${receipt.receiptNumber}`,
      `SHA-256: ${receipt.verificationHash}`,
      'Cashier / Accounts Desk',
      'Finance Controller',
      receipt.verifiedBy
    )}`;

  return wrapA4Document(`Fee Receipt - ${receipt.receiptNumber}`, effectiveBrand, body);
}

// 5. PORTAL FEE RECEIPT (STUDENT & PARENT PORTALS)
export function buildPortalFeeReceiptHtml(input: PortalFeeReceiptInput, branding: DocumentBranding): string {
  const body = `
    ${renderLetterhead(branding, 'Official Fee Receipt', input.receiptNumber, formatDocDateTime(input.paidAtUtc), input.status || 'Paid', 'success')}
    <div class="doc-title-banner">
      <div>
        <h1>Student Fee Payment Receipt</h1>
        <p>${escapeHtml(input.courseName || 'Academic Fee Payment')}</p>
      </div>
      <div class="stamp-verified">VERIFIED</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Student Information</div>
        <div class="kv-row"><span class="kv-label">Student Name</span><span class="kv-val">${escapeHtml(input.studentName)}</span></div>
        <div class="kv-row"><span class="kv-label">Student ID</span><span class="kv-val mono">${escapeHtml(input.studentIdNumber)}</span></div>
        ${input.courseName ? `<div class="kv-row"><span class="kv-label">Program</span><span class="kv-val">${escapeHtml(input.courseName)}</span></div>` : ''}
      </div>
      <div class="info-card">
        <div class="info-card-title">Payment Details</div>
        <div class="kv-row"><span class="kv-label">Receipt Number</span><span class="kv-val mono">${escapeHtml(input.receiptNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Reference No.</span><span class="kv-val mono">${escapeHtml(input.referenceNumber || '—')}</span></div>
        <div class="kv-row"><span class="kv-label">Payment Mode</span><span class="kv-val">${escapeHtml(input.channelOrMethod)}</span></div>
        <div class="kv-row"><span class="kv-label">Paid On</span><span class="kv-val">${escapeHtml(formatDocDateTime(input.paidAtUtc))}</span></div>
      </div>
    </div>

    <table class="doc-table">
      <thead><tr><th>#</th><th>Fee Particulars</th><th>Mode</th><th class="text-right">Amount</th></tr></thead>
      <tbody>
        <tr>
          <td>1</td>
          <td><strong>${escapeHtml(input.feeTitle)}</strong></td>
          <td>${escapeHtml(input.channelOrMethod)}</td>
          <td class="text-right mono"><strong>${escapeHtml(formatInr(input.amount, input.currencyCode))}</strong></td>
        </tr>
      </tbody>
    </table>

    <div class="totals-box">
      <div class="totals-row grand"><span>Total Received</span><span class="mono">${escapeHtml(formatInr(input.amount, input.currencyCode))}</span></div>
    </div>
    <div class="words-banner"><strong>Amount in Words:</strong> ${escapeHtml(amountToIndianRupeesWords(input.amount))}</div>
    ${renderQrVerificationFooter(
      `PORTAL-RECEIPT|${input.receiptNumber}|${input.referenceNumber}|${input.amount}`,
      `Receipt: ${input.receiptNumber}`,
      `Ref: ${input.referenceNumber || input.receiptNumber}`,
      'Accounts Department',
      'Authorized Signatory'
    )}`;

  return wrapA4Document(`Fee Receipt - ${input.receiptNumber}`, branding, body);
}

export const DEFAULT_HALL_TICKET_SETTINGS: HallTicketSettings = {
  showInstitutionLogo: true,
  showStudentPhoto: true,
  showStudentSignature: true,
  showAttendance: true,
  showEligibilityStatus: true,
  showExamCentre: true,
  showReportingTime: true,
  showQRCode: true,
  showVerificationReference: true,
  showFullHash: false,
  showInvigilatorSignature: true,
  showHODSignature: false,
  showControllerSignature: true,
  showOfficialSeal: true,
  showWatermark: true,
  controllerTitle: 'Controller of Examinations'
};

export interface HallTicketRenderOptions {
  template?: HallTicketTemplateKind;
  settings?: Partial<HallTicketSettings>;
  verificationBaseUrl?: string;
  reprintDateUtc?: string;
}

function parseTimeMinutes(timeValue: string | null | undefined): number | null {
  if (!timeValue) return null;
  const trimmed = timeValue.trim();
  const match = trimmed.match(/^(\d{1,2}):(\d{2})(?::\d{2})?(?:\s*(AM|PM))?$/i);
  if (!match) return null;
  let hours = Number(match[1]);
  const minutes = Number(match[2]);
  const meridiem = match[3]?.toUpperCase();
  if (meridiem === 'PM' && hours < 12) hours += 12;
  if (meridiem === 'AM' && hours === 12) hours = 0;
  return hours * 60 + minutes;
}

function formatMinutes12h(totalMinutes: number): string {
  const normalized = ((totalMinutes % 1440) + 1440) % 1440;
  const hours24 = Math.floor(normalized / 60);
  const mins = normalized % 60;
  const meridiem = hours24 >= 12 ? 'PM' : 'AM';
  const hours12 = hours24 % 12 || 12;
  return `${String(hours12).padStart(2, '0')}:${String(mins).padStart(2, '0')} ${meridiem}`;
}

export function formatExamTime12h(timeValue: string | null | undefined): string {
  const mins = parseTimeMinutes(timeValue);
  return mins === null ? (timeValue || 'TBA') : formatMinutes12h(mins);
}

export function computeReportingTime(startTime: string | null | undefined, priorMinutes = 30): string {
  const mins = parseTimeMinutes(startTime);
  return mins === null ? `${priorMinutes} min before exam` : formatMinutes12h(mins - priorMinutes);
}

export function computeExamDuration(startTime: string | null | undefined, endTime: string | null | undefined): string {
  const s = parseTimeMinutes(startTime);
  const e = parseTimeMinutes(endTime);
  if (s === null || e === null || e <= s) return '3 Hours';
  const diff = e - s;
  const h = Math.floor(diff / 60);
  const m = diff % 60;
  if (m === 0) return `${h} ${h === 1 ? 'Hour' : 'Hours'}`;
  return `${h}h ${m}m`;
}

// 6. EXAMINATION HALL TICKET / ADMIT CARD (Configurable 3-Template A4 Engine)
function buildHallTicketSheetInnerHtml(
  ticket: ExamHallTicket,
  branding: DocumentBranding,
  options?: HallTicketRenderOptions
): { innerHtml: string; sheetTitle: string; effectiveBrand: DocumentBranding; showWatermark: boolean } {
  const template: HallTicketTemplateKind = options?.template ?? 'standard';
  const cfg: HallTicketSettings = { ...DEFAULT_HALL_TICKET_SETTINGS, ...(options?.settings ?? {}) };

  const institutionName = ticket.institutionName || branding.collegeName;
  const effectiveBrand: DocumentBranding = {
    ...branding,
    collegeId: ticket.collegeId || branding.collegeId,
    collegeName: institutionName,
    hasLogo: ticket.institutionHasLogo ?? branding.hasLogo,
    logoUrl:
      branding.logoUrl ||
      ((ticket.institutionHasLogo ?? branding.hasLogo) && (ticket.collegeId || branding.collegeId)
        ? `/api/v1/saas/colleges/${encodeURIComponent(ticket.collegeId || branding.collegeId || '')}/logo`
        : null)
  };
  const accent = getBrandAccent(effectiveBrand);

  const origin =
    options?.verificationBaseUrl?.replace(/\/$/, '') ||
    (typeof window !== 'undefined' && window.location?.origin ? window.location.origin : 'https://portal.collegeerp.edu');
  const verifyUrl = `${origin}/verify-hall-ticket/${encodeURIComponent(ticket.ticketNumber)}`;
  const verificationRef =
    ticket.verificationReference ||
    (ticket.verificationHash ? `VER-${ticket.verificationHash.slice(0, 12).toUpperCase()}` : 'VER-RECORD');

  const slotsToRender =
    template === 'practical' && ticket.scheduleSlots.some((s) => s.isPracticalExam)
      ? ticket.scheduleSlots.filter((s) => s.isPracticalExam)
      : ticket.scheduleSlots;

  const firstSlot = slotsToRender[0] ?? ticket.scheduleSlots[0];
  const reportingTimeLabel = firstSlot ? computeReportingTime(firstSlot.startTime, 30) : '30 min before start';
  const durationLabel = firstSlot ? computeExamDuration(firstSlot.startTime, firstSlot.endTime) : '3 Hours';
  const sessionLabel =
    ticket.examSessionLabel ||
    (firstSlot?.examDate
      ? new Date(`${firstSlot.examDate}T00:00:00`).toLocaleDateString('en-IN', { month: 'long', year: 'numeric' })
      : ticket.examCycleName);
  const examTypeLabel = ticket.examTypeName || (template === 'practical' ? 'Practical Examination' : template === 'entrance' ? 'Entrance Examination' : 'End-Semester Examination');

  const headingByTemplate: Record<HallTicketTemplateKind, string> = {
    standard: 'EXAMINATION HALL TICKET',
    practical: 'PRACTICAL EXAMINATION HALL TICKET',
    entrance: 'ENTRANCE EXAMINATION ADMIT CARD'
  };

  const seatBySlot = new Map(ticket.seatAssignments.map((s) => [s.examScheduleSlotId, s]));
  const colSpan = cfg.showInvigilatorSignature ? 6 : 5;
  const scheduleRows =
    slotsToRender.length > 0
      ? slotsToRender
          .map((sl) => {
            const seat = seatBySlot.get(sl.id);
            const timeRange = `${formatExamTime12h(sl.startTime)} – ${formatExamTime12h(sl.endTime)}`;
            const slotDur = computeExamDuration(sl.startTime, sl.endTime);
            return `
            <tr>
              <td class="mono" style="white-space:nowrap;">${escapeHtml(formatDocDate(sl.examDate))}</td>
              <td class="mono" style="white-space:nowrap;">${escapeHtml(timeRange)}<div style="font-size:9px;color:#64748b;">${escapeHtml(slotDur)}</div></td>
              <td><strong>${escapeHtml(sl.subjectCode)}</strong>: ${escapeHtml(sl.subjectName)}${sl.isPracticalExam ? ' <span class="doc-pill doc-pill-info" style="margin:0 0 0 4px;">Practical</span>' : ''}</td>
              <td>${escapeHtml(seat?.roomLabel || ticket.examCentreCode || 'TBA')}</td>
              <td class="mono"><strong>${escapeHtml(seat?.seatNumber || 'TBA')}</strong></td>
              ${cfg.showInvigilatorSignature ? '<td style="min-width:82px;"></td>' : ''}
            </tr>`;
          })
          .join('')
      : ticket.seatAssignments
          .map(
            (seat) => `
            <tr>
              <td class="mono">As per Schedule</td>
              <td class="mono">10:00 AM – 01:00 PM</td>
              <td><strong>${escapeHtml(seat.subjectName)}</strong></td>
              <td>${escapeHtml(seat.roomLabel)}</td>
              <td class="mono"><strong>${escapeHtml(seat.seatNumber)}</strong></td>
              ${cfg.showInvigilatorSignature ? '<td style="min-width:82px;"></td>' : ''}
            </tr>`
          )
          .join('');

  const docVersion = ticket.documentVersion ?? 1;
  const issuedDate = formatDocDate(ticket.issuedAtUtc);
  const originalDate = ticket.originalIssuedAtUtc ? formatDocDate(ticket.originalIssuedAtUtc) : issuedDate;
  const reprintDate = options?.reprintDateUtc ? formatDocDate(options.reprintDateUtc) : null;
  const showReprintLine = reprintDate && reprintDate !== issuedDate;

  let statusLabel = 'ELIGIBLE';
  let statusTone: 'success' | 'info' | 'warning' | 'danger' = 'success';
  if (ticket.isRevoked) {
    statusLabel = 'REVOKED';
    statusTone = 'danger';
  } else if (!ticket.isEligible) {
    statusLabel = 'WITHHELD';
    statusTone = 'danger';
  } else if (ticket.isPostExamIssue) {
    statusLabel = 'HISTORICAL COPY';
    statusTone = 'warning';
  }

  const addressText = ticket.institutionAddress || [effectiveBrand.city, effectiveBrand.country].filter(Boolean).join(', ');
  const affiliationText = ticket.universityAffiliation ? `Affiliated to: ${ticket.universityAffiliation}` : '';

  const initials =
    ticket.studentName
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((w) => w[0] || '')
      .join('')
      .toUpperCase() || 'ST';

  const photoHtml = cfg.showStudentPhoto
    ? ticket.studentPhotoUrl
      ? `<div style="width:92px;height:102px;border:1px solid #cbd5e1;border-radius:6px;overflow:hidden;background:#f8fafc;display:flex;align-items:center;justify-content:center;">
           <img src="${escapeHtml(ticket.studentPhotoUrl)}" alt="${escapeHtml(ticket.studentName)}" style="width:100%;height:100%;object-fit:cover;"
                onerror="this.style.display='none';this.nextElementSibling.style.display='flex';" />
           <div style="display:none;width:100%;height:100%;align-items:center;justify-content:center;background:#e2e8f0;color:#334155;font-weight:800;font-size:20px;">${escapeHtml(initials)}</div>
         </div>`
      : `<div style="width:92px;height:102px;border:1px solid #cbd5e1;border-radius:6px;background:linear-gradient(135deg,#f1f5f9,#e2e8f0);display:flex;flex-direction:column;align-items:center;justify-content:center;color:#334155;">
           <div style="font-size:22px;font-weight:800;letter-spacing:1px;">${escapeHtml(initials)}</div>
           <div style="font-size:8px;color:#64748b;margin-top:2px;text-transform:uppercase;">Student Photo</div>
         </div>`
    : '';

  const instructionsByTemplate: Record<HallTicketTemplateKind, string[]> = {
    standard: [
      'Carry this printed Hall Ticket along with a valid Institutional Student ID Card to the examination hall.',
      `Report to the examination centre at least 30 minutes prior to commencement (${reportingTimeLabel}).`,
      'Mobile phones, smartwatches, programmable calculators, and unauthorized electronic devices are strictly prohibited.',
      'Follow all instructions issued by the Chief Superintendent and Invigilators inside the examination hall.',
      'Candidates must occupy only their allotted seats as printed against each paper.',
      'Any unfair means or malpractice will lead to strict disciplinary action under institutional examination rules.',
      'Verify subject dates, examination centre, and reporting time carefully before each sitting.'
    ],
    practical: [
      'Carry this Practical Hall Ticket, valid Student ID Card, and certified Laboratory Record / Journal.',
      `Report to the allotted laboratory at least 30 minutes before session start (${reportingTimeLabel}).`,
      'Wear prescribed laboratory safety attire and follow equipment handling instructions strictly.',
      'Personal storage media (USB drives) and unauthorized wireless devices are prohibited unless permitted by examiners.',
      'Viva voce and practical execution attendance must be signed by the assigned Lab Invigilator.'
    ],
    entrance: [
      'Carry this Entrance Admit Card along with an original Government-issued Photo ID proof.',
      `Gates close 15 minutes before test start; report by ${reportingTimeLabel}.`,
      'Electronic gadgets, smartwatches, and rough paper from outside are strictly prohibited inside the test centre.',
      'Rough sheets provided at the examination hall must be returned to the invigilator before leaving.',
      'Admission remains provisional subject to original document verification and eligibility compliance.'
    ]
  };

  const centreDisplay = [ticket.examCentreCode, ticket.examCentreAddress].filter(Boolean).join(' · ');

  const headerHtml = `
    <header class="doc-header">
      <div class="doc-brand">
        ${cfg.showInstitutionLogo ? renderCrestHtml(effectiveBrand) : ''}
        <div>
          <div class="doc-college-name">${escapeHtml(institutionName)}</div>
          ${addressText ? `<div class="doc-college-meta">${escapeHtml(addressText)}</div>` : ''}
          ${affiliationText ? `<div class="doc-college-meta" style="font-weight:600;color:#334155;">${escapeHtml(affiliationText)}</div>` : ''}
        </div>
      </div>
      <div class="doc-meta-right">
        <div class="doc-kicker">Version ${docVersion} · ${escapeHtml(examTypeLabel)}</div>
        <div class="doc-number">${escapeHtml(ticket.ticketNumber)}</div>
        <div class="doc-date">Issued: ${escapeHtml(issuedDate)}${docVersion > 1 ? ` (Orig: ${escapeHtml(originalDate)})` : ''}</div>
        ${showReprintLine ? `<div class="doc-date">Reprinted: ${escapeHtml(reprintDate)}</div>` : ''}
        ${cfg.showEligibilityStatus ? `<span class="doc-pill doc-pill-${statusTone}">${escapeHtml(statusLabel)}</span>` : ''}
      </div>
    </header>`;

  const rightCardHtml =
    cfg.showStudentPhoto || cfg.showStudentSignature
      ? `<div class="info-card" style="width:128px;display:flex;flex-direction:column;justify-content:space-between;align-items:center;text-align:center;flex-shrink:0;">
          ${photoHtml}
          ${cfg.showStudentSignature ? `<div style="width:100%;border-top:1px solid #94a3b8;padding-top:4px;font-size:9px;color:#475569;margin-top:8px;">Candidate Signature</div>` : ''}
        </div>`
      : '';

  const footerSignaturesHtml = `
    <div class="doc-signatures">
      ${cfg.showHODSignature ? `<div class="doc-sig-block"><div class="doc-sig-line"></div><div class="doc-sig-role">Head of Department</div></div>` : ''}
      ${cfg.showControllerSignature ? `
        <div class="doc-sig-block">
          ${cfg.showOfficialSeal ? '<div class="doc-sig-seal">OFFICIAL SEAL</div>' : ''}
          <div style="font-size:8.5px;color:${accent};font-weight:700;margin-bottom:4px;letter-spacing:0.04em;">DIGITALLY VERIFIED</div>
          <div class="doc-sig-line"></div>
          <div class="doc-sig-role">${escapeHtml(cfg.controllerTitle)}</div>
        </div>` : ''}
    </div>`;

  const footerLeftHtml = cfg.showQRCode
    ? `<div class="doc-qr-box">
        <div class="doc-qr-svg">${renderQrSvgString(verifyUrl, 80)}</div>
        <div class="doc-qr-meta">
          <div class="doc-qr-title">Hall Ticket: ${escapeHtml(ticket.ticketNumber)} (v${docVersion})</div>
          ${cfg.showVerificationReference ? `<div class="doc-qr-hash">Ref: <strong>${escapeHtml(verificationRef)}</strong></div>` : ''}
          ${cfg.showFullHash ? `<div class="doc-qr-hash">SHA-256: ${escapeHtml(ticket.verificationHash)}</div>` : ''}
          <div class="doc-qr-note">Verify online: ${escapeHtml(verifyUrl)}</div>
        </div>
      </div>`
    : `<div class="doc-qr-meta">
        <div class="doc-qr-title">Hall Ticket: ${escapeHtml(ticket.ticketNumber)} (v${docVersion})</div>
        ${cfg.showVerificationReference ? `<div class="doc-qr-hash">Ref: ${escapeHtml(verificationRef)}</div>` : ''}
      </div>`;

  const innerHtml = `
    ${headerHtml}
    <div class="doc-title-banner">
      <div>
        <h1>${escapeHtml(headingByTemplate[template])}</h1>
        <p>${escapeHtml(examTypeLabel)}, ${escapeHtml(sessionLabel)} · ${escapeHtml(ticket.examCycleName)}</p>
      </div>
      <div class="mono" style="font-size:10.5px;font-weight:700;text-align:right;">
        <div>Duration: ${escapeHtml(durationLabel)}</div>
        ${cfg.showReportingTime ? `<div style="color:#475569;font-weight:600;">Report By: ${escapeHtml(reportingTimeLabel)}</div>` : ''}
      </div>
    </div>

    ${ticket.isRevoked ? `<div style="padding:8px 12px;margin-bottom:10px;border-radius:7px;background:#fee2e2;border:1px solid #fca5a5;color:#991b1b;font-size:11px;font-weight:700;">NOTICE: THIS HALL TICKET HAS BEEN REVOKED${ticket.ineligibilityReason ? ` — ${escapeHtml(ticket.ineligibilityReason)}` : ''}.</div>` : ''}
    ${!ticket.isRevoked && ticket.isPostExamIssue ? `<div style="padding:7px 12px;margin-bottom:10px;border-radius:7px;background:#fef3c7;border:1px solid #fcd34d;color:#92400e;font-size:10.5px;font-weight:600;">HISTORICAL / POST-EXAM RECORD: Issued on ${escapeHtml(issuedDate)} after earliest scheduled examination date.</div>` : ''}

    <div style="display:flex;gap:12px;align-items:stretch;margin-bottom:12px;">
      <div class="info-card" style="flex:1;">
        <div class="info-card-title">Student &amp; Examination Particulars</div>
        <div style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:2px 16px;">
          <div class="kv-row"><span class="kv-label">Candidate Name</span><span class="kv-val">${escapeHtml(ticket.studentName)}</span></div>
          <div class="kv-row"><span class="kv-label">Registration No.</span><span class="kv-val mono">${escapeHtml(ticket.studentIdNumber)}</span></div>
          <div class="kv-row"><span class="kv-label">Roll Number</span><span class="kv-val mono">${escapeHtml(ticket.rollNumber || 'Pending')}</span></div>
          <div class="kv-row"><span class="kv-label">Program</span><span class="kv-val">${escapeHtml(ticket.programName || ticket.courseName)}</span></div>
          ${ticket.departmentName ? `<div class="kv-row"><span class="kv-label">Department</span><span class="kv-val">${escapeHtml(ticket.departmentName)}</span></div>` : ''}
          <div class="kv-row"><span class="kv-label">Branch / Course</span><span class="kv-val">${escapeHtml(ticket.branchName || ticket.courseName)}</span></div>
          <div class="kv-row"><span class="kv-label">Semester</span><span class="kv-val">${escapeHtml(ticket.semesterName)}</span></div>
          <div class="kv-row"><span class="kv-label">Academic Year</span><span class="kv-val">${escapeHtml(ticket.academicYearName || '—')}</span></div>
          <div class="kv-row"><span class="kv-label">Exam Session</span><span class="kv-val">${escapeHtml(sessionLabel)}</span></div>
          ${cfg.showAttendance ? `<div class="kv-row"><span class="kv-label">Attendance</span><span class="kv-val mono">${ticket.attendancePercentageAtIssue}%</span></div>` : ''}
        </div>
        ${cfg.showExamCentre && centreDisplay ? `<div class="kv-row" style="margin-top:4px;border-top:1px dashed #e2e8f0;padding-top:4px;"><span class="kv-label">Exam Centre</span><span class="kv-val">${escapeHtml(centreDisplay)}</span></div>` : ''}
        ${!ticket.isEligible && ticket.ineligibilityReason ? `<div class="kv-row" style="margin-top:4px;"><span class="kv-label">Hold Reason</span><span class="kv-val" style="color:#b91c1c;">${escapeHtml(ticket.ineligibilityReason)}</span></div>` : ''}
      </div>
      ${rightCardHtml}
    </div>

    <table class="doc-table">
      <thead>
        <tr>
          <th>Date</th>
          <th>Time &amp; Duration</th>
          <th>Subject Code &amp; Title</th>
          <th>Hall</th>
          <th>Seat</th>
          ${cfg.showInvigilatorSignature ? '<th>Invigilator Sign</th>' : ''}
        </tr>
      </thead>
      <tbody>${scheduleRows || `<tr><td colspan="${colSpan}" class="text-center">No scheduled examination slots linked yet.</td></tr>`}</tbody>
    </table>

    <div class="notes-box">
      <strong>Examination Instructions:</strong>
      <ul>${instructionsByTemplate[template].map((rule) => `<li>${escapeHtml(rule)}</li>`).join('')}</ul>
    </div>

    <footer class="doc-footer">
      ${footerLeftHtml}
      ${footerSignaturesHtml}
    </footer>`;

  return {
    innerHtml,
    sheetTitle: `Hall Ticket - ${ticket.ticketNumber}`,
    effectiveBrand,
    showWatermark: cfg.showWatermark
  };
}

export function buildHallTicketHtml(
  ticket: ExamHallTicket,
  branding: DocumentBranding,
  options?: HallTicketRenderOptions
): string {
  const { innerHtml, sheetTitle, effectiveBrand, showWatermark } = buildHallTicketSheetInnerHtml(ticket, branding, options);
  const sheetHtml = `<section class="sheet"><div class="sheet-top-bar"></div>${showWatermark ? `<div class="sheet-watermark">${escapeHtml(getCollegeInitials(effectiveBrand))}</div>` : ''}<div class="doc-content">${innerHtml}</div></section>`;
  return wrapA4Document(sheetTitle, effectiveBrand, sheetHtml, { multiPage: true });
}

export function buildBulkHallTicketsHtml(
  tickets: ExamHallTicket[],
  branding: DocumentBranding,
  options?: HallTicketRenderOptions
): string {
  if (tickets.length === 0) {
    return wrapA4Document('Bulk Hall Tickets', branding, '<p>No hall tickets selected.</p>');
  }
  const sheets = tickets
    .map((t) => {
      const { innerHtml, effectiveBrand, showWatermark } = buildHallTicketSheetInnerHtml(t, branding, options);
      return `<section class="sheet"><div class="sheet-top-bar"></div>${showWatermark ? `<div class="sheet-watermark">${escapeHtml(getCollegeInitials(effectiveBrand))}</div>` : ''}<div class="doc-content">${innerHtml}</div></section>`;
    })
    .join('');

  return wrapA4Document(`Hall Tickets (${tickets.length})`, branding, sheets, { multiPage: true });
}

function buildGradeCardInnerHtml(
  card: PrintableGradeCard,
  student: { fullName: string; studentIdNumber: string; courseName: string; branchName?: string | null },
  branding: DocumentBranding
): string {
  const hdr = card.header;
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: card.collegeName || branding.collegeName };
  const subjectRows = card.subjects
    .map(
      (s, idx) => `
      <tr>
        <td>${idx + 1}</td>
        <td class="mono">${escapeHtml(s.subjectCode)}</td>
        <td><strong>${escapeHtml(s.subjectName)}</strong></td>
        <td class="text-center mono">${s.credits}</td>
        <td class="text-right mono">${s.internalMarks}</td>
        <td class="text-right mono">${s.practicalMarks}</td>
        <td class="text-right mono">${s.externalMarks}</td>
        <td class="text-right mono"><strong>${s.totalMarks} / ${s.maxMarks}</strong></td>
        <td class="text-center mono"><strong>${escapeHtml(s.letterGrade)}</strong></td>
        <td class="text-center mono">${s.gradePoints}</td>
        <td>${escapeHtml(s.outcome)}</td>
      </tr>`
    )
    .join('');

  return `
    ${renderLetterhead(effectiveBrand, 'Official Statement of Marks', hdr.gradeCardNumber, formatDocDate(hdr.publishedAtUtc), `${hdr.overallOutcome} · v${hdr.resultVersionNumber}`, hdr.overallOutcome === 'Pass' ? 'success' : 'danger')}
    <div class="doc-title-banner">
      <div>
        <h1>Semester Grade Card — ${escapeHtml(hdr.semesterName)}</h1>
        <p>${escapeHtml(hdr.examCycleName)} · Result Version ${hdr.resultVersionNumber}</p>
      </div>
      <div class="mono" style="font-size:12px;font-weight:800;">SGPA: ${hdr.semesterGpa} · CGPA: ${hdr.cumulativeGpa}</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Student Academic Profile</div>
        <div class="kv-row"><span class="kv-label">Student Name</span><span class="kv-val">${escapeHtml(student.fullName)}</span></div>
        <div class="kv-row"><span class="kv-label">Registration / ID No.</span><span class="kv-val mono">${escapeHtml(student.studentIdNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Program / Branch</span><span class="kv-val">${escapeHtml([student.courseName, student.branchName].filter(Boolean).join(' · '))}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Credit & GPA Summary</div>
        <div class="kv-row"><span class="kv-label">Grade Card No.</span><span class="kv-val mono">${escapeHtml(hdr.gradeCardNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Credits Registered / Earned</span><span class="kv-val mono">${hdr.totalCreditsAttempted} / ${hdr.totalCreditsEarned}</span></div>
        <div class="kv-row"><span class="kv-label">SGPA / CGPA</span><span class="kv-val mono">${hdr.semesterGpa} / ${hdr.cumulativeGpa}</span></div>
        <div class="kv-row"><span class="kv-label">Result Status</span><span class="kv-val">${escapeHtml(hdr.overallOutcome)}</span></div>
      </div>
    </div>

    <table class="doc-table">
      <thead>
        <tr>
          <th>#</th>
          <th>Code</th>
          <th>Subject Title</th>
          <th class="text-center">Cr</th>
          <th class="text-right">Int</th>
          <th class="text-right">Prac</th>
          <th class="text-right">Ext</th>
          <th class="text-right">Total</th>
          <th class="text-center">Grade</th>
          <th class="text-center">GP</th>
          <th>Result</th>
        </tr>
      </thead>
      <tbody>${subjectRows}</tbody>
    </table>

    <div class="notes-box">
      <strong>Grade Point Legend:</strong> O = 10 (Outstanding) · A+ = 9 (Excellent) · A = 8 (Very Good) · B+ = 7 (Good) · B = 6 (Above Average) · C = 5 (Average) · P = 4 (Pass) · F = 0 (Fail).
    </div>
    ${renderQrVerificationFooter(
      `GRADE-CARD|${hdr.gradeCardNumber}|${student.studentIdNumber}|SGPA:${hdr.semesterGpa}|CGPA:${hdr.cumulativeGpa}`,
      `Card: ${hdr.gradeCardNumber} (v${hdr.resultVersionNumber})`,
      `Student: ${student.studentIdNumber} · Published: ${formatDocDate(hdr.publishedAtUtc)}`,
      'Principal / Dean',
      'Controller of Examinations'
    )}`;
}

// 7. SEMESTER GRADE CARD
export function buildGradeCardHtml(
  card: PrintableGradeCard,
  student: { fullName: string; studentIdNumber: string; courseName: string; branchName?: string | null },
  branding: DocumentBranding
): string {
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: card.collegeName || branding.collegeName };
  return wrapA4Document(
    `Grade Card - ${card.header.gradeCardNumber}`,
    effectiveBrand,
    buildGradeCardInnerHtml(card, student, effectiveBrand)
  );
}

// 8. CONSOLIDATED OFFICIAL TRANSCRIPT (MULTI-PAGE SUPPORT)
export function buildTranscriptHtml(transcript: StudentTranscript, branding: DocumentBranding): string {
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: transcript.collegeName || branding.collegeName };
  const initials = escapeHtml(getCollegeInitials(effectiveBrand));

  const coverInner = `
    ${renderLetterhead(effectiveBrand, 'Official Academic Transcript', transcript.studentIdNumber, formatDocDate(new Date().toISOString()), transcript.activeBacklogsCount === 0 ? 'GOOD STANDING' : `${transcript.activeBacklogsCount} ACTIVE BACKLOG(S)`, transcript.activeBacklogsCount === 0 ? 'success' : 'warning')}
    <div class="doc-title-banner">
      <div>
        <h1>Consolidated Official Academic Transcript</h1>
        <p>${escapeHtml([transcript.courseName, transcript.branchName].filter(Boolean).join(' · '))}</p>
      </div>
      <div class="mono" style="font-size:13px;font-weight:800;">Cumulative GPA: ${transcript.cumulativeGpa}</div>
    </div>

    <div class="info-grid-3">
      <div class="info-card">
        <div class="info-card-title">Student Identity</div>
        <div class="kv-row"><span class="kv-label">Full Name</span><span class="kv-val">${escapeHtml(transcript.fullName)}</span></div>
        <div class="kv-row"><span class="kv-label">Student ID</span><span class="kv-val mono">${escapeHtml(transcript.studentIdNumber)}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Cumulative Performance</div>
        <div class="kv-row"><span class="kv-label">CGPA</span><span class="kv-val mono">${transcript.cumulativeGpa}</span></div>
        <div class="kv-row"><span class="kv-label">Credits Earned</span><span class="kv-val mono">${transcript.totalCreditsEarned} / ${transcript.totalCreditsAttempted}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Record Summary</div>
        <div class="kv-row"><span class="kv-label">Semesters</span><span class="kv-val mono">${transcript.gradeCards.length}</span></div>
        <div class="kv-row"><span class="kv-label">Open Backlogs</span><span class="kv-val mono">${transcript.activeBacklogsCount}</span></div>
      </div>
    </div>

    <table class="doc-table">
      <thead>
        <tr>
          <th>Semester</th>
          <th>Exam Cycle</th>
          <th>Grade Card #</th>
          <th class="text-center">Credits Earned</th>
          <th class="text-center">SGPA</th>
          <th class="text-center">CGPA</th>
          <th>Outcome</th>
        </tr>
      </thead>
      <tbody>
        ${transcript.gradeCards
          .map(
            (c) => `
          <tr>
            <td><strong>${escapeHtml(c.header.semesterName)}</strong></td>
            <td>${escapeHtml(c.header.examCycleName)}</td>
            <td class="mono">${escapeHtml(c.header.gradeCardNumber)}</td>
            <td class="text-center mono">${c.header.totalCreditsEarned} / ${c.header.totalCreditsAttempted}</td>
            <td class="text-center mono">${c.header.semesterGpa}</td>
            <td class="text-center mono"><strong>${c.header.cumulativeGpa}</strong></td>
            <td>${escapeHtml(c.header.overallOutcome)}</td>
          </tr>`
          )
          .join('')}
      </tbody>
    </table>

    ${renderQrVerificationFooter(
      `TRANSCRIPT|${transcript.studentIdNumber}|CGPA:${transcript.cumulativeGpa}|CREDITS:${transcript.totalCreditsEarned}`,
      `Transcript Ref: ${transcript.studentIdNumber}`,
      `${transcript.gradeCards.length} Semester Grade Card(s) Verified`,
      'Registrar (Evaluation)',
      'Controller of Examinations'
    )}`;

  const pages = [
    `<section class="sheet"><div class="sheet-top-bar"></div><div class="sheet-watermark">${initials}</div><div class="doc-content">${coverInner}</div></section>`,
    ...transcript.gradeCards.map(
      (c) =>
        `<section class="sheet"><div class="sheet-top-bar"></div><div class="sheet-watermark">${initials}</div><div class="doc-content">${buildGradeCardInnerHtml(
          c,
          {
            fullName: transcript.fullName,
            studentIdNumber: transcript.studentIdNumber,
            courseName: transcript.courseName,
            branchName: transcript.branchName
          },
          effectiveBrand
        )}</div></section>`
    )
  ].join('');

  return wrapA4Document(`Transcript - ${transcript.studentIdNumber}`, effectiveBrand, pages, { multiPage: true });
}

// 9. HR PAYSLIP
export function buildPayslipHtml(ps: HrPayslipDto, branding: DocumentBranding): string {
  const monthLabel = new Intl.DateTimeFormat('en-IN', { month: 'long', year: 'numeric' }).format(
    new Date(ps.year, Math.max(0, ps.month - 1), 1)
  );

  const earningsRows = [
    ...ps.earningsBreakdown.map(
      (e) => `<tr><td>${escapeHtml(e.name)}</td><td class="text-right mono">${escapeHtml(formatInr(e.amount, ps.currencyCode))}</td></tr>`
    ),
    ...(ps.approvedReimbursementsAmount > 0
      ? [
          `<tr><td>Approved Expense Reimbursements</td><td class="text-right mono">${escapeHtml(formatInr(ps.approvedReimbursementsAmount, ps.currencyCode))}</td></tr>`
        ]
      : [])
  ].join('');

  const deductionRows = [
    ...ps.deductionsBreakdown.map(
      (d) => `<tr><td>${escapeHtml(d.name)}</td><td class="text-right mono">${escapeHtml(formatInr(d.amount, ps.currencyCode))}</td></tr>`
    ),
    ...ps.statutoryBreakdown
      .filter((s) => s.appliesTo !== 'EmployerContribution')
      .map(
        (s) => `<tr><td>${escapeHtml(s.name)} <span style="font-size:9px;color:#64748b;">(${escapeHtml(s.code)})</span></td><td class="text-right mono">${escapeHtml(formatInr(s.amount, ps.currencyCode))}</td></tr>`
      )
  ].join('');

  const totalDeductions = ps.preTaxDeductions + ps.statutoryDeductions;
  const totalGross = ps.grossEarnings + ps.approvedReimbursementsAmount;

  const body = `
    ${renderLetterhead(branding, 'Employee Salary Slip', ps.payslipNumber, monthLabel, 'PROCESSED', 'success')}
    <div class="doc-title-banner">
      <div>
        <h1>Payslip for ${escapeHtml(monthLabel)}</h1>
        <p>Confidential Compensation & Statutory Deduction Statement</p>
      </div>
      <div class="mono" style="font-size:12px;font-weight:800;">Net Pay: ${escapeHtml(formatInr(ps.netPay, ps.currencyCode))}</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Employee Particulars</div>
        <div class="kv-row"><span class="kv-label">Employee Name</span><span class="kv-val">${escapeHtml(ps.employeeName)}</span></div>
        <div class="kv-row"><span class="kv-label">Employee Code</span><span class="kv-val mono">${escapeHtml(ps.employeeCode)}</span></div>
        <div class="kv-row"><span class="kv-label">Base Monthly Pay</span><span class="kv-val mono">${escapeHtml(formatInr(ps.baseSalary, ps.currencyCode))}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Pay Period & Attendance</div>
        <div class="kv-row"><span class="kv-label">Payslip Number</span><span class="kv-val mono">${escapeHtml(ps.payslipNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Pay Period</span><span class="kv-val">${escapeHtml(monthLabel)}</span></div>
        <div class="kv-row"><span class="kv-label">Payable Days / LOP</span><span class="kv-val mono">${ps.payableDays} Days / ${ps.lopDays} LOP Days</span></div>
      </div>
    </div>

    <div class="info-grid">
      <div>
        <table class="doc-table">
          <thead><tr><th>Earnings</th><th class="text-right">Amount (${escapeHtml(ps.currencyCode)})</th></tr></thead>
          <tbody>
            ${earningsRows || '<tr><td>Base Salary</td><td class="text-right mono">' + escapeHtml(formatInr(ps.grossEarnings, ps.currencyCode)) + '</td></tr>'}
            <tr style="background:#f0fdfa;font-weight:700;">
              <td>Total Gross Earnings</td>
              <td class="text-right mono">${escapeHtml(formatInr(totalGross, ps.currencyCode))}</td>
            </tr>
          </tbody>
        </table>
      </div>
      <div>
        <table class="doc-table">
          <thead><tr><th>Deductions & Statutory</th><th class="text-right">Amount (${escapeHtml(ps.currencyCode)})</th></tr></thead>
          <tbody>
            ${deductionRows || '<tr><td colspan="2" style="color:#64748b;">No deductions for this pay period.</td></tr>'}
            <tr style="background:#fff1f2;font-weight:700;">
              <td>Total Deductions</td>
              <td class="text-right mono">-${escapeHtml(formatInr(totalDeductions, ps.currencyCode))}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <div class="totals-box" style="width:100%;">
      <div class="totals-row"><span>Employer Statutory Contributions (Non-Deductible)</span><span class="mono">${escapeHtml(formatInr(ps.employerContributions, ps.currencyCode))}</span></div>
      <div class="totals-row grand"><span>Net Salary Credited</span><span class="mono">${escapeHtml(formatInr(ps.netPay, ps.currencyCode))}</span></div>
    </div>
    <div class="words-banner"><strong>Net Pay in Words:</strong> ${escapeHtml(amountToIndianRupeesWords(ps.netPay))}</div>
    ${renderQrVerificationFooter(
      `PAYSLIP|${ps.payslipNumber}|${ps.employeeCode}|${ps.year}-${ps.month}|${ps.netPay}`,
      `Payslip: ${ps.payslipNumber}`,
      `Employee: ${ps.employeeCode} · Period: ${monthLabel}`,
      'HR & Payroll Manager',
      'Finance Signatory'
    )}`;

  return wrapA4Document(`Payslip - ${ps.payslipNumber}`, branding, body);
}

// 10. CAMPUS PLACEMENT OFFER LETTER
export function buildPlacementOfferLetterHtml(offer: PlacementOfferLetterDto, branding: DocumentBranding): string {
  const tone = offer.status === 'Accepted' ? 'success' : offer.status === 'Declined' ? 'danger' : 'info';
  const body = `
    ${renderLetterhead(branding, 'Campus Placement Offer', offer.offerNumber, formatDocDate(offer.offerIssuedAtUtc), offer.status, tone)}
    <div class="doc-title-banner">
      <div>
        <h1>Offer of Employment — ${escapeHtml(offer.jobTitle)}</h1>
        <p>${escapeHtml(offer.companyName)} · Drive: ${escapeHtml(offer.driveTitle)}</p>
      </div>
      <div class="mono" style="font-size:12px;font-weight:800;">CTC: ${escapeHtml(formatInr(offer.annualPackageCtc, offer.currencyCode))} / annum</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Selected Candidate</div>
        <div class="kv-row"><span class="kv-label">Student Name</span><span class="kv-val">${escapeHtml(offer.studentName)}</span></div>
        <div class="kv-row"><span class="kv-label">Student ID</span><span class="kv-val mono">${escapeHtml(offer.studentIdNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Offer Reference</span><span class="kv-val mono">${escapeHtml(offer.offerNumber)}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Employment Terms</div>
        <div class="kv-row"><span class="kv-label">Recruiting Organization</span><span class="kv-val">${escapeHtml(offer.companyName)}</span></div>
        <div class="kv-row"><span class="kv-label">Designation / Role</span><span class="kv-val">${escapeHtml(offer.jobTitle)}</span></div>
        <div class="kv-row"><span class="kv-label">Joining Date</span><span class="kv-val">${escapeHtml(formatDocDate(offer.joiningDate))}</span></div>
        <div class="kv-row"><span class="kv-label">Accept By</span><span class="kv-val">${escapeHtml(formatDocDate(offer.acceptanceDeadlineDate))}</span></div>
      </div>
    </div>

    <div class="letter-body">Dear ${escapeHtml(offer.studentName)},

Congratulations! Further to your participation in the ${escapeHtml(offer.driveTitle)} campus recruitment process conducted through the Training & Placement Cell of ${escapeHtml(branding.collegeName)}, we are pleased to extend to you a formal Offer of Employment with ${escapeHtml(offer.companyName)} for the position of ${escapeHtml(offer.jobTitle)}.

Your total annual Cost-to-Company (CTC) compensation package is ${escapeHtml(formatInr(offer.annualPackageCtc, offer.currencyCode))} (${escapeHtml(amountToIndianRupeesWords(offer.annualPackageCtc))}) per annum, subject to standard statutory deductions and company policies.

${offer.joiningDate ? `Your tentative onboarding / joining date is scheduled for ${escapeHtml(formatDocDate(offer.joiningDate))}. ` : ''}${offer.acceptanceDeadlineDate ? `Kindly confirm your formal acceptance via the CollegeERP Placement Portal on or before ${escapeHtml(formatDocDate(offer.acceptanceDeadlineDate))}.` : ''}

${offer.remarks ? `Remarks: ${escapeHtml(offer.remarks)}` : ''}

We wish you a rewarding career ahead.</div>

    <div class="words-banner"><strong>Annual Package (CTC) in Words:</strong> ${escapeHtml(amountToIndianRupeesWords(offer.annualPackageCtc))} Per Annum</div>
    ${renderQrVerificationFooter(
      `PLACEMENT-OFFER|${offer.offerNumber}|${offer.studentIdNumber}|${offer.companyName}`,
      `Offer: ${offer.offerNumber}`,
      `Company: ${offer.companyName} · Candidate: ${offer.studentIdNumber}`,
      'Recruiting Organization HR',
      'Training & Placement Officer'
    )}`;

  return wrapA4Document(`Placement Offer - ${offer.offerNumber}`, branding, body);
}

// 11. VERIFIABLE STUDENT SERVICE CERTIFICATE (BONAFIDE / TC / MIGRATION / NO-DUES)
export function buildServiceCertificateHtml(cert: VerifiableCertificateDto, branding: DocumentBranding): string {
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: cert.collegeName || branding.collegeName };
  const origin = typeof window !== 'undefined' ? window.location.origin : 'http://localhost:4200';
  const verifyUrl = cert.qrPayloadUrl?.startsWith('http')
    ? cert.qrPayloadUrl
    : `${origin}/verify-certificate/${cert.verificationCode}`;

  const body = `
    <div style="border:3px double ${getBrandAccent(effectiveBrand)};border-radius:10px;padding:18px;min-height:262mm;display:flex;flex-direction:column;justify-content:space-between;">
      <div>
        ${renderLetterhead(effectiveBrand, `${cert.certificateType} Certificate`, cert.certificateNumber, formatDocDate(cert.issuedAtUtc), cert.isRevoked ? 'REVOKED' : 'QR VERIFIED', cert.isRevoked ? 'danger' : 'success')}
        <div style="text-align:center;margin:18px 0 14px;">
          <div style="font-size:10px;text-transform:uppercase;letter-spacing:0.2em;color:#64748b;font-weight:700;">Official Institutional Certification</div>
          <h1 style="font-family:Georgia,serif;font-size:24px;margin:4px 0 0;color:#0f172a;letter-spacing:0.03em;">
            ${escapeHtml(cert.certificateType.replace(/([a-z])([A-Z])/g, '$1 $2'))} Certificate
          </h1>
        </div>

        <div class="letter-body" style="padding:20px 22px;font-size:13.5px;line-height:1.8;">TO WHOMSOEVER IT MAY CONCERN

This is to certify that <strong>${escapeHtml(cert.studentFullName)}</strong>, bearing Institutional Student ID <strong>${escapeHtml(cert.studentIdNumber)}</strong>, is/was a bonafide student of <strong>${escapeHtml(effectiveBrand.collegeName)}</strong> enrolled in <strong>${escapeHtml(cert.courseName)}</strong>.

${escapeHtml(cert.summaryText)}

This certificate is issued upon official verification and carries a tamper-evident cryptographic signature verified through the institution's public QR portal.</div>

        <div class="info-grid">
          <div class="info-card">
            <div class="info-card-title">Certificate Record</div>
            <div class="kv-row"><span class="kv-label">Certificate No.</span><span class="kv-val mono">${escapeHtml(cert.certificateNumber)}</span></div>
            <div class="kv-row"><span class="kv-label">Verification Code</span><span class="kv-val mono">${escapeHtml(cert.verificationCode)}</span></div>
            <div class="kv-row"><span class="kv-label">Issued Date</span><span class="kv-val">${escapeHtml(formatDocDate(cert.issuedAtUtc))}</span></div>
          </div>
          <div class="info-card">
            <div class="info-card-title">Student Details</div>
            <div class="kv-row"><span class="kv-label">Student Name</span><span class="kv-val">${escapeHtml(cert.studentFullName)}</span></div>
            <div class="kv-row"><span class="kv-label">Student ID</span><span class="kv-val mono">${escapeHtml(cert.studentIdNumber)}</span></div>
            <div class="kv-row"><span class="kv-label">Course</span><span class="kv-val">${escapeHtml(cert.courseName)}</span></div>
          </div>
        </div>
      </div>

      ${renderQrVerificationFooter(
        verifyUrl,
        `Verify Online: ${cert.verificationCode}`,
        `SHA-256: ${cert.digitalSignatureHash}`,
        'Verified By Office',
        'Principal / Registrar',
        cert.issuedBy
      )}
    </div>`;

  return wrapA4Document(`${cert.certificateType} - ${cert.certificateNumber}`, effectiveBrand, body);
}

// 12. STUDENT PRINTABLE DUAL-SIDED CR80 ID CARD SHEET
export function buildStudentIdCardHtml(
  student: StudentDetail,
  card: StudentIdCard,
  branding: DocumentBranding
): string {
  const accent = getBrandAccent(branding);
  const qrSvg = renderQrSvgString(card.qrPayload || `STUDENT-ID|${student.studentIdNumber}|${card.cardNumber}`, 92);
  const emergency = student.emergencyContacts[0];
  const guardian = student.guardians[0];
  const studentInitials = `${student.firstName?.[0] || ''}${student.lastName?.[0] || ''}`.toUpperCase() || 'ST';

  const body = `
    ${renderLetterhead(branding, 'Official Student Identity Card', card.cardNumber, formatDocDate(card.issuedOn), card.status, card.status === 'Active' ? 'success' : 'warning')}
    <div class="doc-title-banner">
      <div>
        <h1>Printable Smart Student ID Card (Front & Back — ISO CR80)</h1>
        <p>Print at 100% scale, cut along dashed guides, and laminate or sleeve for campus access & library checkouts.</p>
      </div>
      <div class="mono" style="font-size:11px;font-weight:700;">ID: ${escapeHtml(student.studentIdNumber)}</div>
    </div>

    <div style="display:flex;flex-wrap:wrap;gap:24px;justify-content:center;padding:24px 0;">
      <!-- FRONT SIDE -->
      <div style="width:86mm;min-height:112mm;border:1.5px dashed #94a3b8;border-radius:12px;overflow:hidden;background:#ffffff;display:flex;flex-direction:column;justify-content:space-between;box-shadow:0 8px 20px rgba(15,23,42,0.08);">
        <div style="background:linear-gradient(135deg, ${accent}, #0f2942);color:#ffffff;padding:12px 14px;text-align:center;">
          <div style="font-size:11.5px;font-weight:800;letter-spacing:0.03em;">${escapeHtml(branding.collegeName)}</div>
          <div style="font-size:8.5px;opacity:0.88;text-transform:uppercase;letter-spacing:0.14em;margin-top:2px;">Student Identity Card</div>
        </div>
        <div style="padding:14px;text-align:center;flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;">
          ${
            student.photoUrl
              ? `<img src="${escapeHtml(student.photoUrl)}" alt="${escapeHtml(student.fullName)}" style="width:76px;height:86px;object-fit:cover;border-radius:10px;border:2px solid ${accent};margin-bottom:10px;" />`
              : `<div style="width:76px;height:86px;border-radius:10px;background:#f1f5f9;border:2px solid ${accent};display:flex;align-items:center;justify-content:center;font-size:22px;font-weight:800;color:${accent};margin-bottom:10px;">${escapeHtml(studentInitials)}</div>`
          }
          <div style="font-size:14px;font-weight:800;color:#0f172a;">${escapeHtml(student.fullName)}</div>
          <div class="mono" style="font-size:11px;font-weight:700;color:${accent};margin-top:2px;">${escapeHtml(student.studentIdNumber)}</div>
          <div style="font-size:10px;color:#475569;margin-top:4px;">${escapeHtml(student.courseName)}</div>
          ${student.branchName ? `<div style="font-size:9.5px;color:#64748b;">${escapeHtml(student.branchName)}</div>` : ''}
          <div style="width:100%;margin-top:12px;border-top:1px solid #e2e8f0;padding-top:8px;text-align:left;font-size:9.5px;">
            <div class="kv-row"><span class="kv-label">Card #</span><span class="kv-val mono">${escapeHtml(card.cardNumber)}</span></div>
            <div class="kv-row"><span class="kv-label">Batch / Yr</span><span class="kv-val">${escapeHtml(student.batchLabel)} · Year ${student.currentYearOfStudy}</span></div>
            <div class="kv-row"><span class="kv-label">Blood Group</span><span class="kv-val">${escapeHtml(student.bloodGroup || '—')}</span></div>
            <div class="kv-row"><span class="kv-label">Valid Until</span><span class="kv-val mono">${escapeHtml(formatDocDate(card.validUntil))}</span></div>
          </div>
        </div>
        <div style="background:#f8fafc;border-top:1px solid #e2e8f0;padding:6px 12px;text-align:center;font-size:8.5px;color:#64748b;font-weight:700;letter-spacing:0.08em;">
          FRONT — HOLDER IDENTIFICATION
        </div>
      </div>

      <!-- BACK SIDE -->
      <div style="width:86mm;min-height:112mm;border:1.5px dashed #94a3b8;border-radius:12px;overflow:hidden;background:#ffffff;display:flex;flex-direction:column;justify-content:space-between;box-shadow:0 8px 20px rgba(15,23,42,0.08);">
        <div style="padding:14px;flex:1;display:flex;flex-direction:column;justify-content:space-between;">
          <div>
            <div class="info-card-title">Emergency & Residence Details</div>
            <div class="kv-row"><span class="kv-label">Guardian</span><span class="kv-val">${escapeHtml(guardian?.fullName || '—')}</span></div>
            <div class="kv-row"><span class="kv-label">Emergency Ph.</span><span class="kv-val mono">${escapeHtml(emergency?.primaryPhone || guardian?.phoneNumber || student.phoneNumber)}</span></div>
            <div class="kv-row"><span class="kv-label">Address</span><span class="kv-val">${escapeHtml([student.city, student.state].filter(Boolean).join(', '))}</span></div>
            <div class="kv-row"><span class="kv-label">Residence</span><span class="kv-val">${student.isHostelResident ? escapeHtml(`${student.hostelBlockName || 'Hostel'} ${student.hostelRoomNumber || ''}`) : 'Day Scholar'}</span></div>
            ${student.usesTransport ? `<div class="kv-row"><span class="kv-label">Transport</span><span class="kv-val">${escapeHtml(student.transportRouteName || 'Bus Pass')}</span></div>` : ''}
          </div>
          <div style="display:flex;flex-direction:column;align-items:center;margin:10px 0;">
            <div class="doc-qr-svg">${qrSvg}</div>
            <div style="font-size:8.5px;color:#64748b;margin-top:4px;text-align:center;">Scan for Campus Gate, Library & Exam Check</div>
          </div>
          <div style="text-align:center;font-size:8.5px;color:#475569;">
            <div style="border-top:1px solid #475569;width:130px;margin:0 auto 3px;"></div>
            Authorized Issuing Authority<br/>
            If found, please return to ${escapeHtml(branding.collegeName)}.
          </div>
        </div>
        <div style="background:#f8fafc;border-top:1px solid #e2e8f0;padding:6px 12px;text-align:center;font-size:8.5px;color:#64748b;font-weight:700;letter-spacing:0.08em;">
          BACK — QR & EMERGENCY
        </div>
      </div>
    </div>`;

  return wrapA4Document(`Student ID Card - ${card.cardNumber}`, branding, body);
}

// 13. LMS COURSE COMPLETION CERTIFICATE (LANDSCAPE)
export function buildLmsCertificateHtml(cert: LmsCompletionCertificate, branding: DocumentBranding): string {
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: cert.collegeName || branding.collegeName };
  const accent = getBrandAccent(effectiveBrand);
  const body = `
    <div style="border:4px double ${accent};border-radius:12px;padding:24px 32px;min-height:178mm;display:flex;flex-direction:column;justify-content:space-between;background:radial-gradient(circle at top right, #f0fdfa 0%, #ffffff 55%);">
      ${renderLetterhead(effectiveBrand, 'LMS Academic Achievement', cert.certificateNumber, formatDocDate(cert.issuedAtUtc), cert.isRevoked ? 'REVOKED' : 'COMPLETED', cert.isRevoked ? 'danger' : 'success')}
      <div style="text-align:center;padding:12px 24px;">
        <div style="font-size:11px;text-transform:uppercase;letter-spacing:0.25em;color:${accent};font-weight:700;">Certificate of Course Completion</div>
        <h1 style="font-family:Georgia,serif;font-size:30px;margin:8px 0 6px;color:#0f172a;">${escapeHtml(cert.studentName)}</h1>
        <div class="mono" style="font-size:12px;color:#475569;">Student ID: ${escapeHtml(cert.studentIdNumber)}</div>
        <p style="font-size:14px;color:#334155;max-width:680px;margin:14px auto 8px;line-height:1.6;">
          has successfully fulfilled all learning modules, assessments, and evaluations required for the course
        </p>
        <div style="font-size:20px;font-weight:800;color:${accent};margin:6px 0;">
          ${escapeHtml(cert.courseCode)} · ${escapeHtml(cert.courseTitle)}
        </div>
        <div class="mono" style="font-size:12px;color:#0f172a;margin-top:8px;">
          Module Completion: <strong>${cert.completionPercent}%</strong> &nbsp;|&nbsp; Final Assessment Score: <strong>${cert.finalScorePercent}%</strong>
        </div>
      </div>
      ${renderQrVerificationFooter(
        `LMS-CERT|${cert.certificateNumber}|${cert.studentIdNumber}|${cert.verificationHash}`,
        `Certificate #: ${cert.certificateNumber}`,
        `SHA-256: ${cert.verificationHash}`,
        `Course Instructor (${cert.instructorName})`,
        'Dean / Academic Director',
        cert.issuedBy
      )}
    </div>`;

  return wrapA4Document(`LMS Certificate - ${cert.certificateNumber}`, effectiveBrand, body, { landscape: true });
}

// 14. SAAS SUBSCRIPTION TAX INVOICE
export function buildSaasSubscriptionInvoiceHtml(inv: SubscriptionInvoiceDto, branding: DocumentBranding): string {
  const effectiveBrand: DocumentBranding = { ...branding, collegeName: 'CollegeERP Cloud Platform' };
  let parsedLines: { description?: string; label?: string; amount?: number }[] = [];
  try {
    const raw = JSON.parse(inv.lineItemsJson || '[]');
    if (Array.isArray(raw)) {
      parsedLines = raw;
    }
  } catch {
    parsedLines = [];
  }

  const lineRows =
    parsedLines.length > 0
      ? parsedLines
          .map(
            (item, idx) => `
          <tr>
            <td>${idx + 1}</td>
            <td><strong>${escapeHtml(item.description || item.label || inv.planNameSnapshot)}</strong></td>
            <td>${escapeHtml(formatDocDate(inv.periodStartUtc))} – ${escapeHtml(formatDocDate(inv.periodEndUtc))}</td>
            <td class="text-right mono">${escapeHtml(formatInr(Number(item.amount ?? inv.subtotalAmount), inv.currencyCode))}</td>
          </tr>`
          )
          .join('')
      : `<tr>
          <td>1</td>
          <td><strong>${escapeHtml(inv.planNameSnapshot)} (${escapeHtml(inv.billingCycle)} · ${escapeHtml(inv.invoiceType)})</strong></td>
          <td>${escapeHtml(formatDocDate(inv.periodStartUtc))} – ${escapeHtml(formatDocDate(inv.periodEndUtc))}</td>
          <td class="text-right mono">${escapeHtml(formatInr(inv.subtotalAmount, inv.currencyCode))}</td>
        </tr>`;

  const body = `
    ${renderLetterhead(effectiveBrand, 'SaaS Tax Invoice', inv.invoiceNumber, formatDocDate(inv.issuedAtUtc), inv.status, inv.status === 'Paid' ? 'success' : 'warning')}
    <div class="doc-title-banner">
      <div>
        <h1>Multi-College SaaS Subscription Invoice</h1>
        <p>Tenant Institution: ${escapeHtml(branding.collegeName)} · Cycle: ${escapeHtml(inv.billingCycle)}</p>
      </div>
      <div class="mono" style="font-size:11px;font-weight:700;">Due: ${escapeHtml(formatDocDate(inv.dueAtUtc))}</div>
    </div>

    <div class="info-grid">
      <div class="info-card">
        <div class="info-card-title">Subscribed Tenant</div>
        <div class="kv-row"><span class="kv-label">Institution</span><span class="kv-val">${escapeHtml(branding.collegeName)}</span></div>
        <div class="kv-row"><span class="kv-label">Plan Tier</span><span class="kv-val">${escapeHtml(inv.planNameSnapshot)}</span></div>
        <div class="kv-row"><span class="kv-label">Billing Type</span><span class="kv-val">${escapeHtml(inv.invoiceType)}</span></div>
      </div>
      <div class="info-card">
        <div class="info-card-title">Invoice Metadata</div>
        <div class="kv-row"><span class="kv-label">Invoice #</span><span class="kv-val mono">${escapeHtml(inv.invoiceNumber)}</span></div>
        <div class="kv-row"><span class="kv-label">Service Period</span><span class="kv-val">${escapeHtml(formatDocDate(inv.periodStartUtc))} – ${escapeHtml(formatDocDate(inv.periodEndUtc))}</span></div>
        <div class="kv-row"><span class="kv-label">Payment Ref</span><span class="kv-val mono">${escapeHtml(inv.paymentReference || (inv.paidAtUtc ? formatDocDate(inv.paidAtUtc) : 'Pending'))}</span></div>
      </div>
    </div>

    <table class="doc-table">
      <thead><tr><th>#</th><th>Subscription Item</th><th>Service Period</th><th class="text-right">Amount (${escapeHtml(inv.currencyCode)})</th></tr></thead>
      <tbody>${lineRows}</tbody>
    </table>

    <div class="totals-box">
      <div class="totals-row"><span>Subtotal</span><span class="mono">${escapeHtml(formatInr(inv.subtotalAmount, inv.currencyCode))}</span></div>
      ${inv.prorationCreditAmount > 0 ? `<div class="totals-row"><span>Proration Credit</span><span class="mono" style="color:#15803d;">-${escapeHtml(formatInr(inv.prorationCreditAmount, inv.currencyCode))}</span></div>` : ''}
      <div class="totals-row"><span>Tax / GST</span><span class="mono">${escapeHtml(formatInr(inv.taxAmount, inv.currencyCode))}</span></div>
      <div class="totals-row grand"><span>Total Payable</span><span class="mono">${escapeHtml(formatInr(inv.totalAmount, inv.currencyCode))}</span></div>
    </div>
    <div class="words-banner"><strong>Total in Words:</strong> ${escapeHtml(amountToIndianRupeesWords(inv.totalAmount))}</div>
    ${renderQrVerificationFooter(
      `SAAS-INV|${inv.invoiceNumber}|${inv.collegeId}|${inv.totalAmount}`,
      `Invoice: ${inv.invoiceNumber}`,
      `Tenant ID: ${inv.collegeId}`,
      'SaaS Billing Desk',
      'Authorized Billing Signatory'
    )}`;

  return wrapA4Document(`Subscription Invoice - ${inv.invoiceNumber}`, effectiveBrand, body);
}
