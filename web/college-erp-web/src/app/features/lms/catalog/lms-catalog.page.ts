import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { Course, Semester, Subject } from '@core/admin/admin.models';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { LmsApiService } from '@core/lms/lms-api.service';
import { ContentAccessPolicy, LmsCourseListItem } from '@core/lms/lms.models';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-lms-catalog-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    SelectModule,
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
      <app-page-header
        eyebrow="Learning Management System"
        title="Course Catalog & Learning Hub"
        subtitle="Explore interactive video & PDF courses, track lesson completion progress bars, submit assignments, take timed quizzes, and earn verified completion certificates."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canManage()) {
            <a routerLink="/lms/authoring" class="no-underline">
              <p-button label="Instructor Studio" icon="pi pi-pencil" severity="secondary" [outlined]="true" size="small" />
            </a>
            <p-button label="New LMS Course" icon="pi pi-plus" size="small" (onClick)="createModalOpen = true" />
          }
          @if (canReadAnalytics()) {
            <a routerLink="/lms/analytics" class="no-underline">
              <p-button label="Learning Analytics" icon="pi pi-chart-bar" severity="secondary" [outlined]="true" size="small" />
            </a>
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      <div class="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
        <div class="flex items-center gap-2 flex-1 min-w-60">
          <i class="pi pi-search text-[var(--text-muted)]"></i>
          <input
            pInputText
            [(ngModel)]="searchTerm"
            (ngModelChange)="loadAll()"
            placeholder="Search courses by code, title, or instructor..."
            class="w-full"
          />
        </div>
        <span class="text-xs font-mono-code text-[var(--text-muted)]">{{ courses().length }} courses available</span>
      </div>

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && courses().length === 0) {
        <app-skeleton-loader [rows]="4" />
      } @else if (courses().length === 0) {
        <app-empty-state title="No LMS courses available" description="Create and publish an LMS course from the Instructor Studio to begin learning." />
      } @else {
        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
          @for (course of courses(); track course.id) {
            <article class="group rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] overflow-hidden shadow-xs hover:shadow-md transition-all flex flex-col justify-between">
              <div>
                <div class="h-24 p-4 flex flex-col justify-between text-white" [style.background]="coverGradient(course.coverColorTheme)">
                  <div class="flex items-center justify-between gap-2">
                    <span class="font-mono-code text-xs font-semibold px-2 py-0.5 rounded-full bg-black/25 backdrop-blur-xs">{{ course.code }}</span>
                    <app-status-badge [label]="course.status" [tone]="courseTone(course.status)" />
                  </div>
                  <div class="text-[11px] opacity-90 truncate">{{ course.subjectName || course.courseName || 'Institutional Curriculum' }}</div>
                </div>

                <div class="p-4 space-y-3">
                  <div>
                    <h2 class="text-base font-semibold text-[var(--text-primary)] m-0 leading-snug">{{ course.title }}</h2>
                    @if (course.subtitle) {
                      <p class="text-xs text-[var(--text-muted)] mt-1 mb-0 line-clamp-2">{{ course.subtitle }}</p>
                    }
                  </div>

                  <div class="flex flex-wrap items-center gap-3 text-xs text-[var(--text-muted)]">
                    <span><i class="pi pi-user mr-1"></i>{{ course.instructorName }}</span>
                    <span><i class="pi pi-book mr-1"></i>{{ course.modulesCount }} modules · {{ course.lessonsCount }} lessons</span>
                  </div>

                  <div class="space-y-1">
                    <div class="flex justify-between text-xs">
                      <span class="text-[var(--text-muted)]">{{ course.isEnrolledByCurrentStudent ? 'Your Progress' : 'Enrolled Learners' }}</span>
                      <span class="font-mono-code font-semibold">
                        {{ course.isEnrolledByCurrentStudent ? (course.currentStudentCompletionPercent ?? 0) + '%' : course.enrolledCount + ' learners' }}
                      </span>
                    </div>
                    <div class="h-2 w-full rounded-full bg-[var(--surface-muted)] overflow-hidden">
                      <div
                        class="h-full rounded-full transition-all duration-500"
                        [style.width.%]="course.isEnrolledByCurrentStudent ? (course.currentStudentCompletionPercent ?? 0) : 0"
                        style="background: var(--gradient-brand);"
                      ></div>
                    </div>
                  </div>
                </div>
              </div>

              <div class="px-4 py-3 border-t border-[var(--border-subtle)] bg-[var(--surface-muted)]/30 flex items-center justify-between gap-2">
                <span class="text-[11px] text-[var(--text-muted)]">{{ course.accessPolicy }}</span>
                <div class="flex items-center gap-2">
                  @if (course.status === 'Draft' && canManage()) {
                    <p-button label="Publish" icon="pi pi-send" severity="success" size="small" (onClick)="publishCourse(course.id)" />
                  }
                  @if (!course.isEnrolledByCurrentStudent && course.status === 'Published' && canLearn()) {
                    <p-button label="Enroll" icon="pi pi-sign-in" severity="secondary" [outlined]="true" size="small" (onClick)="enrollSelf(course.id)" />
                  }
                  <p-button label="Open Course" icon="pi pi-arrow-right" iconPos="right" size="small" (onClick)="openCourse(course.id)" />
                </div>
              </div>
            </article>
          }
        </div>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="createModalOpen" header="Create LMS Course" [modal]="true" [style]="{ width: '34rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <div class="grid grid-cols-2 gap-2">
            <div><label for="lms-code" class="text-xs font-medium">Course Code *</label><input id="lms-code" pInputText [(ngModel)]="courseForm.code" class="w-full mt-1" placeholder="CS-LMS-101" /></div>
            <div><label for="lms-title" class="text-xs font-medium">Course Title *</label><input id="lms-title" pInputText [(ngModel)]="courseForm.title" class="w-full mt-1" placeholder="Algorithms & Data Structures" /></div>
          </div>
          <div><label for="lms-sub" class="text-xs font-medium">Subtitle</label><input id="lms-sub" pInputText [(ngModel)]="courseForm.subtitle" class="w-full mt-1" /></div>
          <div><label for="lms-desc" class="text-xs font-medium">Description *</label><textarea id="lms-desc" pTextarea rows="3" [(ngModel)]="courseForm.description" class="w-full mt-1"></textarea></div>
          <div class="grid grid-cols-3 gap-2">
            <p-select [options]="academicCourses()" optionLabel="name" optionValue="id" [(ngModel)]="courseForm.courseId" placeholder="Academic Program" [showClear]="true" styleClass="w-full" />
            <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="courseForm.semesterId" placeholder="Semester" [showClear]="true" styleClass="w-full" />
            <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="courseForm.subjectId" placeholder="Subject" [showClear]="true" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-2">
            <div><label for="lms-policy" class="text-xs font-medium">Access Policy</label><p-select inputId="lms-policy" [options]="accessPolicies" [(ngModel)]="courseForm.accessPolicy" styleClass="w-full mt-1" /></div>
            <div><label for="lms-inst" class="text-xs font-medium">Instructor Name</label><input id="lms-inst" pInputText [(ngModel)]="courseForm.instructorName" class="w-full mt-1" /></div>
          </div>
          <div class="flex flex-wrap gap-4">
            <div class="flex items-center gap-2"><p-checkbox [(ngModel)]="courseForm.requireSequentialProgress" [binary]="true" inputId="lms-seq" /><label for="lms-seq" class="text-xs">Require sequential module unlock</label></div>
            <div class="flex items-center gap-2"><p-checkbox [(ngModel)]="courseForm.certificateEnabled" [binary]="true" inputId="lms-cert" /><label for="lms-cert" class="text-xs">Issue completion certificate</label></div>
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="createModalOpen = false" />
            <p-button label="Create Course" icon="pi pi-check" (onClick)="saveCourse()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class LmsCatalogPage implements OnInit {
  private readonly api = inject(LmsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly auth = inject(AuthService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly notify = inject(NotificationService);
  private readonly router = inject(Router);

  protected readonly courses = signal<LmsCourseListItem[]>([]);
  protected readonly academicCourses = signal<Course[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly subjects = signal<Subject[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected searchTerm = '';
  protected createModalOpen = false;

  protected readonly canManage = computed(() => this.auth.hasPermission('lms.manage'));
  protected readonly canReadAnalytics = computed(() => this.auth.hasPermission('lms.read'));
  protected readonly canLearn = computed(() => this.auth.hasPermission('lms.learn'));
  protected readonly accessPolicies: ContentAccessPolicy[] = ['EnrolledStudentsOnly', 'CourseCohort', 'OpenTenant', 'SequentialModules'];

  protected courseForm = {
    code: '',
    title: '',
    subtitle: '',
    description: '',
    courseId: null as string | null,
    semesterId: null as string | null,
    subjectId: null as string | null,
    instructorName: '',
    accessPolicy: 'EnrolledStudentsOnly' as ContentAccessPolicy,
    requireSequentialProgress: false,
    certificateEnabled: true
  };

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const res = await firstValueFrom(this.api.getCourses({ collegeId, search: this.searchTerm || undefined, pageNumber: 1, pageSize: 40 }));
      this.courses.set(res.items);

      if (this.canManage()) {
        const [crs, sem, sub] = await Promise.all([
          firstValueFrom(this.adminApi.getCourses({ collegeId, pageNumber: 1, pageSize: 50 })),
          firstValueFrom(this.adminApi.getSemesters({ collegeId, pageNumber: 1, pageSize: 50 })),
          firstValueFrom(this.adminApi.getSubjects({ collegeId, pageNumber: 1, pageSize: 100 }))
        ]);
        this.academicCourses.set(crs.items);
        this.semesters.set(sem.items);
        this.subjects.set(sub.items);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async saveCourse(): Promise<void> {
    try {
      const created = await firstValueFrom(this.api.upsertCourse({
        collegeId: this.context.selectedCollegeId(),
        code: this.courseForm.code,
        title: this.courseForm.title,
        subtitle: this.courseForm.subtitle || null,
        description: this.courseForm.description,
        courseId: this.courseForm.courseId,
        semesterId: this.courseForm.semesterId,
        subjectId: this.courseForm.subjectId,
        instructorName: this.courseForm.instructorName || null,
        accessPolicy: this.courseForm.accessPolicy,
        requireSequentialProgress: this.courseForm.requireSequentialProgress,
        minimumCompletionPercentForCertificate: 80,
        minimumPassScorePercent: 50,
        certificateEnabled: this.courseForm.certificateEnabled
      }));
      this.createModalOpen = false;
      this.notify.success('LMS course created', created.course.title);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not create course', parseApiError(err).detail);
    }
  }

  async publishCourse(courseId: string): Promise<void> {
    try {
      await firstValueFrom(this.api.publishCourse(courseId, this.context.selectedCollegeId()));
      this.notify.success('Course published for learners');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Publish failed', parseApiError(err).detail);
    }
  }

  async enrollSelf(courseId: string): Promise<void> {
    try {
      await firstValueFrom(this.api.enrollStudent(courseId, this.context.selectedCollegeId(), null));
      this.notify.success('Enrolled successfully');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Enrollment failed', parseApiError(err).detail);
    }
  }

  protected openCourse(courseId: string): void {
    void this.router.navigate(['/lms/courses', courseId]);
  }

  protected coverGradient(theme?: string | null): string {
    switch (theme) {
      case 'emerald': return 'linear-gradient(135deg, #059669, #0d9488)';
      case 'amber': return 'linear-gradient(135deg, #d97706, #ea580c)';
      default: return 'linear-gradient(135deg, #4f46e5, #2563eb)';
    }
  }

  protected courseTone(status: string): BadgeTone {
    switch (status) {
      case 'Published': return 'success';
      case 'Draft': return 'warning';
      default: return 'neutral';
    }
  }
}
