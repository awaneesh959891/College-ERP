export type DegreeLevel = 'Diploma' | 'Undergraduate' | 'Postgraduate' | 'Doctorate' | 'Certificate';
export type CourseDeliveryMode = 'FullTime' | 'PartTime' | 'Online' | 'Hybrid';
export type AcademicPeriodStatus = 'Planned' | 'Active' | 'Completed' | 'Archived';
export type SubjectType = 'Theory' | 'Practical' | 'Lab' | 'Elective' | 'Project' | 'Seminar';
export type BuildingBlockType =
  | 'Academic'
  | 'Administrative'
  | 'Laboratory'
  | 'Library'
  | 'Hostel'
  | 'Auditorium'
  | 'Mixed';
export type ClassroomType =
  | 'LectureHall'
  | 'Laboratory'
  | 'SeminarRoom'
  | 'ComputerLab'
  | 'SmartClass'
  | 'Auditorium'
  | 'Studio';
export type HolidayType = 'National' | 'Regional' | 'Institutional' | 'AcademicBreak' | 'ExamBreak';
export type CalendarEventType =
  | 'Orientation'
  | 'ClassesStart'
  | 'ClassesEnd'
  | 'MidtermExam'
  | 'FinalExam'
  | 'Registration'
  | 'Convocation'
  | 'Workshop'
  | 'Deadline'
  | 'Other';
export type NoticeCategory = 'General' | 'Academic' | 'Examination' | 'Events' | 'Emergency' | 'Administrative';
export type NoticePriority = 'Low' | 'Normal' | 'High' | 'Urgent';
export type NoticeAudience = 'All' | 'Students' | 'Faculty' | 'Staff' | 'Parents' | 'Department';
export type DocumentTemplateCategory =
  | 'Certificate'
  | 'Letter'
  | 'Notice'
  | 'IdCard'
  | 'Transcript'
  | 'Receipt'
  | 'Offer';
export type WorkflowModule =
  | 'Admissions'
  | 'Leave'
  | 'FeeWaiver'
  | 'TransferCertificate'
  | 'NoticePublish'
  | 'DocumentIssue'
  | 'Custom';

export interface AdminPagedQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
  collegeId?: string | null;
  isActive?: boolean | null;
  parentId?: string | null;
  secondaryParentId?: string | null;
  category?: string | null;
  status?: string | null;
}

export interface BulkImportRowError {
  rowNumber: number;
  identifier: string;
  error: string;
}

export interface BulkImportResult {
  totalRows: number;
  importedCount: number;
  skippedCount: number;
  errors: BulkImportRowError[];
}

export interface AdminOverview {
  collegeId: string;
  collegeName: string;
  campusCount: number;
  departmentCount: number;
  programCount: number;
  courseCount: number;
  branchCount: number;
  subjectCount: number;
  sectionCount: number;
  buildingCount: number;
  classroomCount: number;
  holidayCount: number;
  calendarEventCount: number;
  publishedNoticeCount: number;
  documentTemplateCount: number;
  activeWorkflowCount: number;
  configuredWorkingDaysCount: number;
  currentAcademicYearName?: string | null;
  currentSemesterName?: string | null;
}

export interface Department {
  id: string;
  campusId?: string | null;
  campusName?: string | null;
  code: string;
  name: string;
  shortName?: string | null;
  headOfDepartmentName?: string | null;
  email?: string | null;
  phoneNumber?: string | null;
  description?: string | null;
  isActive: boolean;
  createdAtUtc: string;
}

export interface UpsertDepartmentPayload {
  collegeId?: string | null;
  campusId?: string | null;
  code: string;
  name: string;
  shortName?: string | null;
  headOfDepartmentName?: string | null;
  email?: string | null;
  phoneNumber?: string | null;
  description?: string | null;
  isActive: boolean;
}

export interface AcademicProgram {
  id: string;
  departmentId: string;
  departmentName: string;
  code: string;
  name: string;
  degreeLevel: DegreeLevel;
  durationYears: number;
  totalSemesters: number;
  totalCredits: number;
  description?: string | null;
  isActive: boolean;
  createdAtUtc: string;
}

export interface UpsertAcademicProgramPayload {
  collegeId?: string | null;
  departmentId: string;
  code: string;
  name: string;
  degreeLevel: DegreeLevel;
  durationYears: number;
  totalSemesters: number;
  totalCredits: number;
  description?: string | null;
  isActive: boolean;
}

export interface Course {
  id: string;
  programId: string;
  programName: string;
  code: string;
  name: string;
  description?: string | null;
  deliveryMode: CourseDeliveryMode;
  intakeCapacity: number;
  isActive: boolean;
  createdAtUtc: string;
}

export interface UpsertCoursePayload {
  collegeId?: string | null;
  programId: string;
  code: string;
  name: string;
  description?: string | null;
  deliveryMode: CourseDeliveryMode;
  intakeCapacity: number;
  isActive: boolean;
}

export interface Branch {
  id: string;
  courseId: string;
  courseName: string;
  departmentId?: string | null;
  departmentName?: string | null;
  code: string;
  name: string;
  specializationArea?: string | null;
  intakeCapacity: number;
  isActive: boolean;
  createdAtUtc: string;
}

export interface UpsertBranchPayload {
  collegeId?: string | null;
  courseId: string;
  departmentId?: string | null;
  code: string;
  name: string;
  specializationArea?: string | null;
  intakeCapacity: number;
  isActive: boolean;
}

export interface Subject {
  id: string;
  departmentId: string;
  departmentName: string;
  branchId?: string | null;
  branchName?: string | null;
  semesterNumber: number;
  code: string;
  name: string;
  subjectType: SubjectType;
  credits: number;
  maxMarks: number;
  passingMarks: number;
  weeklyHours: number;
  isElective: boolean;
  isActive: boolean;
  createdAtUtc: string;
}

export interface UpsertSubjectPayload {
  collegeId?: string | null;
  departmentId: string;
  branchId?: string | null;
  semesterNumber: number;
  code: string;
  name: string;
  subjectType: SubjectType;
  credits: number;
  maxMarks: number;
  passingMarks: number;
  weeklyHours: number;
  isElective: boolean;
  isActive: boolean;
}

export interface Section {
  id: string;
  branchId: string;
  branchName: string;
  academicYearId: string;
  academicYearName: string;
  semesterId?: string | null;
  semesterName?: string | null;
  code: string;
  name: string;
  maxStrength: number;
  classAdvisorName?: string | null;
  defaultClassroomId?: string | null;
  defaultClassroomName?: string | null;
  isActive: boolean;
  createdAtUtc: string;
}

export interface UpsertSectionPayload {
  collegeId?: string | null;
  branchId: string;
  academicYearId: string;
  semesterId?: string | null;
  code: string;
  name: string;
  maxStrength: number;
  classAdvisorName?: string | null;
  defaultClassroomId?: string | null;
  isActive: boolean;
}

export interface Building {
  id: string;
  campusId: string;
  campusName: string;
  code: string;
  name: string;
  floorsCount: number;
  blockType: BuildingBlockType;
  locationNotes?: string | null;
  isActive: boolean;
  classroomCount: number;
  createdAtUtc: string;
}

export interface UpsertBuildingPayload {
  collegeId?: string | null;
  campusId: string;
  code: string;
  name: string;
  floorsCount: number;
  blockType: BuildingBlockType;
  locationNotes?: string | null;
  isActive: boolean;
}

export interface Classroom {
  id: string;
  buildingId: string;
  buildingName: string;
  roomNumber: string;
  name: string;
  floorNumber: number;
  roomType: ClassroomType;
  seatingCapacity: number;
  hasProjector: boolean;
  hasSmartBoard: boolean;
  hasAirConditioning: boolean;
  isActive: boolean;
  createdAtUtc: string;
}

export interface UpsertClassroomPayload {
  collegeId?: string | null;
  buildingId: string;
  roomNumber: string;
  name: string;
  floorNumber: number;
  roomType: ClassroomType;
  seatingCapacity: number;
  hasProjector: boolean;
  hasSmartBoard: boolean;
  hasAirConditioning: boolean;
  isActive: boolean;
}

export interface AcademicYear {
  id: string;
  code: string;
  name: string;
  startDate: string;
  endDate: string;
  isCurrent: boolean;
  status: AcademicPeriodStatus;
  createdAtUtc: string;
}

export interface UpsertAcademicYearPayload {
  collegeId?: string | null;
  code: string;
  name: string;
  startDate: string;
  endDate: string;
  isCurrent: boolean;
  status: AcademicPeriodStatus;
}

export interface Semester {
  id: string;
  academicYearId: string;
  academicYearName: string;
  code: string;
  name: string;
  sequenceNumber: number;
  startDate: string;
  endDate: string;
  registrationDeadline?: string | null;
  examStartDate?: string | null;
  isCurrent: boolean;
  status: AcademicPeriodStatus;
  createdAtUtc: string;
}

export interface UpsertSemesterPayload {
  collegeId?: string | null;
  academicYearId: string;
  code: string;
  name: string;
  sequenceNumber: number;
  startDate: string;
  endDate: string;
  registrationDeadline?: string | null;
  examStartDate?: string | null;
  isCurrent: boolean;
  status: AcademicPeriodStatus;
}

export interface Holiday {
  id: string;
  academicYearId?: string | null;
  academicYearName?: string | null;
  campusId?: string | null;
  campusName?: string | null;
  name: string;
  date: string;
  endDate?: string | null;
  holidayType: HolidayType;
  isRecurring: boolean;
  description?: string | null;
  createdAtUtc: string;
}

export interface UpsertHolidayPayload {
  collegeId?: string | null;
  academicYearId?: string | null;
  campusId?: string | null;
  name: string;
  date: string;
  endDate?: string | null;
  holidayType: HolidayType;
  isRecurring: boolean;
  description?: string | null;
}

export interface WorkingDay {
  id: string;
  campusId?: string | null;
  dayOfWeek: number;
  dayName: string;
  isWorkingDay: boolean;
  isHalfDay: boolean;
  startTime: string;
  endTime: string;
  notes?: string | null;
}

export interface WorkingDayItemPayload {
  dayOfWeek: number;
  isWorkingDay: boolean;
  isHalfDay: boolean;
  startTime: string;
  endTime: string;
  notes?: string | null;
}

export interface BulkUpsertWorkingDaysPayload {
  collegeId?: string | null;
  campusId?: string | null;
  days: WorkingDayItemPayload[];
}

export interface AcademicCalendarEvent {
  id: string;
  academicYearId: string;
  academicYearName: string;
  semesterId?: string | null;
  semesterName?: string | null;
  title: string;
  eventType: CalendarEventType;
  startDate: string;
  endDate?: string | null;
  description?: string | null;
  isPublished: boolean;
  createdAtUtc: string;
}

export interface UpsertAcademicCalendarEventPayload {
  collegeId?: string | null;
  academicYearId: string;
  semesterId?: string | null;
  title: string;
  eventType: CalendarEventType;
  startDate: string;
  endDate?: string | null;
  description?: string | null;
  isPublished: boolean;
}

export interface CollegeNotice {
  id: string;
  campusId?: string | null;
  campusName?: string | null;
  departmentId?: string | null;
  departmentName?: string | null;
  title: string;
  content: string;
  category: NoticeCategory;
  priority: NoticePriority;
  targetAudience: NoticeAudience;
  publishedAtUtc?: string | null;
  expiresAtUtc?: string | null;
  isPinned: boolean;
  isPublished: boolean;
  createdAtUtc: string;
}

export interface UpsertCollegeNoticePayload {
  collegeId?: string | null;
  campusId?: string | null;
  departmentId?: string | null;
  title: string;
  content: string;
  category: NoticeCategory;
  priority: NoticePriority;
  targetAudience: NoticeAudience;
  expiresAtUtc?: string | null;
  isPinned: boolean;
  isPublished: boolean;
}

export interface DocumentTemplate {
  id: string;
  code: string;
  name: string;
  category: DocumentTemplateCategory;
  subjectLine: string;
  bodyTemplate: string;
  placeholdersCsv: string;
  version: number;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
}

export interface UpsertDocumentTemplatePayload {
  collegeId?: string | null;
  code: string;
  name: string;
  category: DocumentTemplateCategory;
  subjectLine: string;
  bodyTemplate: string;
  placeholdersCsv: string;
  isActive: boolean;
}

export interface ApprovalWorkflowStep {
  stepOrder: number;
  stepName: string;
  approverRole: string;
  slaHours: number;
  isMandatory: boolean;
}

export interface ApprovalWorkflow {
  id: string;
  code: string;
  name: string;
  module: WorkflowModule;
  description?: string | null;
  steps: ApprovalWorkflowStep[];
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
}

export interface UpsertApprovalWorkflowPayload {
  collegeId?: string | null;
  code: string;
  name: string;
  module: WorkflowModule;
  description?: string | null;
  steps: ApprovalWorkflowStep[];
  isActive: boolean;
}
