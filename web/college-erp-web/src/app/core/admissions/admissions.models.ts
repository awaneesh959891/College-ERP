export type AdmissionStage =
  | 'Draft'
  | 'Submitted'
  | 'Verification'
  | 'EligibilityReview'
  | 'MeritSelection'
  | 'CounselingScheduled'
  | 'SeatAllocated'
  | 'Waitlisted'
  | 'Approved'
  | 'OfferIssued'
  | 'FeePaid'
  | 'Enrolled'
  | 'Rejected'
  | 'Withdrawn';

export type ReservationCategory =
  | 'General'
  | 'OBC'
  | 'SC'
  | 'ST'
  | 'EWS'
  | 'Management'
  | 'NRI'
  | 'PWD';

export type AdmissionDocumentStatus = 'Pending' | 'Verified' | 'Rejected' | 'ResubmissionRequired';
export type PaymentPurpose = 'ApplicationFee' | 'AdmissionFee' | 'SeatAcceptanceFee';
export type AdmissionPaymentStatus = 'Pending' | 'Paid' | 'Failed' | 'Refunded';
export type EntranceExamStatus = 'Scheduled' | 'Completed' | 'ResultsPublished' | 'Cancelled';
export type CounselingSessionStatus = 'Open' | 'Full' | 'Completed' | 'Cancelled';
export type SeatAllocationStatus = 'Allocated' | 'Waitlisted' | 'Confirmed' | 'Promoted' | 'Expired' | 'Revoked';
export type OfferLetterStatus = 'Issued' | 'Accepted' | 'Declined' | 'Expired' | 'Revoked';

export interface AdmissionWorkflowStageConfig {
  order: number;
  stage: AdmissionStage;
  label: string;
  isRequired: boolean;
  responsibleRole?: string | null;
}

export interface AdmissionFormFieldSpec {
  key: string;
  label: string;
  fieldType: string;
  required: boolean;
  placeholder?: string | null;
  options?: string[] | null;
}

export interface AdmissionRequiredDocumentSpec {
  code: string;
  name: string;
  required: boolean;
  acceptedTypes: string;
  maxSizeMb: number;
}

export interface AdmissionCycle {
  id: string;
  academicYearId: string;
  academicYearName: string;
  code: string;
  title: string;
  announcementSummary: string;
  startDate: string;
  endDate: string;
  applicationFeeAmount: number;
  admissionFeeAmount: number;
  currencyCode: string;
  defaultMinimumPercentage: number;
  requiresEntranceExam: boolean;
  requiresCounseling: boolean;
  workflowStages: AdmissionWorkflowStageConfig[];
  studentIdPrefix: string;
  studentIdSequence: number;
  isPublished: boolean;
  isActive: boolean;
  applicationCount: number;
  createdAtUtc: string;
}

export interface UpsertAdmissionCyclePayload {
  collegeId?: string | null;
  academicYearId: string;
  code: string;
  title: string;
  announcementSummary: string;
  startDate: string;
  endDate: string;
  applicationFeeAmount: number;
  admissionFeeAmount: number;
  currencyCode: string;
  defaultMinimumPercentage: number;
  requiresEntranceExam: boolean;
  requiresCounseling: boolean;
  workflowStages?: AdmissionWorkflowStageConfig[] | null;
  studentIdPrefix: string;
  isPublished: boolean;
  isActive: boolean;
}

export interface AdmissionFormConfig {
  id: string;
  admissionCycleId: string;
  admissionCycleTitle: string;
  name: string;
  fields: AdmissionFormFieldSpec[];
  requiredDocuments: AdmissionRequiredDocumentSpec[];
  instructions?: string | null;
  version: number;
  isActive: boolean;
  createdAtUtc: string;
}

export interface AdmissionQuotaRule {
  id: string;
  admissionCycleId: string;
  admissionCycleTitle: string;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  category: ReservationCategory;
  totalSeats: number;
  occupiedSeats: number;
  reservedPercentage: number;
  minimumQualificationPercentage: number;
  minimumEntranceScore: number;
  maxAgeYears?: number | null;
  isActive: boolean;
}

export interface EntranceExam {
  id: string;
  admissionCycleId: string;
  admissionCycleTitle: string;
  courseId?: string | null;
  courseName?: string | null;
  code: string;
  title: string;
  examDate: string;
  startTime: string;
  durationMinutes: number;
  venue: string;
  maxMarks: number;
  passingMarks: number;
  weightagePercentage: number;
  status: EntranceExamStatus;
  instructions?: string | null;
  candidateScoreCount: number;
}

export interface EntranceExamScore {
  id: string;
  entranceExamId: string;
  applicationId: string;
  applicationNumber: string;
  applicantName: string;
  hallTicketNumber: string;
  marksObtained: number;
  percentage: number;
  isPresent: boolean;
  isQualified: boolean;
  remarks?: string | null;
  recordedAtUtc: string;
}

export interface CounselingSession {
  id: string;
  admissionCycleId: string;
  admissionCycleTitle: string;
  title: string;
  sessionDate: string;
  startTime: string;
  endTime: string;
  venueOrMeetingLink: string;
  counselorName: string;
  maxSlots: number;
  bookedSlots: number;
  status: CounselingSessionStatus;
  notes?: string | null;
}

export interface CounselingAppointment {
  id: string;
  counselingSessionId: string;
  sessionTitle: string;
  applicationId: string;
  applicationNumber: string;
  applicantName: string;
  slotNumber: number;
  attended: boolean;
  counselorNotes?: string | null;
  scheduledAtUtc: string;
}

export interface AdmissionApplicationFilter {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
  collegeId?: string | null;
  admissionCycleId?: string | null;
  courseId?: string | null;
  stage?: AdmissionStage | null;
  category?: ReservationCategory | null;
}

export interface AdmissionApplicationListItem {
  id: string;
  admissionCycleId: string;
  admissionCycleTitle: string;
  applicationNumber: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  category: ReservationCategory;
  preferredCourseName: string;
  preferredBranchName?: string | null;
  previousPercentage: number;
  entranceExamScore?: number | null;
  meritScore: number;
  meritRank?: number | null;
  currentStage: AdmissionStage;
  isEligible?: boolean | null;
  applicationFeePaid: boolean;
  admissionFeePaid: boolean;
  generatedStudentId?: string | null;
  submittedAtUtc?: string | null;
  createdAtUtc: string;
}

export interface AdmissionApplicationHistory {
  id: string;
  fromStage: AdmissionStage;
  toStage: AdmissionStage;
  action: string;
  remarks?: string | null;
  actorName: string;
  occurredAtUtc: string;
}

export interface AdmissionDocument {
  id: string;
  documentTypeCode: string;
  documentName: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: AdmissionDocumentStatus;
  verificationRemarks?: string | null;
  verifiedBy?: string | null;
  verifiedAtUtc?: string | null;
  createdAtUtc: string;
}

export interface AdmissionPayment {
  id: string;
  purpose: PaymentPurpose;
  amount: number;
  currencyCode: string;
  paymentMethod: string;
  transactionReference: string;
  receiptNumber: string;
  status: AdmissionPaymentStatus;
  paidAtUtc: string;
  notes?: string | null;
}

export interface SeatAllocation {
  id: string;
  admissionCycleId: string;
  applicationId: string;
  applicationNumber: string;
  applicantName: string;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  allocatedCategory: ReservationCategory;
  meritRankSnapshot: number;
  waitlistPosition?: number | null;
  status: SeatAllocationStatus;
  allocatedAtUtc: string;
  expiresAtUtc?: string | null;
  remarks?: string | null;
}

export interface AdmissionOfferLetter {
  id: string;
  applicationId: string;
  seatAllocationId: string;
  offerNumber: string;
  templateCode?: string | null;
  subjectLine: string;
  renderedBody: string;
  tuitionFeeSummary: string;
  validUntilUtc: string;
  status: OfferLetterStatus;
  issuedAtUtc: string;
  respondedAtUtc?: string | null;
}

export interface EnrolledStudentRecord {
  id: string;
  applicationId: string;
  studentIdNumber: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  academicYearName: string;
  courseName: string;
  branchName?: string | null;
  sectionName?: string | null;
  category: ReservationCategory;
  admissionDate: string;
  enrolledAtUtc: string;
}

export interface AdmissionApplicationDetail {
  id: string;
  collegeId: string;
  collegeName: string;
  admissionCycleId: string;
  admissionCycleTitle: string;
  applicationNumber: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  dateOfBirth: string;
  gender: string;
  address: string;
  city: string;
  state: string;
  country: string;
  guardianName?: string | null;
  guardianPhone?: string | null;
  category: ReservationCategory;
  previousQualification: string;
  previousInstitution: string;
  previousBoard?: string | null;
  previousPercentage: number;
  passingYear: number;
  preferredCourseId: string;
  preferredCourseName: string;
  preferredBranchId?: string | null;
  preferredBranchName?: string | null;
  secondCourseId?: string | null;
  secondCourseName?: string | null;
  secondBranchId?: string | null;
  secondBranchName?: string | null;
  customFormValues: Record<string, string>;
  entranceExamScore?: number | null;
  meritScore: number;
  meritRank?: number | null;
  currentStage: AdmissionStage;
  isEligible?: boolean | null;
  eligibilityNotes?: string | null;
  reviewNotes?: string | null;
  rejectionReason?: string | null;
  applicationFeePaid: boolean;
  admissionFeePaid: boolean;
  requiredApplicationFee: number;
  requiredAdmissionFee: number;
  currencyCode: string;
  generatedStudentId?: string | null;
  assignedSectionId?: string | null;
  submittedAtUtc?: string | null;
  approvedAtUtc?: string | null;
  enrolledAtUtc?: string | null;
  workflowStages: AdmissionWorkflowStageConfig[];
  documents: AdmissionDocument[];
  payments: AdmissionPayment[];
  seatAllocation?: SeatAllocation | null;
  offerLetter?: AdmissionOfferLetter | null;
  enrolledRecord?: EnrolledStudentRecord | null;
  timeline: AdmissionApplicationHistory[];
}

export interface MeritListEntry {
  rank: number;
  applicationId: string;
  applicationNumber: string;
  applicantName: string;
  category: ReservationCategory;
  courseName: string;
  previousPercentage: number;
  entranceExamScore?: number | null;
  meritScore: number;
  currentStage: AdmissionStage;
}

export interface SeatAllocationRunSummary {
  totalEvaluated: number;
  allocatedCount: number;
  waitlistedCount: number;
  allocations: SeatAllocation[];
}

export interface AdmissionReport {
  collegeId: string;
  collegeName: string;
  admissionCycleId?: string | null;
  totalApplications: number;
  eligibleCount: number;
  allocatedSeatsCount: number;
  waitlistedCount: number;
  approvedCount: number;
  enrolledCount: number;
  rejectedCount: number;
  totalApplicationFeesCollected: number;
  totalAdmissionFeesCollected: number;
  funnelByStage: { stage: AdmissionStage; label: string; count: number }[];
  courseBreakdown: {
    courseId: string;
    courseCode: string;
    courseName: string;
    totalApplicants: number;
    totalSeats: number;
    allocatedSeats: number;
    waitlistedCount: number;
    enrolledCount: number;
  }[];
  categoryDistribution: { category: ReservationCategory; count: number }[];
}

export interface PublicCollegeAnnouncement {
  collegeId: string;
  slug: string;
  name: string;
  shortName?: string | null;
  city?: string | null;
  country?: string | null;
  primaryColor: string;
  openCycleCount: number;
  openCycleTitles: string[];
}

export interface PublicCourseOption {
  courseId: string;
  code: string;
  name: string;
  programName: string;
  intakeCapacity: number;
  branches: { branchId: string; code: string; name: string }[];
}

export interface PublicAdmissionCycle {
  id: string;
  code: string;
  title: string;
  announcementSummary: string;
  startDate: string;
  endDate: string;
  applicationFeeAmount: number;
  admissionFeeAmount: number;
  currencyCode: string;
  defaultMinimumPercentage: number;
  requiresEntranceExam: boolean;
  requiresCounseling: boolean;
  workflowStages: AdmissionWorkflowStageConfig[];
  formConfig?: AdmissionFormConfig | null;
  quotaRules: AdmissionQuotaRule[];
  entranceExams: EntranceExam[];
  counselingSessions: CounselingSession[];
}

export interface PublicCollegePortal {
  collegeId: string;
  slug: string;
  name: string;
  shortName?: string | null;
  primaryColor: string;
  secondaryColor: string;
  city?: string | null;
  country?: string | null;
  websiteUrl?: string | null;
  primaryEmail: string;
  openCycles: PublicAdmissionCycle[];
  courses: PublicCourseOption[];
}

export interface SubmitPublicApplicationPayload {
  admissionCycleId: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  dateOfBirth: string;
  gender: string;
  address: string;
  city: string;
  state: string;
  country: string;
  guardianName?: string | null;
  guardianPhone?: string | null;
  category: ReservationCategory;
  previousQualification: string;
  previousInstitution: string;
  previousBoard?: string | null;
  previousPercentage: number;
  passingYear: number;
  preferredCourseId: string;
  preferredBranchId?: string | null;
  secondCourseId?: string | null;
  secondBranchId?: string | null;
  customFormValues?: Record<string, string>;
  submitImmediately: boolean;
}

export interface SubmitPublicApplicationResponse {
  applicationId: string;
  applicationNumber: string;
  trackingAccessCode: string;
  applicationFeeAmount: number;
  currencyCode: string;
  detail: AdmissionApplicationDetail;
}
