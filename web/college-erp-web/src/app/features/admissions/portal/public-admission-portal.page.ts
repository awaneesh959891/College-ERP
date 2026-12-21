import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, firstValueFrom, of } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { AdmissionsApiService } from '@core/admissions/admissions-api.service';
import {
  BOARD_NAME_DROPDOWN_OPTIONS,
  CATEGORY_DROPDOWN_OPTIONS,
  GENDER_DROPDOWN_OPTIONS,
  STANDARD_DOCUMENT_CHECKLIST,
  isFilenameAllowedForAcceptedTypes,
  normalizeAcceptedTypesToHtmlAccept
} from '@core/admissions/admission-form-presets';
import {
  PublicAdmissionCycle,
  PublicCollegeAnnouncement,
  PublicCollegePortal,
  ReservationCategory,
  SubmitPublicApplicationResponse
} from '@core/admissions/admissions.models';
import { AuthApiService } from '@core/auth/auth-api.service';
import { ThemeService } from '@core/services/theme.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { AutoFocusDirective } from '@shared/directives/auto-focus.directive';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';

interface PendingDocUpload {
  code: string;
  name: string;
  file: File;
  previewUrl: string | null;
}

@Component({
  selector: 'app-public-admission-portal-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    InputNumberModule,
    SelectModule,
    TextareaModule,
    ToastModule,
    AutoFocusDirective,
    StatusBadgeComponent,
    ErrorStateComponent,
    EmptyStateComponent,
    SkeletonLoaderComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p-toast position="top-right" />
    <div class="min-h-screen bg-[var(--surface-canvas)] text-[var(--text-primary)]">
      <!-- Top Branded Header -->
      <header class="sticky top-0 z-30 border-b border-[var(--border-subtle)] bg-[var(--surface-card)]/90 backdrop-blur-md">
        <div class="max-w-6xl mx-auto px-4 sm:px-6 h-16 flex items-center justify-between gap-4">
          <div class="flex items-center gap-3 min-w-0">
            <a routerLink="/admissions/portal" class="flex items-center gap-2.5 no-underline text-[var(--text-primary)]">
              <span class="w-9 h-9 rounded-xl flex items-center justify-center text-white font-bold text-sm shadow-sm" style="background: var(--gradient-brand);">
                CE
              </span>
              <div>
                <div class="text-sm font-bold leading-tight">CollegeERP Admissions</div>
                <div class="text-[11px] font-medium text-[var(--text-brand)]">Multi-College Admission Portal</div>
              </div>
            </a>
          </div>

          <div class="flex items-center gap-2 flex-wrap justify-end">
            <a routerLink="/site" class="no-underline hidden sm:inline-block">
              <p-button label="College Websites" icon="pi pi-globe" severity="secondary" [outlined]="true" size="small" />
            </a>
            <a routerLink="/admissions/track" class="no-underline">
              <p-button label="Track Application" icon="pi pi-search" severity="secondary" [outlined]="true" size="small" />
            </a>
            <p-button
              [icon]="theme.isDark() ? 'pi pi-sun' : 'pi pi-moon'"
              severity="secondary"
              [text]="true"
              size="small"
              ariaLabel="Toggle theme"
              (onClick)="theme.toggleDarkMode()"
            />
            <a routerLink="/auth/login" class="no-underline">
              <p-button label="Staff Sign In" severity="secondary" [text]="true" size="small" />
            </a>
          </div>
        </div>
      </header>

      <main class="max-w-6xl mx-auto px-4 sm:px-6 py-8 space-y-8 animate-page-enter">
        @if (error()) {
          <app-error-state
            [title]="error()!.title"
            [detail]="error()!.detail"
            [correlationId]="error()!.correlationId"
            (retry)="initialize()"
          />
        } @else if (loading()) {
          <app-skeleton-loader preset="card" [rows]="3" />
        } @else if (!portal()) {
          <!-- Colleges Directory & Admission Announcements -->
          <section
            class="relative overflow-hidden rounded-2xl p-6 sm:p-8 text-white shadow-lg"
            style="background: var(--gradient-hero-banner);"
          >
            <div class="flex flex-col md:flex-row md:items-center md:justify-between gap-4 relative z-10">
              <div class="space-y-2 max-w-2xl">
                <span class="inline-flex items-center gap-1.5 px-3 py-0.5 rounded-full text-[11px] font-semibold uppercase tracking-wider bg-white/15 border border-white/25">
                  <span class="w-1.5 h-1.5 rounded-full bg-emerald-300 animate-pulse-soft"></span>
                  Admissions Open 2026
                </span>
                <h1 class="text-2xl sm:text-3xl font-bold tracking-tight m-0 text-white">
                  Discover Open College Admission Cycles
                </h1>
                <p class="text-sm text-indigo-100 m-0">
                  Apply online with configurable multi-step forms, transparent eligibility checks, document verification, merit selection, and instant offer tracking.
                </p>
              </div>
              <a routerLink="/admissions/track" class="no-underline shrink-0">
                <button
                  type="button"
                  class="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl text-sm font-semibold bg-white text-indigo-700 hover:bg-indigo-50 border-0 shadow-md cursor-pointer transition-all"
                >
                  <i class="pi pi-compass text-xs"></i>
                  <span>Track Existing Application</span>
                </button>
              </a>
            </div>
          </section>

          @if (announcements().length === 0) {
            <app-empty-state
              title="No active admission announcements"
              description="Colleges publish upcoming academic admission cycles here once enrollment windows open."
              icon="pi pi-graduation-cap"
            />
          } @else {
            <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5 animate-stagger">
              @for (col of announcements(); track col.collegeId) {
                <article class="surface-card surface-card-interactive relative overflow-hidden p-5 flex flex-col justify-between gap-4">
                  <div
                    class="absolute inset-x-0 top-0 h-[3px]"
                    [style.background]="col.primaryColor || '#4f46e5'"
                    aria-hidden="true"
                  ></div>
                  <div class="space-y-3 pt-1">
                    <div class="flex items-start justify-between gap-3">
                      <span
                        class="w-11 h-11 rounded-xl flex items-center justify-center text-white font-bold text-sm shrink-0 shadow-sm"
                        [style.background]="col.primaryColor || '#4f46e5'"
                      >
                        {{ (col.shortName || col.name).slice(0, 3).toUpperCase() }}
                      </span>
                      <app-status-badge [label]="col.openCycleCount + ' Open Cycle(s)'" tone="success" />
                    </div>
                    <div>
                      <h2 class="text-base font-bold m-0">{{ col.name }}</h2>
                      <p class="text-xs text-[var(--text-muted)] mt-0.5 mb-0">
                        {{ col.city || 'Campus' }}{{ col.country ? ', ' + col.country : '' }}
                      </p>
                    </div>
                    <div class="flex flex-wrap gap-1.5">
                      @for (t of col.openCycleTitles; track t) {
                        <span class="text-[11px] font-medium px-2.5 py-0.5 rounded-full bg-[var(--tint-indigo-bg)] text-[var(--tint-indigo-text)] border border-[var(--tint-indigo-border)]">
                          {{ t }}
                        </span>
                      }
                    </div>
                  </div>
                  <p-button
                    label="View Portal & Apply"
                    icon="pi pi-arrow-right"
                    styleClass="w-full"
                    (onClick)="openCollegePortal(col.slug)"
                  />
                </article>
              }
            </div>
          }
        } @else if (submissionResult(); as receipt) {
          <!-- Confirmation & Application Fee Step -->
          <section class="surface-card p-6 sm:p-8 max-w-3xl mx-auto space-y-6 animate-card-enter">
            <div class="flex items-start gap-4">
              <span class="w-12 h-12 rounded-2xl bg-[var(--tint-emerald-bg)] text-[var(--tint-emerald-text)] border border-[var(--tint-emerald-border)] flex items-center justify-center shrink-0">
                <i class="pi pi-check-circle text-2xl"></i>
              </span>
              <div>
                <app-status-badge label="Application Submitted" tone="success" />
                <h1 class="text-2xl font-bold mt-2 mb-1">Thank you, {{ receipt.detail.firstName }}!</h1>
                <p class="text-sm text-[var(--text-secondary)] m-0">
                  Save your credentials below to track verification, merit ranking, seat allocation, and offer letters.
                </p>
              </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 rounded-xl bg-[var(--surface-muted)] p-4 border border-[var(--border-subtle)]">
              <div>
                <div class="text-xs uppercase font-semibold text-[var(--text-muted)]">Application Number</div>
                <div class="text-lg font-mono-code font-bold mt-0.5">{{ receipt.applicationNumber }}</div>
              </div>
              <div>
                <div class="text-xs uppercase font-semibold text-[var(--text-muted)]">Tracking Access Code</div>
                <div class="text-lg font-mono-code font-bold text-[var(--text-brand)] mt-0.5">{{ receipt.trackingAccessCode }}</div>
              </div>
            </div>

            @if (receipt.applicationFeeAmount > 0 && !appFeePaid()) {
              <div class="rounded-xl border border-[var(--border-subtle)] p-5 space-y-4">
                <div class="flex items-center justify-between flex-wrap gap-2">
                  <div>
                    <h2 class="text-base font-bold m-0">Application Fee Payment</h2>
                    <p class="text-xs text-[var(--text-secondary)] m-0">
                      Amount Due: <strong>{{ receipt.currencyCode }} {{ receipt.applicationFeeAmount | number: '1.2-2' }}</strong>
                    </p>
                  </div>
                  <app-status-badge label="Payment Pending" tone="warning" />
                </div>

                <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 items-end">
                  <div class="space-y-1.5">
                    <label for="pub-pay-method" class="block text-xs font-semibold">Payment Method</label>
                    <p-select inputId="pub-pay-method" [options]="paymentMethods" [(ngModel)]="paymentForm.method" styleClass="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="pub-pay-ref" class="block text-xs font-semibold">Transaction Reference</label>
                    <input id="pub-pay-ref" type="text" pInputText appAutoFocus [(ngModel)]="paymentForm.reference" class="w-full" />
                  </div>
                </div>

                <div class="flex justify-end">
                  <p-button
                    label="Confirm Application Fee Payment"
                    icon="pi pi-credit-card"
                    [loading]="paying()"
                    (onClick)="payApplicationFee()"
                  />
                </div>
              </div>
            } @else {
              <div class="rounded-xl bg-[var(--status-success-bg)] border border-[var(--status-success-border)] p-4 text-sm text-[var(--status-success-text)]">
                Application fee status: <strong>Completed</strong>.
              </div>
            }

            <div class="flex flex-wrap items-center justify-between gap-3 pt-2">
              <p-button label="Back to Announcements" severity="secondary" [outlined]="true" (onClick)="resetPortal()" />
              <p-button label="Open Application Tracker" icon="pi pi-arrow-right" (onClick)="goToTracker(receipt)" />
            </div>
          </section>
        } @else {
          <!-- Selected College Portal & Multi-Step Wizard -->
          <div class="space-y-6">
            <div class="surface-card relative overflow-hidden p-6 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
              <div
                class="pointer-events-none absolute inset-y-0 left-0 w-1"
                [style.background]="portal()!.primaryColor || 'var(--gradient-brand)'"
                aria-hidden="true"
              ></div>
              <div class="space-y-1 pl-1">
                <a routerLink="/admissions/portal" class="text-xs font-semibold text-[var(--text-brand)] no-underline inline-flex items-center gap-1 hover:underline">
                  <i class="pi pi-arrow-left text-[10px]"></i> All Colleges
                </a>
                <h1 class="text-2xl font-bold m-0">{{ portal()!.name }}</h1>
                <p class="text-xs text-[var(--text-secondary)] m-0">
                  {{ portal()!.city }}{{ portal()!.country ? ', ' + portal()!.country : '' }} · {{ portal()!.primaryEmail }}
                </p>
              </div>
              <app-status-badge [label]="portal()!.openCycles.length + ' Open Cycle(s)'" tone="info" />
            </div>

            <!-- Stepper Progress Bar -->
            <nav aria-label="Application steps" class="surface-card p-3 sm:p-4">
              <ol class="grid grid-cols-2 sm:grid-cols-4 gap-3 list-none p-0 m-0">
                @for (step of wizardSteps; track step.index) {
                  <li>
                    <button
                      type="button"
                      [disabled]="step.index > currentStep()"
                      (click)="step.index < currentStep() ? currentStep.set(step.index) : null"
                      class="w-full text-left rounded-xl p-3 border transition-all flex items-center gap-2.5 bg-transparent"
                      [class.cursor-pointer]="step.index <= currentStep()"
                      [class.cursor-not-allowed]="step.index > currentStep()"
                      [class.opacity-65]="step.index > currentStep()"
                      [class.border-[var(--brand-primary)]]="currentStep() === step.index"
                      [class.bg-[var(--surface-active)]]="currentStep() === step.index"
                      [class.border-[var(--status-success-border)]]="step.index < currentStep()"
                      [class.bg-[var(--status-success-bg)]]="step.index < currentStep()"
                      [class.border-[var(--border-subtle)]]="step.index > currentStep()"
                    >
                      <span
                        class="w-7 h-7 rounded-full text-xs font-bold flex items-center justify-center shrink-0"
                        [class.bg-[var(--brand-primary)]]="currentStep() === step.index"
                        [class.text-white]="currentStep() <= step.index && currentStep() === step.index"
                        [class.bg-emerald-600]="step.index < currentStep()"
                        [class.text-emerald-50]="step.index < currentStep()"
                        [class.bg-[var(--surface-muted)]]="step.index > currentStep()"
                        [class.text-[var(--text-muted)]]="step.index > currentStep()"
                      >
                        @if (step.index < currentStep()) {
                          <i class="pi pi-check text-[11px]"></i>
                        } @else {
                          {{ step.index + 1 }}
                        }
                      </span>
                      <span class="text-xs font-semibold truncate">{{ step.title }}</span>
                    </button>
                  </li>
                }
              </ol>
            </nav>

            <!-- Step 1: Cycle & Course Selection -->
            @if (currentStep() === 0) {
              <section class="surface-card p-6 space-y-5 animate-card-enter">
                <h2 class="text-lg font-bold m-0">1. Admission Cycle & Program Selection</h2>

                @if (stepError()) {
                  <div class="p-3 rounded-xl border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
                    {{ stepError() }}
                  </div>
                }

                <div class="grid grid-cols-1 md:grid-cols-2 gap-4 items-end">
                  <div class="space-y-1.5">
                    <label for="app-cycle" class="block text-xs font-semibold">Admission Cycle *</label>
                    <p-select
                      inputId="app-cycle"
                      [options]="portal()!.openCycles"
                      optionLabel="title"
                      optionValue="id"
                      [(ngModel)]="form.admissionCycleId"
                      (ngModelChange)="onCycleSelected($event)"
                      styleClass="w-full"
                    />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-category" class="block text-xs font-semibold">Reservation Category *</label>
                    <p-select inputId="app-category" [options]="categories" [(ngModel)]="form.category" styleClass="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-course" class="block text-xs font-semibold">Preferred Course *</label>
                    <p-select
                      inputId="app-course"
                      [options]="portal()!.courses"
                      optionLabel="name"
                      optionValue="courseId"
                      [(ngModel)]="form.preferredCourseId"
                      (ngModelChange)="onCourseSelected($event)"
                      styleClass="w-full"
                    />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-branch" class="block text-xs font-semibold">Preferred Branch / Specialization</label>
                    <p-select
                      inputId="app-branch"
                      [options]="selectedCourseBranches()"
                      optionLabel="name"
                      optionValue="branchId"
                      [(ngModel)]="form.preferredBranchId"
                      [showClear]="true"
                      placeholder="Select branch (if applicable)"
                      styleClass="w-full"
                    />
                  </div>
                </div>

                @if (selectedCycle(); as cy) {
                  <div class="rounded-xl bg-[var(--surface-muted)] p-4 border border-[var(--border-subtle)] space-y-2 text-xs">
                    <div class="font-bold text-sm text-[var(--text-primary)]">{{ cy.title }}</div>
                    <p class="text-[var(--text-secondary)] m-0">{{ cy.announcementSummary }}</p>
                    <div class="flex flex-wrap gap-4 pt-1 text-[var(--text-muted)] font-medium">
                      <span>Window: {{ cy.startDate }} to {{ cy.endDate }}</span>
                      <span>Min Qualification: {{ cy.defaultMinimumPercentage }}%</span>
                      <span>Application Fee: {{ cy.currencyCode }} {{ cy.applicationFeeAmount }}</span>
                      <span>Admission Fee: {{ cy.currencyCode }} {{ cy.admissionFeeAmount }}</span>
                    </div>
                  </div>
                }

                <div class="flex justify-end">
                  <p-button label="Continue to Applicant Details" icon="pi pi-arrow-right" (onClick)="nextFromCycleSelection()" />
                </div>
              </section>
            }

            <!-- Step 2: Personal, Qualification & Dynamic Form Fields -->
            @if (currentStep() === 1) {
              <section class="surface-card p-6 space-y-5 animate-card-enter">
                <div class="flex flex-wrap items-center justify-between gap-2">
                  <h2 class="text-lg font-bold m-0">2. Applicant Details & Academic Background</h2>
                  <span class="text-xs text-[var(--text-muted)]">Fields marked * are required</span>
                </div>

                @if (stepError()) {
                  <div class="p-3.5 rounded-xl border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)] font-medium" role="alert">
                    <i class="pi pi-exclamation-triangle mr-1.5"></i>
                    {{ stepError() }}
                  </div>
                }

                <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4 items-end">
                  <div class="space-y-1.5">
                    <label for="app-first" class="block text-xs font-semibold">First Name *</label>
                    <input id="app-first" type="text" pInputText appAutoFocus [(ngModel)]="form.firstName" placeholder="e.g. Rohan" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-last" class="block text-xs font-semibold">Last Name *</label>
                    <input id="app-last" type="text" pInputText [(ngModel)]="form.lastName" placeholder="e.g. Mehta" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-email" class="block text-xs font-semibold">Email *</label>
                    <input id="app-email" type="email" pInputText [(ngModel)]="form.email" placeholder="applicant@example.com" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-phone" class="block text-xs font-semibold">Phone Number *</label>
                    <input id="app-phone" type="text" pInputText [(ngModel)]="form.phoneNumber" placeholder="+1-555-0142" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-dob" class="block text-xs font-semibold">Date of Birth *</label>
                    <input id="app-dob" type="date" pInputText [(ngModel)]="form.dateOfBirth" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-gender" class="block text-xs font-semibold">Gender *</label>
                    <p-select inputId="app-gender" [options]="genders" [(ngModel)]="form.gender" styleClass="w-full" />
                  </div>
                  <div class="space-y-1.5 sm:col-span-2 lg:col-span-2">
                    <label for="app-addr" class="block text-xs font-semibold">Street Address *</label>
                    <input id="app-addr" type="text" pInputText [(ngModel)]="form.address" placeholder="123 University Ave" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-city" class="block text-xs font-semibold">City *</label>
                    <input id="app-city" type="text" pInputText [(ngModel)]="form.city" placeholder="San Jose" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-state" class="block text-xs font-semibold">State / Province *</label>
                    <input id="app-state" type="text" pInputText [(ngModel)]="form.state" placeholder="California" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-country" class="block text-xs font-semibold">Country *</label>
                    <input id="app-country" type="text" pInputText [(ngModel)]="form.country" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-qual" class="block text-xs font-semibold">Previous Qualification *</label>
                    <input id="app-qual" type="text" pInputText [(ngModel)]="form.previousQualification" placeholder="High School / B.Sc" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-inst" class="block text-xs font-semibold">Previous Institution *</label>
                    <input id="app-inst" type="text" pInputText [(ngModel)]="form.previousInstitution" placeholder="St. Xavier High School" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-board" class="block text-xs font-semibold">Board Name</label>
                    <p-select
                      inputId="app-board"
                      [options]="boardOptions"
                      [(ngModel)]="form.previousBoard"
                      [editable]="true"
                      placeholder="Select or enter board"
                      styleClass="w-full"
                    />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-pct" class="block text-xs font-semibold">Score Percentage (%) *</label>
                    <p-inputNumber
                      inputId="app-pct"
                      [(ngModel)]="form.previousPercentage"
                      [min]="0"
                      [max]="100"
                      [maxFractionDigits]="2"
                      styleClass="w-full"
                      inputStyleClass="w-full"
                    />
                  </div>
                  <div class="space-y-1.5">
                    <label for="app-passyr" class="block text-xs font-semibold">Passing Year *</label>
                    <p-inputNumber
                      inputId="app-passyr"
                      [(ngModel)]="form.passingYear"
                      [useGrouping]="false"
                      [min]="1980"
                      [max]="2027"
                      styleClass="w-full"
                      inputStyleClass="w-full"
                    />
                  </div>
                </div>

                @if (selectedCycle()?.formConfig?.fields?.length) {
                  <div class="pt-4 border-t border-[var(--border-subtle)] space-y-3">
                    <h3 class="text-sm font-bold m-0">Additional Institutional Questions</h3>
                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 items-end">
                      @for (field of selectedCycle()!.formConfig!.fields; track field.key) {
                        <div class="space-y-1.5">
                          <label [for]="'dyn-' + field.key" class="block text-xs font-semibold">
                            {{ field.label }}{{ field.required ? ' *' : '' }}
                          </label>
                          @if (field.fieldType === 'select' && field.options?.length) {
                            <p-select
                              [inputId]="'dyn-' + field.key"
                              [options]="field.options!"
                              [(ngModel)]="customValues[field.key]"
                              [showClear]="!field.required"
                              [placeholder]="field.placeholder || 'Select'"
                              styleClass="w-full"
                            />
                          } @else if (field.fieldType === 'textarea') {
                            <textarea
                              [id]="'dyn-' + field.key"
                              pTextarea
                              rows="2"
                              [(ngModel)]="customValues[field.key]"
                              [placeholder]="field.placeholder || ''"
                              class="w-full"
                            ></textarea>
                          } @else {
                            <input
                              [id]="'dyn-' + field.key"
                              [type]="field.fieldType === 'number' ? 'number' : field.fieldType === 'date' ? 'date' : 'text'"
                              pInputText
                              [(ngModel)]="customValues[field.key]"
                              [placeholder]="field.placeholder || ''"
                              class="w-full"
                            />
                          }
                        </div>
                      }
                    </div>
                  </div>
                }

                <div class="flex justify-between pt-2">
                  <p-button label="Back" severity="secondary" [outlined]="true" (onClick)="stepError.set(null); currentStep.set(0)" />
                  <p-button label="Continue to Document Uploads" icon="pi pi-arrow-right" (onClick)="nextFromApplicantDetails()" />
                </div>
              </section>
            }

            <!-- Step 3: Documents & Preview -->
            @if (currentStep() === 2) {
              <section class="surface-card p-6 space-y-5 animate-card-enter">
                <h2 class="text-lg font-bold m-0">3. Document Uploads & Previews</h2>
                <p class="text-xs text-[var(--text-secondary)] m-0">
                  Attach PDF or image scans (max 5 MB per file). Attached files upload directly upon application submission.
                </p>

                <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                  @for (reqDoc of expectedDocs(); track reqDoc.code) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-subtle)] p-4 space-y-2">
                      <div class="flex items-center justify-between gap-2">
                        <div>
                          <span class="text-sm font-semibold">{{ reqDoc.name }}</span>
                          <div class="text-[11px] font-mono text-[var(--text-muted)]">{{ reqDoc.code }} · Accepted: {{ reqDoc.acceptedTypes || 'PDF,JPG,PNG' }}</div>
                        </div>
                        <app-status-badge [label]="reqDoc.required ? 'Required' : 'Optional'" [tone]="reqDoc.required ? 'warning' : 'neutral'" />
                      </div>
                      <label [for]="'doc-' + reqDoc.code" class="sr-only">Upload {{ reqDoc.name }}</label>
                      <input
                        [id]="'doc-' + reqDoc.code"
                        type="file"
                        [accept]="toAcceptAttr(reqDoc.acceptedTypes)"
                        (change)="stageFile($event, reqDoc.code, reqDoc.name, reqDoc.acceptedTypes)"
                        class="block w-full text-xs text-[var(--text-secondary)] file:mr-2 file:py-1.5 file:px-3 file:rounded-lg file:border-0 file:bg-[var(--surface-card)] file:text-[var(--text-primary)] cursor-pointer"
                      />
                      @if (getStagedDoc(reqDoc.code); as staged) {
                        <div class="flex items-center justify-between gap-2 text-xs font-medium text-[var(--status-success-text)]">
                          <span class="truncate">Ready: {{ staged.file.name }}</span>
                          <button
                            type="button"
                            (click)="removeStagedDoc(reqDoc.code)"
                            class="text-[11px] font-semibold text-[var(--status-danger-text)] bg-transparent border-0 cursor-pointer hover:underline shrink-0"
                          >
                            Remove
                          </button>
                        </div>
                        @if (staged.previewUrl) {
                          <img [src]="staged.previewUrl" [alt]="staged.name" class="max-h-28 rounded-lg border border-[var(--border-subtle)] mt-1" />
                        }
                      }
                    </div>
                  }
                </div>

                <div class="flex justify-between pt-2">
                  <p-button label="Back" severity="secondary" [outlined]="true" (onClick)="currentStep.set(1)" />
                  <p-button label="Review & Submit" icon="pi pi-arrow-right" (onClick)="submitError.set(null); currentStep.set(3)" />
                </div>
              </section>
            }

            <!-- Step 4: Final Review & Submit -->
            @if (currentStep() === 3) {
              <section class="surface-card p-6 space-y-5 animate-card-enter">
                <h2 class="text-lg font-bold m-0">4. Review & Submit Application</h2>

                @if (submitError(); as sErr) {
                  <div class="p-4 rounded-xl border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)] space-y-1.5" role="alert">
                    <div class="font-bold text-sm">{{ sErr.title || 'Submission Error' }}</div>
                    <div>{{ sErr.detail }}</div>
                    @if (submitValidationMessages().length > 0) {
                      <ul class="m-0 pl-4 space-y-0.5">
                        @for (msg of submitValidationMessages(); track msg) {
                          <li>{{ msg }}</li>
                        }
                      </ul>
                    }
                  </div>
                }

                <div class="grid grid-cols-1 md:grid-cols-2 gap-4 rounded-xl bg-[var(--surface-muted)] border border-[var(--border-subtle)] p-4 text-sm">
                  <div class="space-y-1">
                    <span class="text-xs uppercase font-semibold text-[var(--text-muted)] block">Applicant</span>
                    <strong>{{ form.firstName }} {{ form.lastName }}</strong>
                    <div class="text-xs text-[var(--text-secondary)]">{{ form.email }} · {{ form.phoneNumber }}</div>
                    <div class="text-xs text-[var(--text-secondary)]">{{ form.city }}, {{ form.state }}, {{ form.country }}</div>
                  </div>
                  <div class="space-y-1">
                    <span class="text-xs uppercase font-semibold text-[var(--text-muted)] block">Academic & Category</span>
                    <strong>{{ form.previousQualification }} — {{ form.previousInstitution }} ({{ form.previousPercentage }}%)</strong>
                    <div class="text-xs text-[var(--text-secondary)]">Category: {{ form.category }} · Staged Docs: {{ stagedDocs().length }}</div>
                  </div>
                </div>

                <div class="flex justify-between pt-2">
                  <p-button label="Back" severity="secondary" [outlined]="true" (onClick)="currentStep.set(2)" />
                  <p-button
                    label="Submit Admission Application"
                    icon="pi pi-check"
                    [loading]="submitting()"
                    (onClick)="submit()"
                  />
                </div>
              </section>
            }
          </div>
        }
      </main>
    </div>
  `
})
export class PublicAdmissionPortalPage implements OnInit {
  private readonly admissionsApi = inject(AdmissionsApiService);
  private readonly authApi = inject(AuthApiService, { optional: true });
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  protected readonly theme = inject(ThemeService);

  protected readonly loading = signal(true);
  protected readonly submitting = signal(false);
  protected readonly paying = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly stepError = signal<string | null>(null);
  protected readonly submitError = signal<ApiError | null>(null);
  protected readonly announcements = signal<PublicCollegeAnnouncement[]>([]);
  protected readonly portal = signal<PublicCollegePortal | null>(null);
  protected readonly submissionResult = signal<SubmitPublicApplicationResponse | null>(null);
  protected readonly appFeePaid = signal(false);
  protected readonly currentStep = signal(0);
  protected readonly stagedDocs = signal<PendingDocUpload[]>([]);
  protected readonly selectedCycleId = signal('');
  protected readonly selectedCourseId = signal('');

  protected readonly wizardSteps = [
    { index: 0, title: 'Cycle & Program' },
    { index: 1, title: 'Applicant Form' },
    { index: 2, title: 'Documents' },
    { index: 3, title: 'Review & Submit' }
  ];

  protected readonly categories: ReservationCategory[] = [
    ...(CATEGORY_DROPDOWN_OPTIONS as ReservationCategory[]),
    'Management',
    'NRI',
    'PWD'
  ];
  protected readonly genders = [...GENDER_DROPDOWN_OPTIONS];
  protected readonly boardOptions = [...BOARD_NAME_DROPDOWN_OPTIONS];
  protected readonly paymentMethods = ['Card', 'BankTransfer', 'UPI', 'OnlinePortal'];

  protected form = {
    admissionCycleId: '',
    preferredCourseId: '',
    preferredBranchId: null as string | null,
    category: 'General' as ReservationCategory,
    firstName: '',
    lastName: '',
    email: '',
    phoneNumber: '',
    dateOfBirth: '2006-05-15',
    gender: 'Male',
    address: '',
    city: '',
    state: '',
    country: 'India',
    previousQualification: 'High School Senior Secondary',
    previousInstitution: '',
    previousBoard: 'CBSE',
    previousPercentage: 85,
    passingYear: 2026
  };

  protected customValues: Record<string, string> = {};
  protected paymentForm = {
    method: 'Card',
    reference: `TXN-${Date.now().toString().slice(-8)}`
  };

  protected readonly selectedCycle = computed<PublicAdmissionCycle | null>(() => {
    const p = this.portal();
    if (!p) return null;
    const cycleId = this.selectedCycleId();
    return p.openCycles.find((c) => c.id === cycleId) ?? p.openCycles[0] ?? null;
  });

  protected readonly selectedCourseBranches = computed(() => {
    const p = this.portal();
    const courseId = this.selectedCourseId();
    if (!p || !courseId) return [];
    return p.courses.find((c) => c.courseId === courseId)?.branches ?? [];
  });

  protected readonly expectedDocs = computed(() => {
    const configured = this.selectedCycle()?.formConfig?.requiredDocuments ?? [];
    if (configured.length > 0) return configured;
    return STANDARD_DOCUMENT_CHECKLIST;
  });

  protected readonly submitValidationMessages = computed(() => {
    const errors = this.submitError()?.validationErrors;
    if (!errors) return [];
    return Object.entries(errors).flatMap(([field, msgs]) => msgs.map((m) => `${field}: ${m}`));
  });

  ngOnInit(): void {
    this.authApi?.ensureCsrfToken().pipe(catchError(() => of(undefined))).subscribe();
    this.route.paramMap.subscribe(() => {
      void this.initialize();
    });
  }

  async initialize(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    this.stepError.set(null);
    this.submitError.set(null);
    const slug = this.route.snapshot.paramMap.get('slug');
    try {
      if (slug) {
        const data = await firstValueFrom(this.admissionsApi.getPublicPortal(slug));
        this.portal.set(data);
        const firstCycleId = data.openCycles[0]?.id ?? '';
        const firstCourseId = data.courses[0]?.courseId ?? '';
        this.form.admissionCycleId = firstCycleId;
        this.form.preferredCourseId = firstCourseId;
        this.form.preferredBranchId = null;
        this.selectedCycleId.set(firstCycleId);
        this.selectedCourseId.set(firstCourseId);
      } else {
        this.portal.set(null);
        this.announcements.set(await firstValueFrom(this.admissionsApi.getPublicAnnouncements()));
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  openCollegePortal(slug: string): void {
    void this.router.navigate(['/admissions/portal', slug]);
  }

  onCycleSelected(cycleId: string): void {
    this.selectedCycleId.set(cycleId);
    this.customValues = {};
  }

  onCourseSelected(courseId: string): void {
    this.selectedCourseId.set(courseId);
    this.form.preferredBranchId = null;
  }

  nextFromCycleSelection(): void {
    this.stepError.set(null);
    if (!this.form.admissionCycleId || !this.form.preferredCourseId) {
      this.stepError.set('Please select an Admission Cycle and Preferred Course to continue.');
      return;
    }
    this.currentStep.set(1);
  }

  nextFromApplicantDetails(): void {
    this.stepError.set(null);
    const checks: { ok: boolean; msg: string; focusId: string }[] = [
      { ok: this.form.firstName.trim().length > 0, msg: 'First Name is required.', focusId: 'app-first' },
      { ok: this.form.lastName.trim().length > 0, msg: 'Last Name is required.', focusId: 'app-last' },
      { ok: /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(this.form.email.trim()), msg: 'A valid Email address is required.', focusId: 'app-email' },
      { ok: this.form.phoneNumber.trim().length >= 5, msg: 'Phone Number is required.', focusId: 'app-phone' },
      { ok: this.form.dateOfBirth.trim().length > 0, msg: 'Date of Birth is required.', focusId: 'app-dob' },
      { ok: this.form.address.trim().length > 0, msg: 'Street Address is required.', focusId: 'app-addr' },
      { ok: this.form.city.trim().length > 0, msg: 'City is required.', focusId: 'app-city' },
      { ok: this.form.state.trim().length > 0, msg: 'State / Province is required.', focusId: 'app-state' },
      { ok: this.form.country.trim().length > 0, msg: 'Country is required.', focusId: 'app-country' },
      { ok: this.form.previousQualification.trim().length > 0, msg: 'Previous Qualification is required.', focusId: 'app-qual' },
      { ok: this.form.previousInstitution.trim().length > 0, msg: 'Previous Institution is required.', focusId: 'app-inst' },
      {
        ok: this.form.previousPercentage >= 0 && this.form.previousPercentage <= 100,
        msg: 'Score Percentage must be between 0 and 100.',
        focusId: 'app-pct'
      }
    ];

    const dynFields = this.selectedCycle()?.formConfig?.fields ?? [];
    for (const df of dynFields) {
      if (df.required && !(this.customValues[df.key] ?? '').trim()) {
        checks.push({ ok: false, msg: `${df.label} is required.`, focusId: `dyn-${df.key}` });
      }
    }

    const firstFailed = checks.find((c) => !c.ok);
    if (firstFailed) {
      this.stepError.set(firstFailed.msg);
      this.notifications.warn('Complete Required Details', firstFailed.msg);
      if (typeof document !== 'undefined') {
        document.getElementById(firstFailed.focusId)?.focus();
      }
      return;
    }

    this.currentStep.set(2);
  }

  toAcceptAttr(acceptedTypes?: string | null): string {
    return normalizeAcceptedTypesToHtmlAccept(acceptedTypes);
  }

  stageFile(event: Event, code: string, name: string, acceptedTypes?: string | null): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    if (!isFilenameAllowedForAcceptedTypes(file.name, acceptedTypes)) {
      this.notifications.warn(
        'Unsupported File',
        `Allowed formats for ${name}: ${acceptedTypes || 'PDF,JPG,PNG'}.`
      );
      input.value = '';
      return;
    }
    if (file.size <= 0 || file.size > 5 * 1024 * 1024) {
      this.notifications.warn('File Too Large', 'Each uploaded document must be between 1 byte and 5 MB.');
      input.value = '';
      return;
    }

    const previewUrl = file.type.startsWith('image/') || /\.(png|jpe?g|webp)$/i.test(file.name)
      ? URL.createObjectURL(file)
      : null;
    const next = this.stagedDocs().filter((d) => d.code !== code);
    next.push({ code, name, file, previewUrl });
    this.stagedDocs.set(next);
  }

  removeStagedDoc(code: string): void {
    const target = this.stagedDocs().find((d) => d.code === code);
    if (target?.previewUrl) {
      URL.revokeObjectURL(target.previewUrl);
    }
    this.stagedDocs.set(this.stagedDocs().filter((d) => d.code !== code));
  }

  getStagedDoc(code: string): PendingDocUpload | undefined {
    return this.stagedDocs().find((d) => d.code === code);
  }

  async submit(): Promise<void> {
    const p = this.portal();
    if (!p) return;

    this.submitting.set(true);
    this.submitError.set(null);
    try {
      if (this.authApi) {
        await firstValueFrom(this.authApi.ensureCsrfToken().pipe(catchError(() => of(undefined))));
      }

      const response = await firstValueFrom(
        this.admissionsApi.submitPublicApplication(p.slug, {
          ...this.form,
          firstName: this.form.firstName.trim(),
          lastName: this.form.lastName.trim(),
          email: this.form.email.trim(),
          phoneNumber: this.form.phoneNumber.trim(),
          address: this.form.address.trim(),
          city: this.form.city.trim(),
          state: this.form.state.trim(),
          country: this.form.country.trim(),
          previousQualification: this.form.previousQualification.trim(),
          previousInstitution: this.form.previousInstitution.trim(),
          previousBoard: this.form.previousBoard?.trim() || null,
          customFormValues: this.customValues,
          submitImmediately: true
        })
      );

      this.submissionResult.set(response);

      const failedUploads: string[] = [];
      for (const doc of this.stagedDocs()) {
        try {
          await firstValueFrom(
            this.admissionsApi.uploadPublicDocument(
              response.applicationId,
              response.trackingAccessCode,
              doc.code,
              doc.name,
              doc.file
            )
          );
        } catch {
          failedUploads.push(doc.name);
        }
      }

      if (failedUploads.length > 0) {
        this.notifications.warn(
          'Application Submitted — Upload Warning',
          `Application ${response.applicationNumber} was submitted, but ${failedUploads.join(', ')} could not upload. You can re-upload them on the Application Tracker.`
        );
      } else {
        this.notifications.success('Application submitted!', `Number: ${response.applicationNumber}`);
      }
    } catch (err) {
      const apiErr = parseApiError(err);
      this.submitError.set(apiErr);
      this.notifications.error('Submission failed', apiErr.detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async payApplicationFee(): Promise<void> {
    const res = this.submissionResult();
    if (!res) return;
    this.paying.set(true);
    try {
      if (this.authApi) {
        await firstValueFrom(this.authApi.ensureCsrfToken().pipe(catchError(() => of(undefined))));
      }
      await firstValueFrom(
        this.admissionsApi.recordPublicPayment({
          applicationNumber: res.applicationNumber,
          trackingAccessCode: res.trackingAccessCode,
          purpose: 'ApplicationFee',
          paymentMethod: this.paymentForm.method,
          transactionReference: this.paymentForm.reference
        })
      );
      this.appFeePaid.set(true);
      this.notifications.success('Application fee payment confirmed');
    } catch (err) {
      this.notifications.error('Payment failed', parseApiError(err).detail);
    } finally {
      this.paying.set(false);
    }
  }

  resetPortal(): void {
    this.submissionResult.set(null);
    this.appFeePaid.set(false);
    this.currentStep.set(0);
    this.stepError.set(null);
    this.submitError.set(null);
    void this.router.navigate(['/admissions/portal']);
  }

  goToTracker(res: SubmitPublicApplicationResponse): void {
    void this.router.navigate(['/admissions/track'], {
      queryParams: { app: res.applicationNumber, code: res.trackingAccessCode }
    });
  }
}
