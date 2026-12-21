import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { parseApiError } from '@core/http/problem-details.util';
import { LmsApiService } from '@core/lms/lms-api.service';
import {
  LmsAssignment,
  LmsCompletionCertificate,
  LmsCourseAnnouncement,
  LmsCourseDetail,
  LmsDiscussionThread,
  LmsFacultyFeedback,
  LmsLesson,
  LmsQuiz,
  LmsQuizAttempt,
  StartQuizAttemptResponse
} from '@core/lms/lms.models';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-lms-course-player-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    TabsModule,
    TextareaModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !detail()) {
        <app-skeleton-loader [rows]="5" />
      } @else if (detail(); as dt) {
        <app-page-header
          [eyebrow]="dt.course.code + ' · ' + dt.course.instructorName"
          [title]="dt.course.title"
          [subtitle]="dt.description"
        >
          <div class="flex flex-wrap items-center gap-2">
            <span class="font-mono-code text-xs rounded-full px-3 py-1 bg-[var(--surface-muted)]">
              Progress: <strong>{{ dt.currentEnrollment?.completionPercent ?? dt.course.currentStudentCompletionPercent ?? 0 }}%</strong>
            </span>
            @if (dt.course.certificateEnabled) {
              <p-button label="Claim / View Certificate" icon="pi pi-verified" severity="success" size="small" (onClick)="claimCertificate()" />
            }
          </div>
        </app-page-header>

        <app-college-context-bar (collegeChanged)="loadAll()" />

        <div class="grid grid-cols-1 lg:grid-cols-12 gap-6">
          <aside class="lg:col-span-4 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-4">
            <div class="flex items-center justify-between">
              <h2 class="text-sm font-semibold m-0">Course Curriculum</h2>
              <span class="text-xs font-mono-code text-[var(--text-muted)]">{{ dt.modules.length }} modules</span>
            </div>

            <div class="space-y-3">
              @for (mod of dt.modules; track mod.id) {
                <div class="rounded-xl border border-[var(--border-subtle)] overflow-hidden">
                  <div class="px-3 py-2 bg-[var(--surface-muted)]/60 flex items-center justify-between gap-2">
                    <span class="text-xs font-semibold truncate">{{ mod.sequenceOrder }}. {{ mod.title }}</span>
                    @if (mod.isLockedForCurrentStudent) {
                      <i class="pi pi-lock text-xs text-amber-600" title="Locked until prerequisite completed"></i>
                    } @else {
                      <span class="text-[11px] font-mono-code text-[var(--text-muted)]">{{ mod.completedLessonsCount }}/{{ mod.totalLessonsCount }}</span>
                    }
                  </div>
                  <div class="divide-y divide-[var(--border-subtle)]">
                    @for (ls of mod.lessons; track ls.id) {
                      <button
                        type="button"
                        (click)="selectLesson(ls)"
                        [disabled]="ls.isLockedForCurrentStudent"
                        class="w-full text-left px-3 py-2 text-xs flex items-center justify-between gap-2 hover:bg-[var(--surface-hover)] disabled:opacity-50 transition-colors"
                        [class.bg-[var(--surface-muted)]]="selectedLesson()?.id === ls.id"
                      >
                        <span class="flex items-center gap-2 truncate">
                          <i [class]="ls.isCompletedByCurrentStudent ? 'pi pi-check-circle text-emerald-600' : ls.isLockedForCurrentStudent ? 'pi pi-lock text-amber-600' : 'pi pi-play-circle text-[var(--brand-primary)]'"></i>
                          <span class="truncate">{{ ls.title }}</span>
                        </span>
                        <span class="font-mono-code text-[11px] text-[var(--text-muted)] shrink-0">{{ ls.durationMinutes }}m</span>
                      </button>
                    }
                  </div>
                </div>
              }
            </div>
          </aside>

          <main class="lg:col-span-8 space-y-6">
            <p-tabs [(value)]="activeTab">
              <p-tablist>
                <p-tab value="lesson">Lesson Player</p-tab>
                <p-tab value="assignments">Assignments ({{ assignments().length }})</p-tab>
                <p-tab value="quizzes">Quizzes ({{ quizzes().length }})</p-tab>
                <p-tab value="discussions">Discussions ({{ threads().length }})</p-tab>
                <p-tab value="notices">Announcements & Feedback</p-tab>
              </p-tablist>

              <p-tabpanels>
                <p-tabpanel value="lesson">
                  @if (selectedLesson(); as ls) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4 mt-2">
                      <div class="flex flex-wrap items-center justify-between gap-3 border-b border-[var(--border-subtle)] pb-3">
                        <div>
                          <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ ls.contentType }} · {{ ls.durationMinutes }} mins</div>
                          <h3 class="text-lg font-semibold m-0">{{ ls.title }}</h3>
                        </div>
                        <p-button
                          [label]="ls.isCompletedByCurrentStudent ? 'Completed' : 'Mark Lesson Complete'"
                          [icon]="ls.isCompletedByCurrentStudent ? 'pi pi-check' : 'pi pi-check-circle'"
                          [severity]="ls.isCompletedByCurrentStudent ? 'success' : 'primary'"
                          size="small"
                          (onClick)="markLessonCompleted(ls)"
                        />
                      </div>

                      @if (ls.videoUrl) {
                        <div class="rounded-xl overflow-hidden bg-black aspect-video flex items-center justify-center">
                          <video controls [src]="ls.videoUrl" class="w-full h-full">
                            <track kind="captions" label="English captions" />
                          </video>
                        </div>
                      }

                      @if (ls.summary) {
                        <p class="text-sm text-[var(--text-secondary)] m-0">{{ ls.summary }}</p>
                      }

                      @if (ls.lectureNotesMarkdown) {
                        <div class="rounded-xl bg-[var(--surface-muted)]/50 border border-[var(--border-subtle)] p-4 text-sm whitespace-pre-wrap leading-relaxed">{{ ls.lectureNotesMarkdown }}</div>
                      }

                      @if (ls.attachmentFileName) {
                        <div class="flex items-center justify-between rounded-xl border border-[var(--border-subtle)] p-3 text-xs">
                          <span><i class="pi pi-file-pdf text-rose-500 mr-2"></i><strong>{{ ls.attachmentFileName }}</strong></span>
                          <p-button label="Download Material" icon="pi pi-download" severity="secondary" [outlined]="true" size="small" (onClick)="downloadMaterial(ls)" />
                        </div>
                      }
                    </div>
                  } @else {
                    <app-empty-state title="Select a lesson" description="Choose any unlocked lesson from the course curriculum to begin." />
                  }
                </p-tabpanel>

                <p-tabpanel value="assignments">
                  <div class="space-y-4 pt-2">
                    @if (assignments().length === 0) {
                      <app-empty-state title="No assignments published" description="Course assignments and rubrics will appear here." />
                    } @else {
                      @for (asg of assignments(); track asg.id) {
                        <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                          <div class="flex items-center justify-between gap-2">
                            <h3 class="text-sm font-semibold m-0">{{ asg.title }}</h3>
                            <div class="flex items-center gap-2">
                              <span class="font-mono-code text-xs">Max {{ asg.maxScore }} pts</span>
                              @if (asg.currentStudentStatus) {
                                <app-status-badge [label]="asg.currentStudentStatus" [tone]="asg.currentStudentStatus === 'Graded' ? 'success' : 'info'" />
                              }
                            </div>
                          </div>
                          <p class="text-xs text-[var(--text-muted)] m-0">{{ asg.instructions }}</p>
                          <div class="flex items-center justify-between pt-2">
                            <span class="text-xs font-mono-code text-[var(--text-muted)]">
                              {{ asg.currentStudentScore !== null && asg.currentStudentScore !== undefined ? 'Score: ' + asg.currentStudentScore + '/' + asg.maxScore : 'Late penalty: ' + asg.latePenaltyPercent + '%' }}
                            </span>
                            <p-button label="Submit / Resubmit" icon="pi pi-upload" size="small" (onClick)="openSubmitModal(asg.id)" />
                          </div>
                        </div>
                      }
                    }
                  </div>
                </p-tabpanel>

                <p-tabpanel value="quizzes">
                  <div class="space-y-4 pt-2">
                    @if (activeQuizAttempt(); as attempt) {
                      <div class="rounded-2xl border border-[var(--brand-primary)] bg-[var(--surface-card)] p-5 space-y-4">
                        <div class="flex items-center justify-between border-b border-[var(--border-subtle)] pb-2">
                          <div>
                            <h3 class="text-base font-semibold m-0">{{ attempt.quizTitle }} · Attempt #{{ attempt.attemptNumber }}</h3>
                            <span class="text-xs text-[var(--text-muted)]">Duration: {{ attempt.durationMinutes }} min · Total Marks: {{ attempt.maxScore }}</span>
                          </div>
                          <p-button label="Submit Quiz" icon="pi pi-check" severity="success" size="small" (onClick)="submitActiveQuiz()" />
                        </div>

                        @for (q of attempt.questions; track q.questionBankItemId) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-2">
                            <div class="text-sm font-medium">{{ q.displayOrder }}. {{ q.questionText }} <span class="text-xs text-[var(--text-muted)]">({{ q.marks }} pts)</span></div>
                            @if (q.options.length > 0) {
                              <div class="space-y-1.5">
                                @for (opt of q.options; track opt.key) {
                                  <button
                                    type="button"
                                    (click)="selectQuizOption(q.questionBankItemId, opt.key)"
                                    class="w-full text-left px-3 py-2 rounded-lg border text-xs transition-colors"
                                    [class.border-[var(--brand-primary)]]="isOptionSelected(q.questionBankItemId, opt.key)"
                                    [class.bg-[var(--surface-muted)]]="isOptionSelected(q.questionBankItemId, opt.key)"
                                  >
                                    <strong class="font-mono-code mr-2">{{ opt.key }}.</strong>{{ opt.label }}
                                  </button>
                                }
                              </div>
                            } @else {
                              <input pInputText [(ngModel)]="shortAnswers[q.questionBankItemId]" placeholder="Enter short answer..." class="w-full" />
                            }
                          </div>
                        }
                      </div>
                    } @else if (lastQuizResult(); as res) {
                      <div class="rounded-2xl border border-emerald-400 bg-[var(--surface-card)] p-5 space-y-3">
                        <div class="flex items-center justify-between">
                          <h3 class="text-base font-semibold m-0">Quiz Graded: {{ res.quizTitle }}</h3>
                          <app-status-badge [label]="res.passed ? 'Passed (' + res.percentage + '%)' : 'Needs Review (' + res.percentage + '%)'" [tone]="res.passed ? 'success' : 'warning'" />
                        </div>
                        <div class="text-sm font-mono-code">Score: {{ res.scoreObtained }} / {{ res.maxScore }}</div>
                        <div class="space-y-2">
                          @for (fb of res.questionBreakdown; track fb.questionBankItemId) {
                            <div class="rounded-xl bg-[var(--surface-muted)]/50 p-3 text-xs space-y-1">
                              <div class="flex justify-between font-medium"><span>{{ fb.questionText }}</span><span>{{ fb.marksAwarded }}/{{ fb.maxMarks }}</span></div>
                              @if (fb.explanation) {
                                <div class="text-[var(--text-muted)]">{{ fb.explanation }}</div>
                              }
                            </div>
                          }
                        </div>
                        <p-button label="Back to Quizzes" severity="secondary" size="small" (onClick)="lastQuizResult.set(null)" />
                      </div>
                    } @else if (quizzes().length === 0) {
                      <app-empty-state title="No quizzes published" description="Online assessments and practice quizzes will appear here." />
                    } @else {
                      @for (qz of quizzes(); track qz.id) {
                        <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex items-center justify-between gap-3">
                          <div>
                            <h3 class="text-sm font-semibold m-0">{{ qz.title }}</h3>
                            <div class="text-xs text-[var(--text-muted)]">
                              {{ qz.assessmentKind }} · {{ qz.questionsCount }} questions · {{ qz.durationMinutes }}m · Pass {{ qz.passingPercent }}%
                              @if (qz.bestScorePercentByCurrentStudent !== null && qz.bestScorePercentByCurrentStudent !== undefined) {
                                · Best Score: <strong>{{ qz.bestScorePercentByCurrentStudent }}%</strong>
                              }
                            </div>
                          </div>
                          <p-button label="Start Quiz" icon="pi pi-play" size="small" (onClick)="startQuiz(qz.id)" />
                        </div>
                      }
                    }
                  </div>
                </p-tabpanel>

                <p-tabpanel value="discussions">
                  <div class="space-y-4 pt-2">
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                      <input pInputText [(ngModel)]="threadForm.title" placeholder="Start a discussion topic..." class="w-full" />
                      <textarea pTextarea rows="2" [(ngModel)]="threadForm.body" placeholder="Ask a question or share course notes..." class="w-full"></textarea>
                      <div class="flex justify-end"><p-button label="Post Thread" icon="pi pi-comments" size="small" (onClick)="postThread()" /></div>
                    </div>

                    @for (th of threads(); track th.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                        <div class="flex items-start justify-between gap-2">
                          <div>
                            <h4 class="text-sm font-semibold m-0">{{ th.title }}</h4>
                            <div class="text-xs text-[var(--text-muted)]">{{ th.authorName }} · {{ th.replyCount }} replies</div>
                          </div>
                          @if (th.isPinned) {
                            <app-status-badge label="Pinned" tone="info" />
                          }
                        </div>
                        <p class="text-xs m-0">{{ th.body }}</p>
                        @for (rep of th.replies; track rep.id) {
                          <div class="ml-4 pl-3 border-l-2 border-[var(--border-subtle)] text-xs space-y-1">
                            <div class="flex items-center gap-2 font-medium">
                              <span>{{ rep.authorName }}</span>
                              @if (rep.isInstructorEndorsed) {
                                <app-status-badge label="Instructor Endorsed" tone="success" />
                              }
                            </div>
                            <p class="m-0">{{ rep.body }}</p>
                          </div>
                        }
                        <div class="flex gap-2">
                          <input pInputText [(ngModel)]="replyDrafts[th.id]" placeholder="Write a reply..." class="flex-1" />
                          <p-button label="Reply" size="small" (onClick)="postReply(th.id)" />
                        </div>
                      </div>
                    }
                  </div>
                </p-tabpanel>

                <p-tabpanel value="notices">
                  <div class="grid grid-cols-1 md:grid-cols-2 gap-4 pt-2">
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                      <h3 class="text-sm font-semibold m-0">Course Announcements ({{ announcements().length }})</h3>
                      @for (an of announcements(); track an.id) {
                        <div class="rounded-xl bg-[var(--surface-muted)]/50 p-3 text-xs space-y-1">
                          <div class="font-semibold">{{ an.title }}</div>
                          <div>{{ an.message }}</div>
                          <div class="text-[var(--text-muted)]">{{ an.publishedBy }}</div>
                        </div>
                      }
                    </div>
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                      <h3 class="text-sm font-semibold m-0">Faculty Feedback ({{ feedbackList().length }})</h3>
                      @for (fb of feedbackList(); track fb.id) {
                        <div class="rounded-xl bg-[var(--surface-muted)]/50 p-3 text-xs space-y-1">
                          <div class="flex justify-between font-semibold"><span>{{ fb.feedbackCategory }}</span><span>{{ fb.ratingOutOf5 ? fb.ratingOutOf5 + '/5' : '' }}</span></div>
                          <div>{{ fb.comments }}</div>
                          <div class="text-[var(--text-muted)]">{{ fb.authorName }}</div>
                        </div>
                      }
                    </div>
                  </div>
                </p-tabpanel>
              </p-tabpanels>
            </p-tabs>
          </main>
        </div>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="submitModalOpen" header="Submit Assignment" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <textarea pTextarea rows="4" [(ngModel)]="submissionText" placeholder="Enter your assignment response or repository/project summary..." class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="submitModalOpen = false" />
            <p-button label="Submit Assignment" icon="pi pi-check" (onClick)="submitAssignment()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="certModalOpen" header="Course Completion Certificate" [modal]="true" [style]="{ width: '38rem', maxWidth: '95vw' }">
        @if (certificate(); as cert) {
          <div class="rounded-2xl border-2 border-[var(--brand-primary)] p-6 text-center space-y-3">
            <div class="text-xs uppercase tracking-widest text-[var(--text-muted)]">{{ cert.collegeName }}</div>
            <h2 class="text-xl font-bold m-0">Certificate of Completion</h2>
            <p class="text-sm m-0">Awarded to <strong>{{ cert.studentName }}</strong> ({{ cert.studentIdNumber }})</p>
            <div class="text-base font-semibold text-[var(--brand-primary)]">{{ cert.courseCode }} · {{ cert.courseTitle }}</div>
            <div class="text-xs font-mono-code">Completion: {{ cert.completionPercent }}% · Final Score: {{ cert.finalScorePercent }}%</div>
            <div class="text-[11px] font-mono-code text-[var(--text-muted)] break-all">Certificate #: {{ cert.certificateNumber }} · Hash: {{ cert.verificationHash }}</div>
            <div class="flex justify-center gap-2 pt-2">
              <p-button label="Print Certificate" icon="pi pi-print" severity="secondary" [outlined]="true" (onClick)="printWindow()" />
              <p-button label="Close" (onClick)="certModalOpen = false" />
            </div>
          </div>
        }
      </p-dialog>
    </div>
  `
})
export class LmsCoursePlayerPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(LmsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly notify = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected activeTab = 'lesson';
  protected courseId = '';
  protected readonly detail = signal<LmsCourseDetail | null>(null);
  protected readonly selectedLesson = signal<LmsLesson | null>(null);
  protected readonly assignments = signal<LmsAssignment[]>([]);
  protected readonly quizzes = signal<LmsQuiz[]>([]);
  protected readonly threads = signal<LmsDiscussionThread[]>([]);
  protected readonly announcements = signal<LmsCourseAnnouncement[]>([]);
  protected readonly feedbackList = signal<LmsFacultyFeedback[]>([]);
  protected readonly activeQuizAttempt = signal<StartQuizAttemptResponse | null>(null);
  protected readonly lastQuizResult = signal<LmsQuizAttempt | null>(null);
  protected readonly certificate = signal<LmsCompletionCertificate | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected submitModalOpen = false;
  protected certModalOpen = false;
  protected selectedAssignmentId = '';
  protected submissionText = '';
  protected threadForm = { title: '', body: '' };
  protected replyDrafts: Record<string, string> = {};
  protected quizSelections: Record<string, string[]> = {};
  protected shortAnswers: Record<string, string> = {};

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    this.courseId = this.route.snapshot.paramMap.get('courseId') ?? '';
    if (this.courseId) {
      await this.loadAll();
    }
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const [det, asg, qz, th, an, fb] = await Promise.all([
        firstValueFrom(this.api.getCourseDetail(this.courseId, collegeId)),
        firstValueFrom(this.api.getAssignments(this.courseId, collegeId)),
        firstValueFrom(this.api.getQuizzes(this.courseId, collegeId)),
        firstValueFrom(this.api.getDiscussions(this.courseId, collegeId)),
        firstValueFrom(this.api.getAnnouncements(this.courseId, collegeId)),
        firstValueFrom(this.api.getFacultyFeedback(this.courseId, collegeId))
      ]);

      this.detail.set(det);
      this.assignments.set(asg);
      this.quizzes.set(qz);
      this.threads.set(th);
      this.announcements.set(an);
      this.feedbackList.set(fb);

      if (!this.selectedLesson()) {
        const firstLesson = det.modules.flatMap((m) => m.lessons).find((l) => !l.isLockedForCurrentStudent);
        if (firstLesson) this.selectedLesson.set(firstLesson);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected selectLesson(lesson: LmsLesson): void {
    this.selectedLesson.set(lesson);
    this.activeTab = 'lesson';
  }

  async markLessonCompleted(lesson: LmsLesson): Promise<void> {
    try {
      const res = await firstValueFrom(this.api.recordLessonProgress(lesson.id, {
        collegeId: this.context.selectedCollegeId(),
        watchedSeconds: lesson.durationMinutes * 60,
        progressPercent: 100,
        markCompleted: true
      }));
      this.notify.success('Lesson completed', `Course progress updated to ${res.courseCompletionPercent}%.`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not record progress', parseApiError(err).detail);
    }
  }

  async downloadMaterial(lesson: LmsLesson): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.downloadLessonAttachment(lesson.id, this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = lesson.attachmentFileName ?? 'lesson-material.pdf';
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      this.notify.error('Download failed', parseApiError(err).detail);
    }
  }

  protected openSubmitModal(assignmentId: string): void {
    this.selectedAssignmentId = assignmentId;
    this.submissionText = '';
    this.submitModalOpen = true;
  }

  async submitAssignment(): Promise<void> {
    try {
      await firstValueFrom(this.api.submitAssignment(this.selectedAssignmentId, {
        collegeId: this.context.selectedCollegeId(),
        submissionText: this.submissionText
      }));
      this.submitModalOpen = false;
      this.notify.success('Assignment submitted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Submission failed', parseApiError(err).detail);
    }
  }

  async startQuiz(quizId: string): Promise<void> {
    try {
      this.quizSelections = {};
      this.shortAnswers = {};
      const res = await firstValueFrom(this.api.startQuizAttempt(quizId, this.context.selectedCollegeId()));
      this.activeQuizAttempt.set(res);
    } catch (err) {
      this.notify.error('Could not start quiz', parseApiError(err).detail);
    }
  }

  protected selectQuizOption(questionId: string, optionKey: string): void {
    this.quizSelections[questionId] = [optionKey];
  }

  protected isOptionSelected(questionId: string, optionKey: string): boolean {
    return (this.quizSelections[questionId] ?? []).includes(optionKey);
  }

  async submitActiveQuiz(): Promise<void> {
    const attempt = this.activeQuizAttempt();
    if (!attempt) return;
    try {
      const graded = await firstValueFrom(this.api.submitQuizAttempt(attempt.attemptId, {
        collegeId: this.context.selectedCollegeId(),
        answers: attempt.questions.map((q) => ({
          questionBankItemId: q.questionBankItemId,
          selectedKeys: this.quizSelections[q.questionBankItemId] ?? [],
          shortAnswerText: this.shortAnswers[q.questionBankItemId] ?? null
        }))
      }));
      this.activeQuizAttempt.set(null);
      this.lastQuizResult.set(graded);
      this.notify.success('Quiz graded', `${graded.percentage}% (${graded.passed ? 'Passed' : 'Completed'})`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Quiz submission failed', parseApiError(err).detail);
    }
  }

  async postThread(): Promise<void> {
    try {
      await firstValueFrom(this.api.createDiscussionThread(this.courseId, {
        collegeId: this.context.selectedCollegeId(),
        title: this.threadForm.title,
        body: this.threadForm.body,
        isPinned: false
      }));
      this.threadForm = { title: '', body: '' };
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not post thread', parseApiError(err).detail);
    }
  }

  async postReply(threadId: string): Promise<void> {
    const body = this.replyDrafts[threadId];
    if (!body?.trim()) return;
    try {
      await firstValueFrom(this.api.addDiscussionReply(threadId, { collegeId: this.context.selectedCollegeId(), body }));
      this.replyDrafts[threadId] = '';
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not post reply', parseApiError(err).detail);
    }
  }

  async claimCertificate(): Promise<void> {
    try {
      const cert = await firstValueFrom(this.api.issueCertificate(this.courseId, this.context.selectedCollegeId(), null));
      this.certificate.set(cert);
      this.certModalOpen = true;
    } catch (err) {
      this.notify.error('Certificate unavailable', parseApiError(err).detail);
    }
  }

  protected printWindow(): void {
    const cert = this.certificate();
    if (cert) {
      this.officialDocs.openLmsCertificate(cert);
      return;
    }
    window.print();
  }
}
