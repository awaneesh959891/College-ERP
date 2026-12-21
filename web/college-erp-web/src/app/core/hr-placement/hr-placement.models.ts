export type HrEmploymentType = 'FullTime' | 'PartTime' | 'Contract' | 'Visiting' | 'Intern';
export type HrEmploymentStatus = 'Onboarding' | 'Active' | 'Probation' | 'OnNotice' | 'Exited' | 'Terminated';
export type HrLeaveRequestStatus = 'Pending' | 'ManagerApproved' | 'Approved' | 'Rejected' | 'Cancelled';
export type HrAttendanceStatus = 'Present' | 'Absent' | 'HalfDay' | 'OnLeave' | 'WorkFromHome' | 'Holiday';
export type PayrollPayFrequency = 'Monthly' | 'BiWeekly';
export type SalaryComponentKind = 'Earning' | 'Deduction';
export type SalaryComponentValueType = 'FixedAmount' | 'PercentageOfBase' | 'PercentageOfGross';
export type StatutoryRuleCategory =
  | 'IncomeTaxSlab'
  | 'SocialSecurity'
  | 'HealthInsurance'
  | 'Pension'
  | 'ProfessionalTax'
  | 'OtherStatutory';
export type StatutoryCalculationMethod =
  | 'FlatAmount'
  | 'PercentageOfBase'
  | 'PercentageOfGross'
  | 'ProgressiveSlab';
export type StatutoryRuleParty = 'EmployeeDeduction' | 'EmployerContribution';
export type PayrollRunStatus = 'Draft' | 'Processed' | 'Approved' | 'Paid';
export type ReimbursementStatus = 'Submitted' | 'Approved' | 'Rejected' | 'Reimbursed';
export type HrExitType = 'Resignation' | 'Retirement' | 'Termination' | 'ContractEnd';
export type HrExitStatus = 'Submitted' | 'Approved' | 'ClearanceInProgress' | 'Completed' | 'Withdrawn';

export type CompanyTier = 'Dream' | 'Tier1' | 'Tier2' | 'Startup' | 'PublicSector';
export type CompanyStatus = 'PendingVerification' | 'Approved' | 'Suspended';
export type OpportunityType = 'FullTime' | 'Internship' | 'InternshipToPrePlacement';
export type PlacementDriveStatus = 'Draft' | 'Open' | 'InProgress' | 'Completed' | 'Closed';
export type PlacementApplicationStatus =
  | 'Applied'
  | 'Shortlisted'
  | 'Interviewing'
  | 'Selected'
  | 'Rejected'
  | 'Withdrawn';
export type InterviewMode = 'InPerson' | 'VideoCall' | 'Phone' | 'TechnicalAssessment';
export type InterviewStatus = 'Scheduled' | 'Completed' | 'Cancelled' | 'NoShow';
export type InterviewOutcome = 'Pending' | 'Passed' | 'Failed' | 'OnHold';
export type OfferLetterStatus = 'Issued' | 'Accepted' | 'Declined' | 'Revoked' | 'Expired';
export type InternshipStatus = 'Active' | 'Completed' | 'ConvertedToFullTime' | 'Terminated';

export interface HrDesignationDto {
  id: string;
  code: string;
  title: string;
  gradeLevel: string;
  minMonthlySalary: number;
  maxMonthlySalary: number;
  isActive: boolean;
}

export interface CreateHrDesignationRequest {
  collegeId?: string | null;
  code: string;
  title: string;
  gradeLevel: string;
  minMonthlySalary: number;
  maxMonthlySalary: number;
}

export interface HrDepartmentSummaryDto {
  id: string;
  code: string;
  name: string;
  activeEmployeesCount: number;
}

export interface HrEmployeeDto {
  id: string;
  employeeCode: string;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  userId?: string | null;
  departmentId?: string | null;
  departmentName?: string | null;
  designationId?: string | null;
  designationTitle?: string | null;
  reportingManagerId?: string | null;
  reportingManagerName?: string | null;
  salaryStructureId?: string | null;
  salaryStructureName?: string | null;
  dateOfJoining: string;
  employmentType: HrEmploymentType;
  status: HrEmploymentStatus;
  baseMonthlySalary: number;
  annualCtc: number;
  currencyCode: string;
  bankName?: string | null;
  bankAccountMasked?: string | null;
  taxIdentifier?: string | null;
  onboardingChecklistCompleted: boolean;
  onboardedAtUtc?: string | null;
  exitDate?: string | null;
}

export interface OnboardEmployeeRequest {
  collegeId?: string | null;
  employeeCode: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  dateOfJoining: string;
  employmentType: HrEmploymentType;
  departmentId?: string | null;
  designationId?: string | null;
  reportingManagerId?: string | null;
  salaryStructureId?: string | null;
  baseMonthlySalary: number;
  annualCtc: number;
  currencyCode: string;
  bankName?: string | null;
  bankAccountMasked?: string | null;
  taxIdentifier?: string | null;
  userId?: string | null;
  facultyProfileId?: string | null;
  markOnboardingCompleted: boolean;
}

export interface HrLeavePolicyDto {
  id: string;
  code: string;
  name: string;
  annualAllocationDays: number;
  maxCarryForwardDays: number;
  isPaidLeave: boolean;
  requiredApprovalSteps: number;
  approvalWorkflowId?: string | null;
  isActive: boolean;
}

export interface CreateHrLeavePolicyRequest {
  collegeId?: string | null;
  code: string;
  name: string;
  annualAllocationDays: number;
  maxCarryForwardDays: number;
  isPaidLeave: boolean;
  requiredApprovalSteps: number;
  approvalWorkflowId?: string | null;
}

export interface HrLeaveRequestDto {
  id: string;
  requestNumber: string;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  leavePolicyId: string;
  leavePolicyName: string;
  fromDate: string;
  toDate: string;
  totalDays: number;
  reason: string;
  currentApprovalStep: number;
  totalApprovalSteps: number;
  status: HrLeaveRequestStatus;
  approvalNotes?: string | null;
  approvedBy?: string | null;
  approvedAtUtc?: string | null;
}

export interface CreateHrLeaveRequest {
  collegeId?: string | null;
  employeeId?: string | null;
  leavePolicyId: string;
  fromDate: string;
  toDate: string;
  reason: string;
}

export interface ReviewHrLeaveRequest {
  collegeId?: string | null;
  approve: boolean;
  notes?: string | null;
}

export interface HrAttendanceRecordDto {
  id: string;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  attendanceDate: string;
  status: HrAttendanceStatus;
  checkInAtUtc?: string | null;
  checkOutAtUtc?: string | null;
  workedHours: number;
  overtimeHours: number;
  remarks?: string | null;
}

export interface RecordHrAttendanceRequest {
  collegeId?: string | null;
  employeeId: string;
  attendanceDate: string;
  status: HrAttendanceStatus;
  checkInAtUtc?: string | null;
  checkOutAtUtc?: string | null;
  workedHours: number;
  overtimeHours: number;
  remarks?: string | null;
}

export interface HrEmployeeDocumentDto {
  id: string;
  employeeId: string;
  employeeName: string;
  documentType: string;
  title: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  isVerified: boolean;
  verifiedBy?: string | null;
  expiryDate?: string | null;
}

export interface HrExitRequestDto {
  id: string;
  exitNumber: string;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  resignationDate: string;
  requestedLastWorkingDate: string;
  approvedLastWorkingDate?: string | null;
  exitType: HrExitType;
  reason: string;
  status: HrExitStatus;
  itClearanceDone: boolean;
  financeClearanceDone: boolean;
  libraryClearanceDone: boolean;
  hrExitInterviewDone: boolean;
  fullAndFinalAmount: number;
  settlementNotes?: string | null;
  approvedBy?: string | null;
  approvedAtUtc?: string | null;
}

export interface CreateHrExitRequest {
  collegeId?: string | null;
  employeeId?: string | null;
  resignationDate: string;
  requestedLastWorkingDate: string;
  exitType: HrExitType;
  reason: string;
}

export interface UpdateHrExitClearanceRequest {
  collegeId?: string | null;
  itClearanceDone: boolean;
  financeClearanceDone: boolean;
  libraryClearanceDone: boolean;
  hrExitInterviewDone: boolean;
  fullAndFinalAmount: number;
  settlementNotes?: string | null;
  markCompleted: boolean;
}

export interface HrReportDto {
  collegeName: string;
  totalEmployees: number;
  activeEmployees: number;
  onboardingEmployees: number;
  onNoticeOrExited: number;
  pendingLeaveRequests: number;
  openExitRequests: number;
  pendingReimbursements: number;
  monthlyPayrollRunTotal: number;
  byDepartment: HrDepartmentSummaryDto[];
  employees: HrEmployeeDto[];
}

export interface HrPayrollConfigurationDto {
  id: string;
  currencyCode: string;
  payFrequency: PayrollPayFrequency;
  standardWorkingDaysPerMonth: number;
  payDayOfMonth: number;
  autoDeductUnpaidLeave: boolean;
  isActive: boolean;
}

export interface UpsertHrPayrollConfigurationRequest {
  collegeId?: string | null;
  currencyCode: string;
  payFrequency: PayrollPayFrequency;
  standardWorkingDaysPerMonth: number;
  payDayOfMonth: number;
  autoDeductUnpaidLeave: boolean;
}

export interface StatutoryTaxSlab {
  minAnnualAmount: number;
  maxAnnualAmount?: number | null;
  ratePercent: number;
  flatAddition: number;
}

export interface StatutoryRuleDto {
  id: string;
  code: string;
  name: string;
  category: StatutoryRuleCategory;
  calculationMethod: StatutoryCalculationMethod;
  appliesTo: StatutoryRuleParty;
  ratePercent: number;
  flatAmount: number;
  wageCeiling?: number | null;
  minThreshold?: number | null;
  progressiveSlabsJson?: string | null;
  displayOrder: number;
  isActive: boolean;
}

export interface CreateStatutoryRuleRequest {
  collegeId?: string | null;
  code: string;
  name: string;
  category: StatutoryRuleCategory;
  calculationMethod: StatutoryCalculationMethod;
  appliesTo: StatutoryRuleParty;
  ratePercent: number;
  flatAmount: number;
  wageCeiling?: number | null;
  minThreshold?: number | null;
  progressiveSlabs?: StatutoryTaxSlab[] | null;
  displayOrder: number;
}

export interface SalaryComponentInput {
  name: string;
  kind: SalaryComponentKind;
  valueType: SalaryComponentValueType;
  value: number;
  isTaxable: boolean;
  displayOrder: number;
}

export interface SalaryComponentDto extends SalaryComponentInput {
  id: string;
}

export interface SalaryStructureDto {
  id: string;
  code: string;
  name: string;
  description?: string | null;
  isActive: boolean;
  components: SalaryComponentDto[];
}

export interface CreateSalaryStructureRequest {
  collegeId?: string | null;
  code: string;
  name: string;
  description?: string | null;
  components: SalaryComponentInput[];
}

export interface HrPayrollRunDto {
  id: string;
  runNumber: string;
  year: number;
  month: number;
  currencyCode: string;
  status: PayrollRunStatus;
  totalEmployees: number;
  totalGrossPay: number;
  totalDeductions: number;
  totalEmployerContributions: number;
  totalNetPay: number;
  processedAtUtc: string;
  approvedBy?: string | null;
  approvedAtUtc?: string | null;
  paidAtUtc?: string | null;
}

export interface HrPayslipLineDto {
  name: string;
  amount: number;
}

export interface EvaluatedStatutoryRule {
  code: string;
  name: string;
  category: StatutoryRuleCategory;
  appliesTo: StatutoryRuleParty;
  amount: number;
}

export interface HrPayslipDto {
  id: string;
  payslipNumber: string;
  payrollRunId: string;
  year: number;
  month: number;
  currencyCode: string;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  payableDays: number;
  lopDays: number;
  baseSalary: number;
  grossEarnings: number;
  approvedReimbursementsAmount: number;
  preTaxDeductions: number;
  statutoryDeductions: number;
  employerContributions: number;
  netPay: number;
  earningsBreakdown: HrPayslipLineDto[];
  deductionsBreakdown: HrPayslipLineDto[];
  statutoryBreakdown: EvaluatedStatutoryRule[];
}

export interface HrReimbursementClaimDto {
  id: string;
  claimNumber: string;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  category: string;
  expenseDate: string;
  amount: number;
  currencyCode: string;
  description: string;
  status: ReimbursementStatus;
  reviewedBy?: string | null;
  reviewedAtUtc?: string | null;
  reviewNotes?: string | null;
  paidInPayrollRunId?: string | null;
}

export interface CreateReimbursementClaimRequest {
  collegeId?: string | null;
  employeeId?: string | null;
  category: string;
  expenseDate: string;
  amount: number;
  description: string;
}

export interface PlacementRecruiterDto {
  id: string;
  companyId: string;
  companyName: string;
  fullName: string;
  designation: string;
  email: string;
  phoneNumber: string;
  isPrimaryContact: boolean;
  isActive: boolean;
}

export interface PlacementCompanyDto {
  id: string;
  code: string;
  name: string;
  industry: string;
  websiteUrl?: string | null;
  headquartersCity?: string | null;
  tier: CompanyTier;
  status: CompanyStatus;
  description?: string | null;
  recruiters: PlacementRecruiterDto[];
}

export interface CreatePlacementCompanyRequest {
  collegeId?: string | null;
  code: string;
  name: string;
  industry: string;
  websiteUrl?: string | null;
  headquartersCity?: string | null;
  tier: CompanyTier;
  description?: string | null;
}

export interface CreatePlacementRecruiterRequest {
  collegeId?: string | null;
  fullName: string;
  designation: string;
  email: string;
  phoneNumber: string;
  isPrimaryContact: boolean;
}

export interface PlacementDriveDto {
  id: string;
  driveCode: string;
  companyId: string;
  companyName: string;
  recruiterId?: string | null;
  recruiterName?: string | null;
  title: string;
  jobRole: string;
  opportunityType: OpportunityType;
  location: string;
  packageCtcMin: number;
  packageCtcMax: number;
  currencyCode: string;
  applicationDeadlineUtc: string;
  driveDateUtc?: string | null;
  status: PlacementDriveStatus;
  selectionStagesCsv: string;
  minimumCgpa: number;
  maxActiveBacklogs: number;
  allowedBranchIdsCsv?: string | null;
  minimumYearOfStudy?: number | null;
  allowAlumni: boolean;
  applicationsCount: number;
  offersIssuedCount: number;
}

export interface CreatePlacementDriveRequest {
  collegeId?: string | null;
  driveCode: string;
  companyId: string;
  recruiterId?: string | null;
  academicYearId?: string | null;
  title: string;
  jobRole: string;
  opportunityType: OpportunityType;
  location: string;
  packageCtcMin: number;
  packageCtcMax: number;
  currencyCode: string;
  applicationDeadlineUtc: string;
  driveDateUtc?: string | null;
  selectionStagesCsv?: string | null;
  minimumCgpa: number;
  maxActiveBacklogs: number;
  allowedBranchIdsCsv?: string | null;
  minimumYearOfStudy?: number | null;
  allowAlumni: boolean;
  description?: string | null;
}

export interface DriveEligibilityCheckDto {
  driveId: string;
  studentId: string;
  studentName: string;
  isEligible: boolean;
  studentCgpa: number;
  studentActiveBacklogs: number;
  failureReasons: string[];
}

export interface StudentResumeDto {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  title: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  skillsCsv?: string | null;
  portfolioUrl?: string | null;
  isDefault: boolean;
  isVerified: boolean;
  verifiedBy?: string | null;
}

export interface PlacementApplicationDto {
  id: string;
  applicationNumber: string;
  placementDriveId: string;
  driveTitle: string;
  companyName: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  studentResumeId?: string | null;
  currentStage: string;
  status: PlacementApplicationStatus;
  studentCgpaSnapshot: number;
  activeBacklogsSnapshot: number;
  stageNotes?: string | null;
  appliedAtUtc: string;
}

export interface PlacementInterviewScheduleDto {
  id: string;
  placementDriveId: string;
  driveTitle: string;
  placementApplicationId: string;
  studentName: string;
  roundName: string;
  roundNumber: number;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  mode: InterviewMode;
  locationOrMeetingLink: string;
  panelMembers: string;
  status: InterviewStatus;
  outcome: InterviewOutcome;
  feedbackScore?: number | null;
  feedbackNotes?: string | null;
}

export interface PlacementOfferLetterDto {
  id: string;
  offerNumber: string;
  placementDriveId: string;
  driveTitle: string;
  placementApplicationId: string;
  companyId: string;
  companyName: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  jobTitle: string;
  annualPackageCtc: number;
  currencyCode: string;
  joiningDate?: string | null;
  offerIssuedAtUtc: string;
  acceptanceDeadlineDate?: string | null;
  status: OfferLetterStatus;
  studentResponseAtUtc?: string | null;
  offerDocumentFileName?: string | null;
  remarks?: string | null;
}

export interface StudentInternshipDto {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  companyId?: string | null;
  companyName: string;
  roleTitle: string;
  startDate: string;
  endDate?: string | null;
  monthlyStipend: number;
  currencyCode: string;
  facultyMentorName?: string | null;
  industrySupervisorName?: string | null;
  status: InternshipStatus;
  evaluationRemarks?: string | null;
}

export interface AlumniPlacementRecordDto {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  graduationYear: number;
  companyName: string;
  jobTitle: string;
  location?: string | null;
  annualPackage?: number | null;
  currencyCode: string;
  employmentStartDate: string;
  isCurrentRole: boolean;
  isHigherStudies: boolean;
  institutionName?: string | null;
  linkedInUrl?: string | null;
  verifiedBy?: string | null;
}

export interface CompanyPlacementCountDto {
  companyName: string;
  applicationsCount: number;
  offersCount: number;
}

export interface PlacementStatisticsDto {
  collegeName: string;
  totalCompanies: number;
  openDrivesCount: number;
  totalApplications: number;
  offersIssuedCount: number;
  offersAcceptedCount: number;
  placementRatePercent: number;
  averagePackageCtc: number;
  highestPackageCtc: number;
  activeInternshipsCount: number;
  alumniRecordsCount: number;
  byCompany: CompanyPlacementCountDto[];
}
