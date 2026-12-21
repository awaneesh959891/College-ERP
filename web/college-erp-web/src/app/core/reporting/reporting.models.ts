export type ReportCategory =
  | 'Admissions'
  | 'Enrollment'
  | 'Attendance'
  | 'AcademicPerformance'
  | 'ExaminationResults'
  | 'FeeCollection'
  | 'OutstandingDues'
  | 'FacultyWorkload'
  | 'LibraryUsage'
  | 'HostelOccupancy'
  | 'TransportUtilization'
  | 'PlacementStatistics'
  | 'SubscriptionAnalytics';

export type ReportExportFormat = 'Pdf' | 'Excel' | 'Csv';
export type ReportRunStatus = 'Queued' | 'Processing' | 'Completed' | 'Failed';
export type ReportScheduleFrequency = 'Daily' | 'Weekly' | 'Monthly';

export interface ReportFilterRequest {
  collegeId?: string | null;
  category: ReportCategory;
  fromDateUtc?: string | null;
  toDateUtc?: string | null;
  departmentId?: string | null;
  courseId?: string | null;
  statusFilter?: string | null;
  searchText?: string | null;
  groupBy?: string | null;
  drillDownDimension?: string | null;
  drillDownValue?: string | null;
}

export interface ReportKpiDto {
  label: string;
  value: string;
  hint?: string | null;
  tone: string;
}

export interface ReportChartPointDto {
  label: string;
  value: number;
  subLabel?: string | null;
  drillDownDimension?: string | null;
  drillDownValue?: string | null;
  colorHex?: string | null;
}

export interface ReportDataResultDto {
  category: ReportCategory;
  title: string;
  subtitle: string;
  appliedFiltersSummary: string;
  generatedAtUtc: string;
  totalRows: number;
  kpis: ReportKpiDto[];
  primarySeries: ReportChartPointDto[];
  distributionSlices: ReportChartPointDto[];
  columns: string[];
  rows: string[][];
}

export interface RoleCategoryHighlightDto {
  category: ReportCategory;
  title: string;
  primaryMetricLabel: string;
  primaryMetricValue: string;
  secondaryDetail: string;
}

export interface ReportExecutionRecordDto {
  id: string;
  reportCode: string;
  title: string;
  category: ReportCategory;
  format: ReportExportFormat;
  status: ReportRunStatus;
  isBackgroundJob: boolean;
  scheduledReportId?: string | null;
  rowCount: number;
  fileName?: string | null;
  contentType?: string | null;
  fileSizeBytes: number;
  requestedByEmail: string;
  startedAtUtc?: string | null;
  completedAtUtc?: string | null;
  errorMessage?: string | null;
  downloadCount: number;
  lastDownloadedAtUtc?: string | null;
  lastDownloadedBy?: string | null;
  createdAtUtc: string;
}

export interface RoleDashboardDto {
  persona: string;
  collegeName: string;
  allowedCategories: ReportCategory[];
  headlineKpis: ReportKpiDto[];
  categoryHighlights: RoleCategoryHighlightDto[];
  recentRuns: ReportExecutionRecordDto[];
}

export interface ReportDownloadLogDto {
  id: string;
  reportExecutionRecordId: string;
  reportCode: string;
  category: ReportCategory;
  format: ReportExportFormat;
  downloadedByEmail: string;
  downloadedAtUtc: string;
  ipAddress?: string | null;
}

export interface ScheduledReportDto {
  id: string;
  code: string;
  name: string;
  category: ReportCategory;
  format: ReportExportFormat;
  frequency: ReportScheduleFrequency;
  scheduleLabel: string;
  recipientsCsv: string;
  isActive: boolean;
  nextRunAtUtc: string;
  lastRunAtUtc?: string | null;
  lastExecutionRecordId?: string | null;
  runCount: number;
  createdByEmail: string;
}

export interface ReportQueueProcessSummaryDto {
  queuedRunsProcessed: number;
  dueSchedulesExecuted: number;
  failedCount: number;
}
