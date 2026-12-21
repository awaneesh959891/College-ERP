export type LmsCourseStatus = 'Draft' | 'Published' | 'Archived';
export type ContentAccessPolicy = 'EnrolledStudentsOnly' | 'CourseCohort' | 'OpenTenant' | 'SequentialModules';
export type LessonContentType = 'Video' | 'PdfMaterial' | 'LectureNotes' | 'Mixed';
export type LmsAssessmentKind = 'PracticeQuiz' | 'GradedQuiz' | 'OnlineAssessment';
export type LmsQuestionKind = 'SingleChoice' | 'MultipleChoice' | 'TrueFalse' | 'ShortAnswer';
export type LmsAssignmentStatus = 'Draft' | 'Published' | 'Closed';
export type LmsSubmissionStatus = 'Submitted' | 'LateSubmitted' | 'Graded' | 'ReturnedForRevision';
export type QuizAttemptStatus = 'InProgress' | 'Submitted' | 'Graded';

export interface LmsCourseListItem {
  id: string;
  code: string;
  title: string;
  subtitle?: string | null;
  academicYearId?: string | null;
  academicYearName?: string | null;
  semesterId?: string | null;
  semesterName?: string | null;
  courseId?: string | null;
  courseName?: string | null;
  subjectId?: string | null;
  subjectName?: string | null;
  instructorFacultyId?: string | null;
  instructorName: string;
  status: LmsCourseStatus;
  accessPolicy: ContentAccessPolicy;
  requireSequentialProgress: boolean;
  certificateEnabled: boolean;
  coverColorTheme?: string | null;
  modulesCount: number;
  lessonsCount: number;
  enrolledCount: number;
  isEnrolledByCurrentStudent: boolean;
  currentStudentCompletionPercent?: number | null;
  publishedAtUtc?: string | null;
}

export interface LmsLesson {
  id: string;
  lmsLearningModuleId: string;
  title: string;
  contentType: LessonContentType;
  summary?: string | null;
  videoUrl?: string | null;
  lectureNotesMarkdown?: string | null;
  externalResourceUrl?: string | null;
  attachmentFileName?: string | null;
  attachmentContentType?: string | null;
  attachmentSizeBytes?: number | null;
  durationMinutes: number;
  sequenceOrder: number;
  isPublished: boolean;
  isPreviewAllowed: boolean;
  isCompletedByCurrentStudent: boolean;
  progressPercentByCurrentStudent: number;
  isLockedForCurrentStudent: boolean;
}

export interface LmsLearningModule {
  id: string;
  lmsCourseId: string;
  title: string;
  description?: string | null;
  sequenceOrder: number;
  isPublished: boolean;
  unlockAtUtc?: string | null;
  isLockedForCurrentStudent: boolean;
  completedLessonsCount: number;
  totalLessonsCount: number;
  lessons: LmsLesson[];
}

export interface LmsCourseEnrollment {
  id: string;
  lmsCourseId: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  accessRevoked: boolean;
  completionPercent: number;
  completedLessonsCount: number;
  averageAssignmentPercent: number;
  averageQuizPercent: number;
  enrolledAtUtc: string;
  lastAccessedAtUtc?: string | null;
  completedAtUtc?: string | null;
}

export interface LmsCourseDetail {
  course: LmsCourseListItem;
  description: string;
  minimumCompletionPercentForCertificate: number;
  minimumPassScorePercent: number;
  modules: LmsLearningModule[];
  currentEnrollment?: LmsCourseEnrollment | null;
}

export interface LmsLessonProgressResult {
  lessonId: string;
  studentId: string;
  isCompleted: boolean;
  lessonProgressPercent: number;
  courseCompletionPercent: number;
  completedLessonsCount: number;
  totalPublishedLessons: number;
}

export interface LmsAssignment {
  id: string;
  lmsCourseId: string;
  lmsLearningModuleId?: string | null;
  title: string;
  instructions: string;
  dueAtUtc: string;
  maxScore: number;
  allowLateSubmission: boolean;
  latePenaltyPercent: number;
  status: LmsAssignmentStatus;
  totalSubmissionsCount: number;
  gradedSubmissionsCount: number;
  currentStudentStatus?: LmsSubmissionStatus | null;
  currentStudentScore?: number | null;
}

export interface LmsAssignmentSubmission {
  id: string;
  lmsAssignmentId: string;
  assignmentTitle: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  submissionText: string;
  attachmentFileName?: string | null;
  attachmentSizeBytes?: number | null;
  submittedAtUtc: string;
  isLate: boolean;
  status: LmsSubmissionStatus;
  rawScore?: number | null;
  finalScore?: number | null;
  maxScore: number;
  feedbackNotes?: string | null;
  gradedBy?: string | null;
  gradedAtUtc?: string | null;
}

export interface QuizOption {
  key: string;
  label: string;
}

export interface LmsQuestionBankItem {
  id: string;
  subjectId?: string | null;
  lmsCourseId?: string | null;
  topic: string;
  questionText: string;
  questionKind: LmsQuestionKind;
  options: QuizOption[];
  correctAnswerKeys: string[];
  explanation?: string | null;
  defaultMarks: number;
  difficulty: string;
  isActive: boolean;
}

export interface ActiveQuizQuestion {
  questionBankItemId: string;
  questionText: string;
  questionKind: LmsQuestionKind;
  options: QuizOption[];
  marks: number;
  displayOrder: number;
}

export interface LmsQuiz {
  id: string;
  lmsCourseId: string;
  lmsLearningModuleId?: string | null;
  title: string;
  assessmentKind: LmsAssessmentKind;
  instructions?: string | null;
  durationMinutes: number;
  passingPercent: number;
  maxAttempts: number;
  shuffleQuestions: boolean;
  showExplanationsAfterSubmit: boolean;
  isPublished: boolean;
  availableFromUtc?: string | null;
  availableUntilUtc?: string | null;
  questionsCount: number;
  totalMarks: number;
  attemptsUsedByCurrentStudent: number;
  bestScorePercentByCurrentStudent?: number | null;
}

export interface StartQuizAttemptResponse {
  attemptId: string;
  quizId: string;
  quizTitle: string;
  attemptNumber: number;
  durationMinutes: number;
  maxScore: number;
  startedAtUtc: string;
  questions: ActiveQuizQuestion[];
}

export interface GradedQuizQuestionFeedback {
  questionBankItemId: string;
  questionText: string;
  marksAwarded: number;
  maxMarks: number;
  isCorrect: boolean;
  correctAnswerKeys: string[];
  explanation?: string | null;
}

export interface LmsQuizAttempt {
  id: string;
  lmsQuizId: string;
  quizTitle: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  attemptNumber: number;
  status: QuizAttemptStatus;
  startedAtUtc: string;
  submittedAtUtc?: string | null;
  scoreObtained: number;
  maxScore: number;
  percentage: number;
  passed: boolean;
  facultyFeedback?: string | null;
  questionBreakdown: GradedQuizQuestionFeedback[];
}

export interface LmsDiscussionReply {
  id: string;
  lmsDiscussionThreadId: string;
  body: string;
  authorName: string;
  authorEmail: string;
  isInstructorReply: boolean;
  isInstructorEndorsed: boolean;
  postedAtUtc: string;
}

export interface LmsDiscussionThread {
  id: string;
  lmsCourseId: string;
  lmsLearningModuleId?: string | null;
  title: string;
  body: string;
  authorName: string;
  authorEmail: string;
  isInstructorPost: boolean;
  isPinned: boolean;
  isLocked: boolean;
  replyCount: number;
  lastActivityAtUtc: string;
  replies: LmsDiscussionReply[];
}

export interface LmsCourseAnnouncement {
  id: string;
  lmsCourseId: string;
  title: string;
  message: string;
  publishedBy: string;
  isPinned: boolean;
  publishedAtUtc: string;
}

export interface LmsFacultyFeedback {
  id: string;
  lmsCourseId: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  feedbackCategory: string;
  ratingOutOf5?: number | null;
  comments: string;
  authorName: string;
  providedAtUtc: string;
}

export interface LmsCompletionCertificate {
  id: string;
  lmsCourseId: string;
  courseCode: string;
  courseTitle: string;
  collegeName: string;
  instructorName: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  certificateNumber: string;
  completionPercent: number;
  finalScorePercent: number;
  issuedAtUtc: string;
  issuedBy: string;
  verificationHash: string;
  isRevoked: boolean;
}

export interface LmsAnalytics {
  collegeId: string;
  collegeName: string;
  totalCourses: number;
  publishedCourses: number;
  totalEnrollments: number;
  averageCompletionPercent: number;
  totalAssignments: number;
  pendingGradingCount: number;
  totalQuizAttempts: number;
  quizPassRatePercent: number;
  discussionThreadsCount: number;
  certificatesIssuedCount: number;
  byCourse: {
    courseId: string;
    courseCode: string;
    courseTitle: string;
    enrolledCount: number;
    completedCount: number;
    averageCompletionPercent: number;
    averageAssessmentPercent: number;
    certificatesIssuedCount: number;
  }[];
  topLearners: LmsCourseEnrollment[];
}
