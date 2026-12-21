import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { PagedResponse } from '@core/models/pagination.model';
import {
  ContentAccessPolicy,
  LessonContentType,
  LmsAnalytics,
  LmsAssessmentKind,
  LmsAssignment,
  LmsAssignmentStatus,
  LmsAssignmentSubmission,
  LmsCompletionCertificate,
  LmsCourseAnnouncement,
  LmsCourseDetail,
  LmsCourseEnrollment,
  LmsCourseListItem,
  LmsCourseStatus,
  LmsDiscussionReply,
  LmsDiscussionThread,
  LmsFacultyFeedback,
  LmsLearningModule,
  LmsLesson,
  LmsLessonProgressResult,
  LmsQuestionBankItem,
  LmsQuestionKind,
  LmsQuiz,
  LmsQuizAttempt,
  QuizOption,
  StartQuizAttemptResponse
} from './lms.models';

@Injectable({ providedIn: 'root' })
export class LmsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/lms`;

  private buildParams(collegeId?: string | null): HttpParams {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return params;
  }

  getCourses(filter: {
    collegeId?: string | null;
    subjectId?: string | null;
    courseId?: string | null;
    status?: LmsCourseStatus | null;
    search?: string;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<LmsCourseListItem>> {
    let params = this.buildParams(filter.collegeId);
    if (filter.subjectId) params = params.set('subjectId', filter.subjectId);
    if (filter.courseId) params = params.set('courseId', filter.courseId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.pageNumber) params = params.set('pageNumber', filter.pageNumber);
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize);
    return this.http.get<PagedResponse<LmsCourseListItem>>(`${this.baseUrl}/courses`, { params });
  }

  getCourseDetail(courseId: string, collegeId?: string | null): Observable<LmsCourseDetail> {
    return this.http.get<LmsCourseDetail>(`${this.baseUrl}/courses/${courseId}`, { params: this.buildParams(collegeId) });
  }

  upsertCourse(payload: {
    collegeId?: string | null;
    id?: string | null;
    code: string;
    title: string;
    subtitle?: string | null;
    description: string;
    academicYearId?: string | null;
    semesterId?: string | null;
    courseId?: string | null;
    subjectId?: string | null;
    instructorFacultyId?: string | null;
    instructorName?: string | null;
    accessPolicy: ContentAccessPolicy;
    requireSequentialProgress: boolean;
    minimumCompletionPercentForCertificate: number;
    minimumPassScorePercent: number;
    certificateEnabled: boolean;
    coverColorTheme?: string | null;
  }): Observable<LmsCourseDetail> {
    return this.http.post<LmsCourseDetail>(`${this.baseUrl}/courses`, payload);
  }

  publishCourse(courseId: string, collegeId?: string | null): Observable<LmsCourseListItem> {
    return this.http.post<LmsCourseListItem>(`${this.baseUrl}/courses/${courseId}/publish`, {}, { params: this.buildParams(collegeId) });
  }

  getEnrollments(courseId: string, collegeId?: string | null): Observable<LmsCourseEnrollment[]> {
    return this.http.get<LmsCourseEnrollment[]>(`${this.baseUrl}/courses/${courseId}/enrollments`, { params: this.buildParams(collegeId) });
  }

  enrollStudent(courseId: string, collegeId?: string | null, studentId?: string | null): Observable<LmsCourseEnrollment> {
    return this.http.post<LmsCourseEnrollment>(`${this.baseUrl}/courses/${courseId}/enroll`, { collegeId, studentId });
  }

  enrollCohort(courseId: string, collegeId?: string | null): Observable<number> {
    return this.http.post<number>(`${this.baseUrl}/courses/${courseId}/enroll-cohort`, {}, { params: this.buildParams(collegeId) });
  }

  setEnrollmentAccess(courseId: string, enrollmentId: string, collegeId: string | null | undefined, revoked: boolean): Observable<LmsCourseEnrollment> {
    return this.http.post<LmsCourseEnrollment>(`${this.baseUrl}/courses/${courseId}/enrollments/${enrollmentId}/access`, { collegeId, revoked });
  }

  upsertModule(
    courseId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
      title: string;
      description?: string | null;
      sequenceOrder: number;
      isPublished: boolean;
      unlockAtUtc?: string | null;
    }
  ): Observable<LmsLearningModule> {
    return this.http.post<LmsLearningModule>(`${this.baseUrl}/courses/${courseId}/modules`, payload);
  }

  upsertLesson(
    moduleId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
      title: string;
      contentType: LessonContentType;
      summary?: string | null;
      videoUrl?: string | null;
      lectureNotesMarkdown?: string | null;
      externalResourceUrl?: string | null;
      durationMinutes: number;
      sequenceOrder: number;
      isPublished: boolean;
      isPreviewAllowed: boolean;
    }
  ): Observable<LmsLesson> {
    return this.http.post<LmsLesson>(`${this.baseUrl}/modules/${moduleId}/lessons`, payload);
  }

  uploadLessonAttachment(lessonId: string, file: File, collegeId?: string | null): Observable<LmsLesson> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.http.post<LmsLesson>(`${this.baseUrl}/lessons/${lessonId}/attachment`, formData, { params: this.buildParams(collegeId) });
  }

  downloadLessonAttachment(lessonId: string, collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/lessons/${lessonId}/attachment`, { params: this.buildParams(collegeId), responseType: 'blob' });
  }

  recordLessonProgress(
    lessonId: string,
    payload: { collegeId?: string | null; studentId?: string | null; watchedSeconds: number; progressPercent: number; markCompleted: boolean }
  ): Observable<LmsLessonProgressResult> {
    return this.http.post<LmsLessonProgressResult>(`${this.baseUrl}/lessons/${lessonId}/progress`, payload);
  }

  getAnnouncements(courseId: string, collegeId?: string | null): Observable<LmsCourseAnnouncement[]> {
    return this.http.get<LmsCourseAnnouncement[]>(`${this.baseUrl}/courses/${courseId}/announcements`, { params: this.buildParams(collegeId) });
  }

  createAnnouncement(courseId: string, payload: { collegeId?: string | null; title: string; message: string; isPinned: boolean }): Observable<LmsCourseAnnouncement> {
    return this.http.post<LmsCourseAnnouncement>(`${this.baseUrl}/courses/${courseId}/announcements`, payload);
  }

  getDiscussions(courseId: string, collegeId?: string | null): Observable<LmsDiscussionThread[]> {
    return this.http.get<LmsDiscussionThread[]>(`${this.baseUrl}/courses/${courseId}/discussions`, { params: this.buildParams(collegeId) });
  }

  createDiscussionThread(
    courseId: string,
    payload: { collegeId?: string | null; lmsLearningModuleId?: string | null; title: string; body: string; isPinned: boolean }
  ): Observable<LmsDiscussionThread> {
    return this.http.post<LmsDiscussionThread>(`${this.baseUrl}/courses/${courseId}/discussions`, payload);
  }

  addDiscussionReply(threadId: string, payload: { collegeId?: string | null; body: string }): Observable<LmsDiscussionReply> {
    return this.http.post<LmsDiscussionReply>(`${this.baseUrl}/discussions/${threadId}/replies`, payload);
  }

  endorseDiscussionReply(replyId: string, collegeId?: string | null, endorsed = true): Observable<LmsDiscussionReply> {
    const params = this.buildParams(collegeId).set('endorsed', String(endorsed));
    return this.http.post<LmsDiscussionReply>(`${this.baseUrl}/discussions/replies/${replyId}/endorse`, {}, { params });
  }

  getFacultyFeedback(courseId: string, collegeId?: string | null): Observable<LmsFacultyFeedback[]> {
    return this.http.get<LmsFacultyFeedback[]>(`${this.baseUrl}/courses/${courseId}/feedback`, { params: this.buildParams(collegeId) });
  }

  createFacultyFeedback(
    courseId: string,
    payload: { collegeId?: string | null; studentId: string; feedbackCategory: string; ratingOutOf5?: number | null; comments: string }
  ): Observable<LmsFacultyFeedback> {
    return this.http.post<LmsFacultyFeedback>(`${this.baseUrl}/courses/${courseId}/feedback`, payload);
  }

  getAssignments(courseId: string, collegeId?: string | null): Observable<LmsAssignment[]> {
    return this.http.get<LmsAssignment[]>(`${this.baseUrl}/courses/${courseId}/assignments`, { params: this.buildParams(collegeId) });
  }

  upsertAssignment(
    courseId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
      lmsLearningModuleId?: string | null;
      title: string;
      instructions: string;
      dueAtUtc: string;
      maxScore: number;
      allowLateSubmission: boolean;
      latePenaltyPercent: number;
      status: LmsAssignmentStatus;
    }
  ): Observable<LmsAssignment> {
    return this.http.post<LmsAssignment>(`${this.baseUrl}/courses/${courseId}/assignments`, payload);
  }

  getAssignmentSubmissions(assignmentId: string, collegeId?: string | null): Observable<LmsAssignmentSubmission[]> {
    return this.http.get<LmsAssignmentSubmission[]>(`${this.baseUrl}/assignments/${assignmentId}/submissions`, { params: this.buildParams(collegeId) });
  }

  submitAssignment(assignmentId: string, payload: { collegeId?: string | null; studentId?: string | null; submissionText: string }): Observable<LmsAssignmentSubmission> {
    return this.http.post<LmsAssignmentSubmission>(`${this.baseUrl}/assignments/${assignmentId}/submit`, payload);
  }

  submitAssignmentWithFile(assignmentId: string, submissionText: string, file: File, collegeId?: string | null): Observable<LmsAssignmentSubmission> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    formData.append('submissionText', submissionText);
    return this.http.post<LmsAssignmentSubmission>(`${this.baseUrl}/assignments/${assignmentId}/submit-file`, formData, { params: this.buildParams(collegeId) });
  }

  gradeSubmission(
    submissionId: string,
    payload: { collegeId?: string | null; rawScore: number; feedbackNotes?: string | null; returnForRevision: boolean }
  ): Observable<LmsAssignmentSubmission> {
    return this.http.post<LmsAssignmentSubmission>(`${this.baseUrl}/submissions/${submissionId}/grade`, payload);
  }

  getQuestionBank(collegeId?: string | null, courseId?: string | null): Observable<LmsQuestionBankItem[]> {
    let params = this.buildParams(collegeId);
    if (courseId) params = params.set('courseId', courseId);
    return this.http.get<LmsQuestionBankItem[]>(`${this.baseUrl}/question-bank`, { params });
  }

  createQuestionBankItem(payload: {
    collegeId?: string | null;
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
  }): Observable<LmsQuestionBankItem> {
    return this.http.post<LmsQuestionBankItem>(`${this.baseUrl}/question-bank`, payload);
  }

  getQuizzes(courseId: string, collegeId?: string | null): Observable<LmsQuiz[]> {
    return this.http.get<LmsQuiz[]>(`${this.baseUrl}/courses/${courseId}/quizzes`, { params: this.buildParams(collegeId) });
  }

  upsertQuiz(
    courseId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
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
      questions: { questionBankItemId: string; marksOverride: number; displayOrder: number }[];
    }
  ): Observable<LmsQuiz> {
    return this.http.post<LmsQuiz>(`${this.baseUrl}/courses/${courseId}/quizzes`, payload);
  }

  startQuizAttempt(quizId: string, collegeId?: string | null): Observable<StartQuizAttemptResponse> {
    return this.http.post<StartQuizAttemptResponse>(`${this.baseUrl}/quizzes/${quizId}/attempts/start`, {}, { params: this.buildParams(collegeId) });
  }

  submitQuizAttempt(
    attemptId: string,
    payload: { collegeId?: string | null; answers: { questionBankItemId: string; selectedKeys?: string[]; shortAnswerText?: string | null }[] }
  ): Observable<LmsQuizAttempt> {
    return this.http.post<LmsQuizAttempt>(`${this.baseUrl}/quiz-attempts/${attemptId}/submit`, payload);
  }

  getQuizAttempts(quizId: string, collegeId?: string | null): Observable<LmsQuizAttempt[]> {
    return this.http.get<LmsQuizAttempt[]>(`${this.baseUrl}/quizzes/${quizId}/attempts`, { params: this.buildParams(collegeId) });
  }

  getCertificates(collegeId?: string | null, courseId?: string | null): Observable<LmsCompletionCertificate[]> {
    let params = this.buildParams(collegeId);
    if (courseId) params = params.set('courseId', courseId);
    return this.http.get<LmsCompletionCertificate[]>(`${this.baseUrl}/certificates`, { params });
  }

  issueCertificate(courseId: string, collegeId?: string | null, studentId?: string | null): Observable<LmsCompletionCertificate> {
    return this.http.post<LmsCompletionCertificate>(`${this.baseUrl}/courses/${courseId}/certificates/issue`, { collegeId, studentId });
  }

  getAnalytics(collegeId?: string | null): Observable<LmsAnalytics> {
    return this.http.get<LmsAnalytics>(`${this.baseUrl}/analytics`, { params: this.buildParams(collegeId) });
  }

  exportAnalytics(collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/analytics/export`, { params: this.buildParams(collegeId), responseType: 'blob' });
  }
}
