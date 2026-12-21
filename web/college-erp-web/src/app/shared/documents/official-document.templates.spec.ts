import { AdmissionApplicationDetail, AdmissionOfferLetter } from '@core/admissions/admissions.models';
import { ExamHallTicket, PrintableGradeCard } from '@core/exams/exams.models';
import { FeeInvoiceDetail, PaymentReceipt } from '@core/finance/finance.models';
import { HrPayslipDto, PlacementOfferLetterDto } from '@core/hr-placement/hr-placement.models';
import { SubscriptionInvoiceDto } from '@core/saas-platform/saas-platform.models';
import { VerifiableCertificateDto } from '@core/services-portal/services-portal.models';
import { StudentDetail, StudentIdCard } from '@core/students/students.models';
import { amountToIndianRupeesWords, escapeHtml } from './indian-rupees-words.util';
import {
  DocumentBranding,
  buildAdmissionOfferLetterHtml,
  buildBulkHallTicketsHtml,
  buildFeeInvoiceHtml,
  buildFeeReceiptHtml,
  buildGradeCardHtml,
  buildHallTicketHtml,
  buildPayslipHtml,
  buildPlacementOfferLetterHtml,
  buildSaasSubscriptionInvoiceHtml,
  buildServiceCertificateHtml,
  buildStudentIdCardHtml,
  computeExamDuration,
  computeReportingTime,
  formatExamTime12h
} from './official-document.templates';

const TEST_BRANDING: DocumentBranding = {
  collegeId: '11111111-1111-1111-1111-111111111111',
  collegeName: 'Bengaluru Institute of Technology & Sciences',
  collegeCode: 'BITS',
  city: 'Bengaluru',
  country: 'India',
  email: 'registrar@bitsblr.edu.in',
  primaryColor: '#0f766e',
  hasLogo: false
};

describe('Official Document Studio Templates', () => {
  it('formats Indian Rupee amounts into Crore / Lakh / Thousand words cleanly', () => {
    expect(amountToIndianRupeesWords(0)).toBe('Rupees Zero Only');
    expect(amountToIndianRupeesWords(78000)).toBe('Rupees Seventy Eight Thousand Only');
    expect(amountToIndianRupeesWords(1250000)).toBe('Rupees Twelve Lakh Fifty Thousand Only');
    expect(amountToIndianRupeesWords(10000000)).toBe('Rupees One Crore Only');
    expect(amountToIndianRupeesWords(14999.5)).toBe('Rupees Fourteen Thousand Nine Hundred and Ninety Nine and Fifty Paise Only');
  });

  it('escapes HTML characters to prevent XSS inside generated print HTML', () => {
    expect(escapeHtml('<script>alert("xss")</script>')).toBe('&lt;script&gt;alert(&quot;xss&quot;)&lt;/script&gt;');
  });

  it('generates printable Admission Offer Letter with applicant details and QR SVG', () => {
    const app = {
      id: 'app-1',
      collegeId: 'col-1',
      collegeName: TEST_BRANDING.collegeName,
      admissionCycleId: 'cyc-1',
      admissionCycleTitle: 'B.Tech Admissions 2026-27',
      applicationNumber: 'BITS-APP-2026-001',
      firstName: 'Aarav',
      lastName: 'Sharma',
      email: 'aarav@example.in',
      phoneNumber: '9876543210',
      dateOfBirth: '2008-04-12',
      gender: 'Male',
      address: 'MG Road',
      city: 'Bengaluru',
      state: 'Karnataka',
      country: 'India',
      category: 'General',
      previousQualification: '12th CBSE',
      previousInstitution: 'National Public School',
      previousPercentage: 94.5,
      passingYear: 2026,
      preferredCourseId: 'crs-1',
      preferredCourseName: 'B.Tech Computer Science',
      preferredBranchName: 'AI & Data Science',
      customFormValues: {},
      meritScore: 95,
      meritRank: 3,
      currentStage: 'OfferIssued',
      applicationFeePaid: true,
      admissionFeePaid: false,
      requiredApplicationFee: 1200,
      requiredAdmissionFee: 25000,
      currencyCode: 'INR',
      workflowStages: [],
      documents: [],
      payments: [],
      timeline: []
    } as unknown as AdmissionApplicationDetail;

    const offer: AdmissionOfferLetter = {
      id: 'off-1',
      applicationId: 'app-1',
      seatAllocationId: 'seat-1',
      offerNumber: 'OFF-2026-001',
      subjectLine: 'Provisional Offer of Admission — B.Tech CSE',
      renderedBody: 'Congratulations! You are provisionally offered admission.',
      tuitionFeeSummary: 'Annual Tuition ₹95,000',
      validUntilUtc: '2026-07-31T00:00:00Z',
      status: 'Issued',
      issuedAtUtc: '2026-06-15T00:00:00Z'
    };

    const html = buildAdmissionOfferLetterHtml(app, offer, TEST_BRANDING);
    expect(html).toContain('OFF-2026-001');
    expect(html).toContain('Aarav Sharma');
    expect(html).toContain('₹25,000');
    expect(html).toContain('<svg');
  });

  it('generates itemized INR Fee Invoice and Official Fee Receipt HTML', () => {
    const detail: FeeInvoiceDetail = {
      collegeName: TEST_BRANDING.collegeName,
      studentEmail: 'aarav@example.in',
      invoice: {
        id: 'inv-1',
        invoiceNumber: 'INV-2026-1001',
        studentId: 'stu-1',
        studentIdNumber: 'BITS26CSE001',
        studentName: 'Aarav Sharma',
        courseName: 'B.Tech CSE',
        semesterName: 'Semester 1',
        currencyCode: 'INR',
        issueDate: '2026-07-01',
        dueDate: '2026-07-20',
        subTotal: 95000,
        taxTotal: 0,
        discountTotal: 17000,
        lateFeeTotal: 0,
        grandTotal: 78000,
        netCollectedAmount: 40000,
        balanceAmount: 38000,
        status: 'PartiallyPaid'
      },
      lines: [
        {
          id: 'ln-1',
          componentCode: 'TUI-SEM1',
          description: 'Tuition Fee',
          category: 'Tuition',
          taxRatePercent: 0,
          baseAmount: 95000,
          taxAmount: 0,
          lineTotal: 78000
        }
      ],
      installments: [],
      payments: [],
      concessions: []
    };

    const invoiceHtml = buildFeeInvoiceHtml(detail, TEST_BRANDING);
    expect(invoiceHtml).toContain('INV-2026-1001');
    expect(invoiceHtml).toContain('₹78,000');
    expect(invoiceHtml).toContain('Rupees Seventy Eight Thousand Only');

    const receipt: PaymentReceipt = {
      paymentId: 'pay-1',
      receiptNumber: 'RCT-2026-5001',
      paymentNumber: 'PAY-2026-5001',
      invoiceNumber: 'INV-2026-1001',
      collegeName: TEST_BRANDING.collegeName,
      studentIdNumber: 'BITS26CSE001',
      studentName: 'Aarav Sharma',
      courseName: 'B.Tech CSE',
      channel: 'BankTransfer',
      providerName: 'NEFT',
      amount: 40000,
      refundedAmount: 0,
      currencyCode: 'INR',
      paidAtUtc: '2026-07-05T10:00:00Z',
      verificationHash: 'abc123sha256',
      invoiceLines: detail.lines
    };

    const receiptHtml = buildFeeReceiptHtml(receipt, TEST_BRANDING);
    expect(receiptHtml).toContain('RCT-2026-5001');
    expect(receiptHtml).toContain('₹40,000');
    expect(receiptHtml).toContain('abc123sha256');
  });

  it('generates Admit Card / Hall Ticket, Grade Card, Payslip, Placement Offer, Service Certificate QR, Student ID Card & SaaS Invoice', () => {
    const ticket: ExamHallTicket = {
      id: 'ht-1',
      examCycleId: 'ec-1',
      examCycleName: 'End-Semester Examination Dec 2026',
      studentId: 'stu-1',
      studentIdNumber: 'BITS26CSE001',
      studentName: 'Rohan Singh',
      courseName: 'B.Tech Computer Science',
      semesterName: 'Semester 1',
      ticketNumber: 'HT-2026-001',
      attendancePercentageAtIssue: 86.4,
      isEligible: true,
      verificationHash: '0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef',
      issuedAtUtc: '2026-12-05T09:00:00Z',
      rollNumber: 'CSE26003',
      programName: 'Bachelor of Technology',
      departmentName: 'Computer Science & Engineering',
      branchName: 'CSE Core',
      academicYearName: '2026-2027',
      examTypeName: 'End-Semester Examination',
      examSessionLabel: 'December 2026',
      examCentreCode: 'EXC-001',
      examCentreAddress: 'Block A, First Floor, Greater Noida',
      institutionName: 'Global Institute of Technology & Management',
      institutionAddress: 'Greater Noida, Uttar Pradesh, India',
      universityAffiliation: 'Dr. A.P.J. Abdul Kalam Technical University',
      verificationReference: 'VER-0123456789AB',
      documentVersion: 2,
      originalIssuedAtUtc: '2026-12-03T09:00:00Z',
      isPostExamIssue: false,
      scheduleSlots: [
        {
          id: 'sl-1',
          examCycleId: 'ec-1',
          subjectId: 'sub-1',
          subjectCode: 'CS101',
          subjectName: 'Programming in C',
          isPracticalExam: false,
          examDate: '2026-12-10',
          startTime: '10:00:00',
          endTime: '13:00:00',
          internalMaxMarks: 30,
          externalMaxMarks: 70,
          practicalMaxMarks: 0,
          totalMaxMarks: 100,
          passingMarks: 40
        },
        {
          id: 'sl-2',
          examCycleId: 'ec-1',
          subjectId: 'sub-2',
          subjectCode: 'CS104L',
          subjectName: 'Programming Lab',
          isPracticalExam: true,
          examDate: '2026-12-16',
          startTime: '10:00:00',
          endTime: '13:00:00',
          internalMaxMarks: 30,
          externalMaxMarks: 0,
          practicalMaxMarks: 70,
          totalMaxMarks: 100,
          passingMarks: 40
        }
      ],
      seatAssignments: [
        {
          id: 'seat-1',
          examScheduleSlotId: 'sl-1',
          subjectName: 'Programming in C',
          hallAllocationId: 'hall-1',
          roomLabel: 'A-101',
          studentId: 'stu-1',
          studentIdNumber: 'BITS26CSE001',
          studentName: 'Rohan Singh',
          rollNumber: 'CSE26003',
          seatNumber: 'A101-S03',
          rowNumber: 1,
          columnNumber: 3
        }
      ]
    };

    expect(formatExamTime12h('10:00:00')).toBe('10:00 AM');
    expect(computeReportingTime('10:00:00', 30)).toBe('09:30 AM');
    expect(computeExamDuration('10:00:00', '13:00:00')).toBe('3 Hours');

    const htHtml = buildHallTicketHtml(ticket, TEST_BRANDING, {
      verificationBaseUrl: 'http://localhost:4200'
    });
    expect(htHtml).toContain('HT-2026-001');
    expect(htHtml).toContain('CSE26003');
    expect(htHtml).toContain('EXC-001');
    expect(htHtml).toContain('10:00 AM – 01:00 PM');
    expect(htHtml).toContain('09:30 AM');
    expect(htHtml).toContain('3 Hours');
    expect(htHtml).toContain('VER-0123456789AB');
    expect(htHtml).toContain('Dr. A.P.J. Abdul Kalam Technical University');
    expect(htHtml).toContain('http://localhost:4200/verify-hall-ticket/HT-2026-001');
    expect(htHtml).not.toContain('0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef');
    expect(htHtml).not.toContain('Head of Department');
    expect(htHtml).not.toContain('Affix Attested');

    const pracHtml = buildHallTicketHtml(ticket, TEST_BRANDING, { template: 'practical' });
    expect(pracHtml).toContain('PRACTICAL EXAMINATION HALL TICKET');
    expect(pracHtml).toContain('CS104L');
    expect(pracHtml).not.toContain('CS101');

    const entranceHtml = buildHallTicketHtml(ticket, TEST_BRANDING, { template: 'entrance' });
    expect(entranceHtml).toContain('ENTRANCE EXAMINATION ADMIT CARD');

    const bulkHtml = buildBulkHallTicketsHtml([ticket, { ...ticket, id: 'ht-2', ticketNumber: 'HT-2026-002' }], TEST_BRANDING);
    expect(bulkHtml).toContain('HT-2026-001');
    expect(bulkHtml).toContain('HT-2026-002');

    const gradeCard: PrintableGradeCard = {
      collegeName: TEST_BRANDING.collegeName,
      header: {
        id: 'sr-1',
        examCycleId: 'ec-1',
        examCycleName: 'Odd Sem End-Term Dec 2026',
        studentId: 'stu-1',
        studentIdNumber: 'BITS26CSE001',
        studentName: 'Aarav Sharma',
        courseName: 'B.Tech CSE',
        semesterName: 'Semester 1',
        academicYearName: '2026-27',
        gradeCardNumber: 'GC-2026-001',
        resultVersionNumber: 1,
        isLatestVersion: true,
        totalCreditsAttempted: 20,
        totalCreditsEarned: 20,
        semesterGpa: 9.4,
        cumulativeGpa: 9.4,
        overallPercentage: 92,
        overallOutcome: 'Pass',
        backlogSubjectsCount: 0,
        publishedAtUtc: '2026-12-15T00:00:00Z',
        publishedBy: 'Controller of Examinations'
      },
      subjects: []
    };
    expect(
      buildGradeCardHtml(
        gradeCard,
        { fullName: 'Aarav Sharma', studentIdNumber: 'BITS26CSE001', courseName: 'B.Tech CSE' },
        TEST_BRANDING
      )
    ).toContain('GC-2026-001');

    const payslip: HrPayslipDto = {
      id: 'ps-1',
      payslipNumber: 'PS-2026-12-001',
      payrollRunId: 'run-1',
      year: 2026,
      month: 12,
      currencyCode: 'INR',
      employeeId: 'emp-1',
      employeeCode: 'EMP-CSE-001',
      employeeName: 'Dr. Kavita Rao',
      payableDays: 30,
      lopDays: 0,
      baseSalary: 140000,
      grossEarnings: 140000,
      approvedReimbursementsAmount: 0,
      preTaxDeductions: 2000,
      statutoryDeductions: 1800,
      employerContributions: 1800,
      netPay: 136200,
      earningsBreakdown: [{ name: 'Basic Salary', amount: 85000 }],
      deductionsBreakdown: [],
      statutoryBreakdown: []
    };
    const payslipHtml = buildPayslipHtml(payslip, TEST_BRANDING);
    expect(payslipHtml).toContain('PS-2026-12-001');
    expect(payslipHtml).toContain('₹1,36,200');

    const placementOffer: PlacementOfferLetterDto = {
      id: 'po-1',
      offerNumber: 'PLC-2026-009',
      placementDriveId: 'drv-1',
      driveTitle: 'Campus Tech Hiring 2026',
      placementApplicationId: 'pa-1',
      companyId: 'cmp-1',
      companyName: 'Zoho Corporation',
      studentId: 'stu-1',
      studentIdNumber: 'BITS26CSE001',
      studentName: 'Aarav Sharma',
      jobTitle: 'Member Technical Staff',
      annualPackageCtc: 1250000,
      currencyCode: 'INR',
      offerIssuedAtUtc: '2026-12-10T00:00:00Z',
      status: 'Issued'
    };
    const placementHtml = buildPlacementOfferLetterHtml(placementOffer, TEST_BRANDING);
    expect(placementHtml).toContain('Zoho Corporation');
    expect(placementHtml).toContain('₹12,50,000');

    const cert: VerifiableCertificateDto = {
      id: 'cert-1',
      studentId: 'stu-1',
      certificateType: 'BonafideCertificate',
      certificateNumber: 'BITS-BON-2026-001',
      verificationCode: 'VERIFY-XYZ-123',
      qrPayloadUrl: '/verify-certificate/VERIFY-XYZ-123',
      digitalSignatureHash: 'sig-sha256',
      studentFullName: 'Aarav Sharma',
      studentIdNumber: 'BITS26CSE001',
      courseName: 'B.Tech CSE',
      collegeName: TEST_BRANDING.collegeName,
      summaryText: 'Confirmed bonafide full-time student for Academic Year 2026-27.',
      issuedBy: 'Registrar',
      issuedAtUtc: '2026-12-12T00:00:00Z',
      isRevoked: false,
      integrityValid: true
    };
    const certHtml = buildServiceCertificateHtml(cert, TEST_BRANDING);
    expect(certHtml).toContain('BITS-BON-2026-001');
    expect(certHtml).toContain('<svg');

    const student = {
      tenantId: 'col-1',
      studentIdNumber: 'BITS26CSE001',
      firstName: 'Aarav',
      lastName: 'Sharma',
      fullName: 'Aarav Sharma',
      phoneNumber: '9876543210',
      courseName: 'B.Tech CSE',
      batchLabel: '2026-2030',
      currentYearOfStudy: 1,
      city: 'Bengaluru',
      state: 'Karnataka',
      isHostelResident: false,
      usesTransport: false,
      guardians: [],
      emergencyContacts: []
    } as unknown as StudentDetail;

    const idCard: StudentIdCard = {
      id: 'idc-1',
      cardNumber: 'ID-BITS-001',
      qrPayload: 'STU|BITS26CSE001|ID-BITS-001',
      issuedOn: '2026-08-01',
      validUntil: '2030-06-30',
      status: 'Active'
    };
    const idHtml = buildStudentIdCardHtml(student, idCard, TEST_BRANDING);
    expect(idHtml).toContain('ID-BITS-001');
    expect(idHtml).toContain('FRONT — HOLDER IDENTIFICATION');
    expect(idHtml).toContain('BACK — QR & EMERGENCY');

    const saasInv: SubscriptionInvoiceDto = {
      id: 'si-1',
      invoiceNumber: 'SAAS-INV-2026-01',
      collegeId: 'col-1',
      collegeSubscriptionId: 'sub-1',
      subscriptionPlanId: 'pl-1',
      planNameSnapshot: 'Enterprise Plan',
      billingCycle: 'Monthly',
      invoiceType: 'Initial',
      status: 'Paid',
      subtotalAmount: 79999,
      prorationCreditAmount: 0,
      taxAmount: 0,
      totalAmount: 79999,
      currencyCode: 'INR',
      periodStartUtc: '2026-12-01T00:00:00Z',
      periodEndUtc: '2026-12-31T00:00:00Z',
      issuedAtUtc: '2026-12-01T00:00:00Z',
      dueAtUtc: '2026-12-10T00:00:00Z',
      lineItemsJson: '[]'
    };
    const saasHtml = buildSaasSubscriptionInvoiceHtml(saasInv, TEST_BRANDING);
    expect(saasHtml).toContain('SAAS-INV-2026-01');
    expect(saasHtml).toContain('₹79,999');
  });
});
