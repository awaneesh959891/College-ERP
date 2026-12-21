import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { parseApiError } from '@core/http/problem-details.util';
import { LmsApiService } from '@core/lms/lms-api.service';
import {
  LessonContentType,
  LmsAssessmentKind,
  LmsAssignment,
  LmsAssignmentStatus,
  LmsAssignmentSubmission,
  LmsCourseDetail,
  LmsCourseEnrollment,
  LmsCourseListItem,
  LmsQuestionBankItem,
  LmsQuestionKind
} from '@core/lms/lms.models';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-lms-authoring-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    TextareaModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Curriculum, Quizzes, Grading & Access Control"
        title="LMS Instructor Authoring Studio"
        subtitle="Build learning modules, video & PDF lessons, graded assignments, question banks, online quizzes, announcements, and cohort access controls."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="Sync Cohort Enrollment" icon="pi pi-users" severity="secondary" [outlined]="true" size="small" (onClick)="syncCohort()" />
          <p-button label="Publish Course" icon="pi pi-send" severity="success" size="small" (onClick)="publishSelected()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      <div class="flex flex-wrap items-center gap-3 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
        <label for="auth-course" class="text-xs font-semibold uppercase text-[var(--text-muted)]">LMS Course</label>
        <p-select inputId="auth-course" [options]="courses()" optionLabel="title" optionValue="id" [(ngModel)]="selectedCourseId" (ngModelChange)="loadCourse()" placeholder="Select course..." styleClass="w-80" />
      </div>

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && courses().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else if (detail(); as dt) {
        <p-tabs [(value)]="activeTab">
          <p-tablist>
            <p-tab value="curriculum">Modules & Lessons</p-tab>
            <p-tab value="grading">Assignments & Grading</p-tab>
            <p-tab value="quizzes">Question Bank & Quizzes</p-tab>
            <p-tab value="access">Access & Announcements</p-tab>
          </p-tablist>

          <p-tabpanels>
            <p-tabpanel value="curriculum">
              <div class="space-y-4 pt-2">
                <div class="flex justify-end gap-2">
                  <p-button label="Add Module" icon="pi pi-folder-plus" severity="secondary" [outlined]="true" size="small" (onClick)="modModalOpen = true" />
                  <p-button label="Add Lesson" icon="pi pi-video" size="small" (onClick)="lessonModalOpen = true" />
                </div>

                @for (mod of dt.modules; track mod.id) {
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">{{ mod.sequenceOrder }}. {{ mod.title }}</h3>
                      <app-status-badge [label]="mod.isPublished ? 'Published' : 'Draft'" [tone]="mod.isPublished ? 'success' : 'warning'" />
                    </div>
                    <div class="divide-y divide-[var(--border-subtle)] text-xs">
                      @for (ls of mod.lessons; track ls.id) {
                        <div class="py-2 flex items-center justify-between gap-2">
                          <span>{{ ls.sequenceOrder }}. {{ ls.title }} <span class="text-[var(--text-muted)]">({{ ls.contentType }} · {{ ls.durationMinutes }}m)</span></span>
                          <span class="font-mono-code text-[var(--text-muted)]">{{ ls.attachmentFileName || (ls.videoUrl ? 'Video Linked' : 'Notes Only') }}</span>
                        </div>
                      }
                    </div>
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="grading">
              <div class="space-y-4 pt-2">
                <div class="flex justify-end"><p-button label="New Assignment" icon="pi pi-plus" size="small" (onClick)="asgModalOpen = true" /></div>
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
                  <div class="space-y-2">
                    @for (asg of assignments(); track asg.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex items-center justify-between gap-2">
                        <div>
                          <div class="text-sm font-semibold">{{ asg.title }}</div>
                          <div class="text-xs text-[var(--text-muted)]">{{ asg.gradedSubmissionsCount }}/{{ asg.totalSubmissionsCount }} graded · Max {{ asg.maxScore }}</div>
                        </div>
                        <p-button label="Submissions" size="small" severity="secondary" [outlined]="true" (onClick)="loadSubmissions(asg.id)" />
                      </div>
                    }
                  </div>
                  <div class="space-y-2">
                    @for (sub of submissions(); track sub.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2 text-xs">
                        <div class="flex justify-between font-semibold"><span>{{ sub.studentName }} ({{ sub.studentIdNumber }})</span><app-status-badge [label]="sub.status" [tone]="sub.status === 'Graded' ? 'success' : 'warning'" /></div>
                        <p class="m-0">{{ sub.submissionText }}</p>
                        <div class="flex items-center gap-2">
                          <input type="number" pInputText [(ngModel)]="gradeScores[sub.id]" placeholder="Score" class="w-24" />
                          <input pInputText [(ngModel)]="gradeFeedback[sub.id]" placeholder="Feedback notes" class="flex-1" />
                          <p-button label="Grade" size="small" (onClick)="gradeSub(sub.id)" />
                        </div>
                      </div>
                    }
                  </div>
                </div>
              </div>
            </p-tabpanel>

            <p-tabpanel value="quizzes">
              <div class="space-y-4 pt-2">
                <div class="flex justify-end gap-2">
                  <p-button label="Add Question Bank Item" icon="pi pi-question-circle" severity="secondary" [outlined]="true" size="small" (onClick)="qbModalOpen = true" />
                  <p-button label="Create Quiz" icon="pi pi-plus" size="small" (onClick)="quizModalOpen = true" />
                </div>
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                  <h3 class="text-sm font-semibold m-0">Question Bank ({{ questionBank().length }})</h3>
                  @for (q of questionBank(); track q.id) {
                    <div class="text-xs py-1.5 border-b border-[var(--border-subtle)] last:border-b-0 flex justify-between">
                      <span><strong>{{ q.topic }}</strong> · {{ q.questionText }}</span>
                      <span class="font-mono-code">{{ q.questionKind }} · {{ q.defaultMarks }} pts</span>
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <p-tabpanel value="access">
              <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-2">
                <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                  <h3 class="text-sm font-semibold m-0">Enrollments & Access Control ({{ enrollments().length }})</h3>
                  @for (en of enrollments(); track en.id) {
                    <div class="flex items-center justify-between text-xs py-2 border-b border-[var(--border-subtle)] last:border-b-0">
                      <div>
                        <div class="font-medium">{{ en.studentName }} ({{ en.studentIdNumber }})</div>
                        <div class="text-[var(--text-muted)]">Progress: {{ en.completionPercent }}%</div>
                      </div>
                      <p-button
                        [label]="en.accessRevoked ? 'Restore Access' : 'Revoke Access'"
                        [severity]="en.accessRevoked ? 'success' : 'danger'"
                        [outlined]="true"
                        size="small"
                        (onClick)="toggleAccess(en)"
                      />
                    </div>
                  }
                </section>

                <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                  <h3 class="text-sm font-semibold m-0">Publish Course Announcement</h3>
                  <input pInputText [(ngModel)]="annForm.title" placeholder="Announcement title *" class="w-full" />
                  <textarea pTextarea rows="3" [(ngModel)]="annForm.message" placeholder="Message *" class="w-full"></textarea>
                  <div class="flex justify-end"><p-button label="Post Announcement" icon="pi pi-megaphone" size="small" (onClick)="postAnnouncement()" /></div>
                </section>
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="modModalOpen" header="Add Learning Module" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="modForm.title" placeholder="Module Title *" class="w-full" />
          <textarea pTextarea rows="2" [(ngModel)]="modForm.description" placeholder="Module description" class="w-full"></textarea>
          <input type="number" pInputText [(ngModel)]="modForm.sequenceOrder" placeholder="Sequence Order" class="w-full" />
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="modModalOpen = false" />
            <p-button label="Save Module" (onClick)="saveModule()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="lessonModalOpen" header="Add Lesson Content" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="detail()?.modules ?? []" optionLabel="title" optionValue="id" [(ngModel)]="lessonForm.moduleId" placeholder="Module *" styleClass="w-full" />
          <input pInputText [(ngModel)]="lessonForm.title" placeholder="Lesson Title *" class="w-full" />
          <div class="grid grid-cols-2 gap-2">
            <p-select [options]="contentTypes" [(ngModel)]="lessonForm.contentType" styleClass="w-full" />
            <input type="number" pInputText [(ngModel)]="lessonForm.durationMinutes" placeholder="Minutes" />
          </div>
          <input pInputText [(ngModel)]="lessonForm.videoUrl" placeholder="Video URL (MP4 / CDN)" class="w-full" />
          <textarea pTextarea rows="3" [(ngModel)]="lessonForm.lectureNotesMarkdown" placeholder="Lecture notes..." class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="lessonModalOpen = false" />
            <p-button label="Save Lesson" (onClick)="saveLesson()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="asgModalOpen" header="Create Course Assignment" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="asgForm.title" placeholder="Assignment Title *" class="w-full" />
          <textarea pTextarea rows="3" [(ngModel)]="asgForm.instructions" placeholder="Instructions *" class="w-full"></textarea>
          <div class="grid grid-cols-2 gap-2">
            <input type="number" pInputText [(ngModel)]="asgForm.maxScore" placeholder="Max Score" />
            <input type="number" pInputText [(ngModel)]="asgForm.latePenaltyPercent" placeholder="Late Penalty %" />
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="asgModalOpen = false" />
            <p-button label="Create Assignment" (onClick)="saveAssignment()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="qbModalOpen" header="Add LMS Question Bank Item" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="qbForm.topic" placeholder="Topic *" class="w-full" />
          <textarea pTextarea rows="2" [(ngModel)]="qbForm.questionText" placeholder="Question *" class="w-full"></textarea>
          <div class="grid grid-cols-2 gap-2">
            <input pInputText [(ngModel)]="qbForm.optionA" placeholder="Option A" />
            <input pInputText [(ngModel)]="qbForm.optionB" placeholder="Option B" />
          </div>
          <div class="grid grid-cols-2 gap-2">
            <input pInputText [(ngModel)]="qbForm.correctKey" placeholder="Correct Key (A or B)" />
            <input type="number" pInputText [(ngModel)]="qbForm.marks" placeholder="Marks" />
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="qbModalOpen = false" />
            <p-button label="Save Question" (onClick)="saveQuestion()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="quizModalOpen" header="Publish Online Quiz" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="quizForm.title" placeholder="Quiz Title *" class="w-full" />
          <div class="grid grid-cols-2 gap-2">
            <input type="number" pInputText [(ngModel)]="quizForm.durationMinutes" placeholder="Minutes" />
            <input type="number" pInputText [(ngModel)]="quizForm.passingPercent" placeholder="Pass %" />
          </div>
          <div class="flex items-center gap-2"><p-checkbox [(ngModel)]="quizForm.isPublished" [binary]="true" inputId="qz-pub" /><label for="qz-pub" class="text-xs">Include all course question bank items & publish immediately</label></div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="quizModalOpen = false" />
            <p-button label="Publish Quiz" (onClick)="saveQuiz()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class LmsAuthoringPage implements OnInit {
  private readonly api = inject(LmsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly notify = inject(NotificationService);

  protected activeTab = 'curriculum';
  protected selectedCourseId = '';
  protected readonly courses = signal<LmsCourseListItem[]>([]);
  protected readonly detail = signal<LmsCourseDetail | null>(null);
  protected readonly enrollments = signal<LmsCourseEnrollment[]>([]);
  protected readonly assignments = signal<LmsAssignment[]>([]);
  protected readonly submissions = signal<LmsAssignmentSubmission[]>([]);
  protected readonly questionBank = signal<LmsQuestionBankItem[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected modModalOpen = false;
  protected lessonModalOpen = false;
  protected asgModalOpen = false;
  protected qbModalOpen = false;
  protected quizModalOpen = false;
  protected readonly contentTypes: LessonContentType[] = ['Video', 'PdfMaterial', 'LectureNotes', 'Mixed'];

  protected modForm = { title: '', description: '', sequenceOrder: 1 };
  protected lessonForm = { moduleId: '', title: '', contentType: 'Video' as LessonContentType, durationMinutes: 20, videoUrl: '', lectureNotesMarkdown: '', sequenceOrder: 1 };
  protected asgForm = { title: '', instructions: '', maxScore: 100, latePenaltyPercent: 10 };
  protected qbForm = { topic: '', questionText: '', optionA: '', optionB: '', correctKey: 'A', marks: 5 };
  protected quizForm = { title: '', durationMinutes: 30, passingPercent: 50, isPublished: true };
  protected annForm = { title: '', message: '' };
  protected gradeScores: Record<string, number> = {};
  protected gradeFeedback: Record<string, string> = {};

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const res = await firstValueFrom(this.api.getCourses({ collegeId, pageNumber: 1, pageSize: 50 }));
      this.courses.set(res.items);
      if (!this.selectedCourseId && res.items.length > 0) {
        this.selectedCourseId = res.items[0].id;
      }
      if (this.selectedCourseId) {
        await this.loadCourse();
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadCourse(): Promise<void> {
    if (!this.selectedCourseId) return;
    const collegeId = this.context.selectedCollegeId();
    try {
      const [det, enr, asg, qb] = await Promise.all([
        firstValueFrom(this.api.getCourseDetail(this.selectedCourseId, collegeId)),
        firstValueFrom(this.api.getEnrollments(this.selectedCourseId, collegeId)),
        firstValueFrom(this.api.getAssignments(this.selectedCourseId, collegeId)),
        firstValueFrom(this.api.getQuestionBank(collegeId, this.selectedCourseId))
      ]);
      this.detail.set(det);
      this.enrollments.set(enr);
      this.assignments.set(asg);
      this.questionBank.set(qb);
    } catch (err) {
      this.notify.error('Could not load course details', parseApiError(err).detail);
    }
  }

  async publishSelected(): Promise<void> {
    if (!this.selectedCourseId) return;
    try {
      await firstValueFrom(this.api.publishCourse(this.selectedCourseId, this.context.selectedCollegeId()));
      this.notify.success('Course published');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Publish failed', parseApiError(err).detail);
    }
  }

  async syncCohort(): Promise<void> {
    if (!this.selectedCourseId) return;
    try {
      const added = await firstValueFrom(this.api.enrollCohort(this.selectedCourseId, this.context.selectedCollegeId()));
      this.notify.success('Cohort enrolled', `Added ${added} registered students.`);
      await this.loadCourse();
    } catch (err) {
      this.notify.error('Cohort sync failed', parseApiError(err).detail);
    }
  }

  async toggleAccess(en: LmsCourseEnrollment): Promise<void> {
    try {
      await firstValueFrom(this.api.setEnrollmentAccess(this.selectedCourseId, en.id, this.context.selectedCollegeId(), !en.accessRevoked));
      await this.loadCourse();
    } catch (err) {
      this.notify.error('Access update failed', parseApiError(err).detail);
    }
  }

  async saveModule(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertModule(this.selectedCourseId, {
        collegeId: this.context.selectedCollegeId(),
        title: this.modForm.title,
        description: this.modForm.description || null,
        sequenceOrder: Number(this.modForm.sequenceOrder),
        isPublished: true
      }));
      this.modModalOpen = false;
      await this.loadCourse();
    } catch (err) {
      this.notify.error('Module save failed', parseApiError(err).detail);
    }
  }

  async saveLesson(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertLesson(this.lessonForm.moduleId, {
        collegeId: this.context.selectedCollegeId(),
        title: this.lessonForm.title,
        contentType: this.lessonForm.contentType,
        videoUrl: this.lessonForm.videoUrl || null,
        lectureNotesMarkdown: this.lessonForm.lectureNotesMarkdown || null,
        durationMinutes: Number(this.lessonForm.durationMinutes),
        sequenceOrder: Number(this.lessonForm.sequenceOrder),
        isPublished: true,
        isPreviewAllowed: false
      }));
      this.lessonModalOpen = false;
      await this.loadCourse();
    } catch (err) {
      this.notify.error('Lesson save failed', parseApiError(err).detail);
    }
  }

  async saveAssignment(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertAssignment(this.selectedCourseId, {
        collegeId: this.context.selectedCollegeId(),
        title: this.asgForm.title,
        instructions: this.asgForm.instructions,
        dueAtUtc: new Date(Date.now() + 7 * 86400000).toISOString(),
        maxScore: Number(this.asgForm.maxScore),
        allowLateSubmission: true,
        latePenaltyPercent: Number(this.asgForm.latePenaltyPercent),
        status: 'Published' as LmsAssignmentStatus
      }));
      this.asgModalOpen = false;
      await this.loadCourse();
    } catch (err) {
      this.notify.error('Assignment save failed', parseApiError(err).detail);
    }
  }

  async loadSubmissions(assignmentId: string): Promise<void> {
    const subs = await firstValueFrom(this.api.getAssignmentSubmissions(assignmentId, this.context.selectedCollegeId()));
    this.submissions.set(subs);
  }

  async gradeSub(submissionId: string): Promise<void> {
    try {
      await firstValueFrom(this.api.gradeSubmission(submissionId, {
        collegeId: this.context.selectedCollegeId(),
        rawScore: Number(this.gradeScores[submissionId] ?? 0),
        feedbackNotes: this.gradeFeedback[submissionId] ?? null,
        returnForRevision: false
      }));
      this.notify.success('Submission graded');
      await this.loadCourse();
    } catch (err) {
      this.notify.error('Grading failed', parseApiError(err).detail);
    }
  }

  async saveQuestion(): Promise<void> {
    try {
      await firstValueFrom(this.api.createQuestionBankItem({
        collegeId: this.context.selectedCollegeId(),
        lmsCourseId: this.selectedCourseId,
        topic: this.qbForm.topic,
        questionText: this.qbForm.questionText,
        questionKind: 'SingleChoice' as LmsQuestionKind,
        options: [
          { key: 'A', label: this.qbForm.optionA },
          { key: 'B', label: this.qbForm.optionB }
        ],
        correctAnswerKeys: [this.qbForm.correctKey],
        defaultMarks: Number(this.qbForm.marks),
        difficulty: 'Medium'
      }));
      this.qbModalOpen = false;
      await this.loadCourse();
    } catch (err) {
      this.notify.error('Question save failed', parseApiError(err).detail);
    }
  }

  async saveQuiz(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertQuiz(this.selectedCourseId, {
        collegeId: this.context.selectedCollegeId(),
        title: this.quizForm.title,
        assessmentKind: 'GradedQuiz' as LmsAssessmentKind,
        durationMinutes: Number(this.quizForm.durationMinutes),
        passingPercent: Number(this.quizForm.passingPercent),
        maxAttempts: 2,
        shuffleQuestions: false,
        showExplanationsAfterSubmit: true,
        isPublished: this.quizForm.isPublished,
        questions: this.questionBank().map((q, idx) => ({
          questionBankItemId: q.id,
          marksOverride: q.defaultMarks,
          displayOrder: idx + 1
        }))
      }));
      this.quizModalOpen = false;
      this.notify.success('Quiz published');
    } catch (err) {
      this.notify.error('Quiz save failed', parseApiError(err).detail);
    }
  }

  async postAnnouncement(): Promise<void> {
    try {
      await firstValueFrom(this.api.createAnnouncement(this.selectedCourseId, {
        collegeId: this.context.selectedCollegeId(),
        title: this.annForm.title,
        message: this.annForm.message,
        isPinned: true
      }));
      this.annForm = { title: '', message: '' };
      this.notify.success('Announcement published');
    } catch (err) {
      this.notify.error('Failed to post announcement', parseApiError(err).detail);
    }
  }
}
