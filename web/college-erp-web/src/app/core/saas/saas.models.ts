export type CollegeStatus =
  | 'PendingApproval'
  | 'Onboarding'
  | 'Active'
  | 'Inactive'
  | 'Suspended'
  | 'Rejected';

export type SubscriptionStatus =
  | 'Trial'
  | 'Active'
  | 'PastDue'
  | 'GracePeriod'
  | 'Suspended'
  | 'Cancelled'
  | 'Expired';

export type BillingCycle = 'Monthly' | 'Quarterly' | 'Annual';
export type AcademicSystemType = 'Semester' | 'Trimester' | 'Annual' | 'Quarter';
export type GradingScaleType = 'Gpa4' | 'Cgpa10' | 'Percentage' | 'LetterGrade';
export type DataExportStatus = 'Pending' | 'Processing' | 'Completed' | 'Failed';

export interface SaasFeatureDefinition {
  key: string;
  name: string;
  category: string;
  description: string;
  minimumTier: string;
}

export interface TenantEntitlements {
  collegeId?: string | null;
  planCode?: string | null;
  planName?: string | null;
  subscriptionStatus?: string | null;
  isPlatformScope: boolean;
  effectiveFeatures: Record<string, boolean>;
}

export interface SubscriptionPlan {
  id: string;
  code: string;
  name: string;
  description: string;
  monthlyPrice: number;
  annualPrice: number;
  currencyCode: string;
  trialDays: number;
  isPublic: boolean;
  isActive: boolean;
  sortOrder: number;
  maxCampuses: number;
  maxUsers: number;
  maxStudents: number;
  maxFaculty: number;
  maxStorageMb: number;
  features: string[];
  activeCollegeCount: number;
}

export interface CollegeSubscription {
  id: string;
  collegeId: string;
  subscriptionPlanId: string;
  planCode: string;
  planName: string;
  status: SubscriptionStatus;
  billingCycle: BillingCycle;
  startsAtUtc: string;
  currentPeriodStartUtc: string;
  currentPeriodEndUtc: string;
  trialEndsAtUtc?: string | null;
  cancelledAtUtc?: string | null;
  autoRenew: boolean;
  unitPriceSnapshot: number;
  currencyCode: string;
  customMaxCampuses?: number | null;
  customMaxUsers?: number | null;
  customMaxStudents?: number | null;
  customMaxFaculty?: number | null;
  customMaxStorageMb?: number | null;
  notes?: string | null;
}

export interface CollegeUsage {
  collegeId: string;
  campusesUsed: number;
  maxCampuses: number;
  usersUsed: number;
  maxUsers: number;
  maxStudents: number;
  maxFaculty: number;
  storageUsedMb: number;
  maxStorageMb: number;
}

export interface Campus {
  id: string;
  collegeId: string;
  code: string;
  name: string;
  addressLine1?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  phoneNumber?: string | null;
  email?: string | null;
  studentCapacity?: number | null;
  isMainCampus: boolean;
  isActive: boolean;
  createdAtUtc: string;
}

export interface CollegeListItem {
  id: string;
  code: string;
  slug: string;
  name: string;
  shortName?: string | null;
  primaryContactName: string;
  primaryEmail: string;
  city?: string | null;
  country?: string | null;
  status: CollegeStatus;
  onboardingStep: number;
  primaryColor: string;
  hasLogo: boolean;
  subscriptionPlanName?: string | null;
  subscriptionStatus?: SubscriptionStatus | null;
  campusCount: number;
  activeUserCount: number;
  createdAtUtc: string;
}

export interface CollegeDetail {
  id: string;
  code: string;
  slug: string;
  name: string;
  shortName?: string | null;
  affiliationNumber?: string | null;
  accreditationGrade?: string | null;
  establishedYear?: number | null;
  websiteUrl?: string | null;
  primaryContactName: string;
  primaryEmail: string;
  supportEmail?: string | null;
  phoneNumber?: string | null;
  addressLine1?: string | null;
  addressLine2?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  primaryColor: string;
  secondaryColor: string;
  accentColor: string;
  themeMode: string;
  customDomain?: string | null;
  customCssNotes?: string | null;
  hasLogo: boolean;
  logoFileName?: string | null;
  academicYearStartMonth: string;
  currentAcademicYear: string;
  academicSystem: AcademicSystemType;
  gradingScale: GradingScaleType;
  minimumAttendancePercentage: number;
  timeZone: string;
  currencyCode: string;
  locale: string;
  status: CollegeStatus;
  onboardingStep: number;
  approvedAtUtc?: string | null;
  approvedBy?: string | null;
  rejectedAtUtc?: string | null;
  rejectionReason?: string | null;
  suspendedAtUtc?: string | null;
  suspensionReason?: string | null;
  subscription?: CollegeSubscription | null;
  usage: CollegeUsage;
  campuses: Campus[];
  effectiveFeatures: Record<string, boolean>;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
}

export interface CollegeSetting {
  id: string;
  category: string;
  key: string;
  value: string;
  valueType: string;
  description?: string | null;
  isSecret: boolean;
  updatedAtUtc?: string | null;
}

export interface CollegeFeatureOverride {
  id: string;
  featureKey: string;
  isEnabled: boolean;
  reason?: string | null;
  expiresAtUtc?: string | null;
  updatedAtUtc?: string | null;
}

export interface TenantDataExport {
  id: string;
  tenantId: string;
  requestedByEmail: string;
  status: DataExportStatus;
  format: string;
  includeSectionsCsv: string;
  fileName?: string | null;
  fileSizeBytes?: number | null;
  createdAtUtc: string;
  completedAtUtc?: string | null;
  expiresAtUtc?: string | null;
  failureReason?: string | null;
}

export interface ChartSlice {
  label: string;
  count: number;
  colorToken: string;
}

export interface PlanBreakdown {
  planCode: string;
  planName: string;
  collegeCount: number;
  estimatedMonthlyRevenue: number;
}

export interface MonthlyTrendPoint {
  monthLabel: string;
  newColleges: number;
}

export interface SaasAuditLog {
  id: string;
  tenantId?: string | null;
  actorId: string;
  action: string;
  entityName: string;
  entityId: string;
  correlationId?: string | null;
  occurredAtUtc: string;
}

export interface SaasDashboard {
  totalColleges: number;
  activeColleges: number;
  onboardingColleges: number;
  pendingApprovals: number;
  suspendedColleges: number;
  totalCampuses: number;
  totalUsersAcrossTenants: number;
  trialSubscriptions: number;
  activeSubscriptions: number;
  estimatedMonthlyRecurringRevenue: number;
  statusBreakdown: ChartSlice[];
  planBreakdown: PlanBreakdown[];
  onboardingTrend: MonthlyTrendPoint[];
  pendingApprovalQueue: CollegeListItem[];
  recentActivity: SaasAuditLog[];
}

export interface RegisterCollegePayload {
  code: string;
  slug: string;
  name: string;
  shortName?: string | null;
  primaryContactName: string;
  primaryEmail: string;
  phoneNumber?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  subscriptionPlanId?: string | null;
  billingCycle: BillingCycle;
}

export interface CreateCollegePayload {
  code: string;
  slug: string;
  name: string;
  shortName?: string | null;
  primaryContactName: string;
  primaryEmail: string;
  phoneNumber?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  subscriptionPlanId: string;
  billingCycle: BillingCycle;
  startTrial: boolean;
  activateImmediately: boolean;
  assignOwnerFirstName?: string | null;
  assignOwnerLastName?: string | null;
  assignOwnerEmail?: string | null;
}
