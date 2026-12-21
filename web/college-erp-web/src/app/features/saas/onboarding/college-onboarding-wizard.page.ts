import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { parseApiError } from '@core/http/problem-details.util';
import { TenantContextService } from '@core/services/tenant-context.service';
import { SaasApiService } from '@core/saas/saas-api.service';
import {
  AcademicSystemType,
  BillingCycle,
  GradingScaleType,
  SubscriptionPlan
} from '@core/saas/saas.models';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { InrCurrencyPipe } from '@shared/pipes/inr-currency.pipe';

@Component({
  selector: 'app-college-onboarding-wizard-page',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    CheckboxModule,
    InputNumberModule,
    InputTextModule,
    SelectModule,
    PageHeaderComponent,
    FormFieldComponent,
    InrCurrencyPipe
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter max-w-4xl mx-auto">
      <app-page-header
        [eyebrow]="isPublicMode() ? 'Self-Service College Registration' : 'Platform Onboarding Wizard'"
        [title]="isPublicMode() ? 'Register Your College on CollegeERP' : 'Onboard New College Tenant'"
        [subtitle]="isPublicMode()
          ? 'Submit your institution details and choose a SaaS plan. Our platform team will verify and activate your workspace.'
          : 'Provision a dedicated multi-tenant workspace, subscription tier, branding defaults, academic rules, and primary College Owner.'"
      >
        @if (!isPublicMode()) {
          <p-button label="Back to Directory" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" size="small" routerLink="/saas/colleges" />
        } @else {
          <p-button label="Sign In Instead" icon="pi pi-sign-in" severity="secondary" [outlined]="true" size="small" routerLink="/auth/login" />
        }
      </app-page-header>

      <!-- Stepper Header -->
      <nav aria-label="Onboarding steps" class="surface-card p-4">
        <ol class="list-none m-0 p-0 grid grid-cols-2 sm:grid-cols-5 gap-2">
          @for (s of steps; track s.num) {
            <li>
              <button
                type="button"
                (click)="goToStep(s.num)"
                class="w-full text-left px-3 py-2 rounded-lg border transition-colors cursor-pointer"
                [class.border-[var(--text-brand)]]="step() === s.num"
                [class.bg-[var(--surface-active)]]="step() === s.num"
                [class.border-[var(--border-subtle)]]="step() !== s.num"
                [class.bg-transparent]="step() !== s.num"
              >
                <div class="text-[10px] font-semibold uppercase tracking-wider text-[var(--text-muted)]">
                  Step {{ s.num }}
                </div>
                <div class="text-xs font-semibold text-[var(--text-primary)] truncate">{{ s.label }}</div>
              </button>
            </li>
          }
        </ol>
      </nav>

      @if (completedCollegeId(); as createdId) {
        <section class="surface-card p-8 text-center space-y-4">
          <span class="w-12 h-12 rounded-full inline-flex items-center justify-center bg-[var(--status-success-bg)] text-[var(--status-success-text)]">
            <i class="pi pi-check text-lg"></i>
          </span>
          <h2 class="text-xl font-semibold text-[var(--text-primary)] m-0">
            {{ isPublicMode() ? 'Registration Submitted!' : 'College Provisioned Successfully!' }}
          </h2>
          <p class="text-sm text-[var(--text-secondary)] max-w-lg mx-auto m-0">
            @if (isPublicMode()) {
              Your institution application is now in the Pending Approval queue. Once approved by a Platform Administrator, your team can sign in.
            } @else {
              The tenant workspace, main campus, subscription record, and branding defaults have been created.
            }
          </p>
          <div class="flex justify-center gap-3 pt-2">
            @if (!isPublicMode()) {
              <p-button label="Open College Workspace" icon="pi pi-building" (onClick)="openCreated(createdId)" />
            }
            <p-button label="Return to Login" severity="secondary" [outlined]="true" routerLink="/auth/login" />
          </div>
        </section>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" class="surface-card p-6 space-y-5">
          @if (step() === 1) {
            <div class="space-y-4">
              <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">1. Institution Identity</h2>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <app-form-field label="College Name" fieldId="obName" [required]="true" [control]="form.controls.name">
                  <input id="obName" type="text" pInputText formControlName="name" class="w-full" placeholder="e.g. St. Xavier Institute of Technology" />
                </app-form-field>
                <app-form-field label="Short Name" fieldId="obShort" [control]="form.controls.shortName">
                  <input id="obShort" type="text" pInputText formControlName="shortName" class="w-full" placeholder="e.g. SXIT" />
                </app-form-field>
                <app-form-field label="Unique Code" fieldId="obCode" [required]="true" [control]="form.controls.code" hint="Uppercase alphanumeric, e.g. SXIT26">
                  <input id="obCode" type="text" pInputText formControlName="code" class="w-full uppercase font-mono-code" placeholder="SXIT26" />
                </app-form-field>
                <app-form-field label="Tenant URL Slug" fieldId="obSlug" [required]="true" [control]="form.controls.slug" hint="Lowercase URL-safe slug">
                  <input id="obSlug" type="text" pInputText formControlName="slug" class="w-full font-mono-code" placeholder="st-xavier-tech" />
                </app-form-field>
              </div>
            </div>
          }

          @if (step() === 2) {
            <div class="space-y-4">
              <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">2. Primary Contact & Location</h2>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <app-form-field label="Primary Contact Name" fieldId="obContact" [required]="true" [control]="form.controls.primaryContactName">
                  <input id="obContact" type="text" pInputText formControlName="primaryContactName" class="w-full" />
                </app-form-field>
                <app-form-field label="Official Email" fieldId="obEmail" [required]="true" [control]="form.controls.primaryEmail">
                  <input id="obEmail" type="email" pInputText formControlName="primaryEmail" class="w-full" />
                </app-form-field>
                <app-form-field label="Phone Number" fieldId="obPhone" [control]="form.controls.phoneNumber">
                  <input id="obPhone" type="text" pInputText formControlName="phoneNumber" class="w-full" />
                </app-form-field>
                <app-form-field label="City" fieldId="obCity" [control]="form.controls.city">
                  <input id="obCity" type="text" pInputText formControlName="city" class="w-full" />
                </app-form-field>
                <app-form-field label="State / Province" fieldId="obState" [control]="form.controls.state">
                  <input id="obState" type="text" pInputText formControlName="state" class="w-full" />
                </app-form-field>
                <app-form-field label="Country" fieldId="obCountry" [control]="form.controls.country">
                  <input id="obCountry" type="text" pInputText formControlName="country" class="w-full" />
                </app-form-field>
              </div>
            </div>
          }

          @if (step() === 3) {
            <div class="space-y-4">
              <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">3. Branding & Theme Defaults</h2>
              <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
                <app-form-field label="Primary Color" fieldId="obPrimaryColor" [control]="form.controls.primaryColor">
                  <input id="obPrimaryColor" type="color" formControlName="primaryColor" class="w-full h-10 rounded cursor-pointer border border-[var(--border-subtle)] bg-transparent p-1" />
                </app-form-field>
                <app-form-field label="Secondary Color" fieldId="obSecondaryColor" [control]="form.controls.secondaryColor">
                  <input id="obSecondaryColor" type="color" formControlName="secondaryColor" class="w-full h-10 rounded cursor-pointer border border-[var(--border-subtle)] bg-transparent p-1" />
                </app-form-field>
                <app-form-field label="Theme Preference" fieldId="obTheme" [control]="form.controls.themeMode">
                  <p-select inputId="obTheme" formControlName="themeMode" [options]="themeOptions" optionLabel="label" optionValue="value" styleClass="w-full" />
                </app-form-field>
              </div>

              <div class="rounded-xl p-4 border border-[var(--border-subtle)] flex items-center justify-between gap-4" [style.border-left]="'4px solid ' + form.controls.primaryColor.value">
                <div class="flex items-center gap-3">
                  <span class="w-10 h-10 rounded-lg flex items-center justify-center text-white font-semibold" [style.background]="form.controls.primaryColor.value">
                    {{ (form.controls.code.value || 'CE').slice(0, 2) }}
                  </span>
                  <div>
                    <div class="text-sm font-semibold text-[var(--text-primary)]">{{ form.controls.name.value || 'Your Institution' }}</div>
                    <div class="text-xs text-[var(--text-muted)] font-mono-code">{{ form.controls.slug.value || 'college-slug' }}.collegeerp.app</div>
                  </div>
                </div>
                <span class="text-xs font-medium px-2.5 py-1 rounded-full text-white" [style.background]="form.controls.secondaryColor.value">
                  Live Theme Preview
                </span>
              </div>
            </div>
          }

          @if (step() === 4) {
            <div class="space-y-4">
              <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">4. Academic Configuration</h2>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <app-form-field label="Current Academic Year" fieldId="obAcadYear" [control]="form.controls.currentAcademicYear">
                  <input id="obAcadYear" type="text" pInputText formControlName="currentAcademicYear" class="w-full" />
                </app-form-field>
                <app-form-field label="Academic Calendar" fieldId="obAcadSys" [control]="form.controls.academicSystem">
                  <p-select inputId="obAcadSys" formControlName="academicSystem" [options]="academicSystems" styleClass="w-full" />
                </app-form-field>
                <app-form-field label="Grading Scale" fieldId="obGrading" [control]="form.controls.gradingScale">
                  <p-select inputId="obGrading" formControlName="gradingScale" [options]="gradingScales" styleClass="w-full" />
                </app-form-field>
                <app-form-field label="Minimum Attendance %" fieldId="obAttend" [control]="form.controls.minimumAttendancePercentage">
                  <p-inputnumber inputId="obAttend" formControlName="minimumAttendancePercentage" [min]="0" [max]="100" styleClass="w-full" />
                </app-form-field>
              </div>
            </div>
          }

          @if (step() === 5) {
            <div class="space-y-4">
              <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">5. Subscription Plan & Launch</h2>

              <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
                @for (plan of plans(); track plan.id) {
                  <button
                    type="button"
                    (click)="selectPlan(plan.id)"
                    class="text-left p-4 rounded-xl border transition-all cursor-pointer"
                    [class.border-[var(--text-brand)]]="form.controls.subscriptionPlanId.value === plan.id"
                    [class.bg-[var(--surface-active)]]="form.controls.subscriptionPlanId.value === plan.id"
                    [class.border-[var(--border-subtle)]]="form.controls.subscriptionPlanId.value !== plan.id"
                    [class.bg-transparent]="form.controls.subscriptionPlanId.value !== plan.id"
                  >
                    <div class="text-sm font-semibold text-[var(--text-primary)]">{{ plan.name }}</div>
                    <div class="text-lg font-bold text-[var(--text-brand)] mt-1">
                      {{ plan.monthlyPrice | inr:plan.currencyCode:0 }}<span class="text-xs font-normal text-[var(--text-muted)]">/mo</span>
                    </div>
                    <div class="text-[11px] text-[var(--text-secondary)] mt-2">
                      Up to {{ plan.maxCampuses }} campuses · {{ plan.maxUsers }} users
                    </div>
                  </button>
                }
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 pt-2">
                <app-form-field label="Billing Cycle" fieldId="obCycle" [control]="form.controls.billingCycle">
                  <p-select inputId="obCycle" formControlName="billingCycle" [options]="billingCycles" styleClass="w-full" />
                </app-form-field>

                @if (!isPublicMode()) {
                  <div class="flex flex-col justify-center gap-2 pt-4">
                    <div class="flex items-center gap-2 text-xs text-[var(--text-primary)]">
                      <p-checkbox inputId="obTrial" formControlName="startTrial" [binary]="true" />
                      <label for="obTrial" class="cursor-pointer">Start with plan trial period</label>
                    </div>
                    <div class="flex items-center gap-2 text-xs text-[var(--text-primary)]">
                      <p-checkbox inputId="obActivate" formControlName="activateImmediately" [binary]="true" />
                      <label for="obActivate" class="cursor-pointer">Activate college tenant immediately</label>
                    </div>
                  </div>
                }
              </div>

              @if (!isPublicMode()) {
                <div class="pt-3 border-t border-[var(--border-subtle)] space-y-3">
                  <h3 class="text-xs font-semibold uppercase tracking-wider text-[var(--text-muted)] m-0">
                    Optional Primary College Owner Invitation
                  </h3>
                  <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
                    <app-form-field label="Owner First Name" fieldId="obOwnerFirst" [control]="form.controls.assignOwnerFirstName">
                      <input id="obOwnerFirst" type="text" pInputText formControlName="assignOwnerFirstName" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Owner Last Name" fieldId="obOwnerLast" [control]="form.controls.assignOwnerLastName">
                      <input id="obOwnerLast" type="text" pInputText formControlName="assignOwnerLastName" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Owner Email" fieldId="obOwnerEmail" [control]="form.controls.assignOwnerEmail">
                      <input id="obOwnerEmail" type="email" pInputText formControlName="assignOwnerEmail" class="w-full" />
                    </app-form-field>
                  </div>
                </div>
              }
            </div>
          }

          <div class="flex items-center justify-between pt-4 border-t border-[var(--border-subtle)]">
            <p-button
              type="button"
              label="Previous"
              severity="secondary"
              [outlined]="true"
              size="small"
              [disabled]="step() === 1"
              (onClick)="goToStep(step() - 1)"
            />

            @if (step() < 5) {
              <p-button type="button" label="Continue" icon="pi pi-arrow-right" iconPos="right" size="small" (onClick)="goToStep(step() + 1)" />
            } @else {
              <p-button
                type="submit"
                [label]="isPublicMode() ? 'Submit Registration' : 'Provision College'"
                icon="pi pi-check"
                size="small"
                [loading]="submitting()"
              />
            }
          </div>
        </form>
      }
    </div>
  `
})
export class CollegeOnboardingWizardPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly saasApi = inject(SaasApiService);
  private readonly tenantContext = inject(TenantContextService);
  private readonly messages = inject(MessageService);

  protected readonly steps = [
    { num: 1, label: 'Identity' },
    { num: 2, label: 'Contact' },
    { num: 3, label: 'Branding' },
    { num: 4, label: 'Academics' },
    { num: 5, label: 'Subscription' }
  ];

  protected readonly themeOptions = [
    { label: 'System Adaptive', value: 'system' },
    { label: 'Light Default', value: 'light' },
    { label: 'Dark Default', value: 'dark' }
  ];

  protected readonly billingCycles: BillingCycle[] = ['Monthly', 'Quarterly', 'Annual'];
  protected readonly academicSystems: AcademicSystemType[] = ['Semester', 'Trimester', 'Annual', 'Quarter'];
  protected readonly gradingScales: GradingScaleType[] = ['Cgpa10', 'Gpa4', 'Percentage', 'LetterGrade'];

  protected readonly isPublicMode = computed(() => Boolean(this.route.snapshot.data['publicRegistration']));
  protected readonly step = signal(1);
  protected readonly plans = signal<SubscriptionPlan[]>([]);
  protected readonly submitting = signal(false);
  protected readonly completedCollegeId = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(3)]],
    shortName: [''],
    code: ['', [Validators.required, Validators.pattern(/^[A-Za-z0-9_-]{2,24}$/)]],
    slug: ['', [Validators.required, Validators.pattern(/^[a-z0-9]+(?:-[a-z0-9]+)*$/)]],
    primaryContactName: ['', [Validators.required]],
    primaryEmail: ['', [Validators.required, Validators.email]],
    phoneNumber: [''],
    city: [''],
    state: [''],
    country: ['India'],
    primaryColor: ['#0f766e'],
    secondaryColor: ['#0f2942'],
    themeMode: ['system'],
    currentAcademicYear: ['2026-2027'],
    academicSystem: ['Semester' as AcademicSystemType],
    gradingScale: ['Cgpa10' as GradingScaleType],
    minimumAttendancePercentage: [75],
    subscriptionPlanId: [''],
    billingCycle: ['Monthly' as BillingCycle],
    startTrial: [true],
    activateImmediately: [true],
    assignOwnerFirstName: [''],
    assignOwnerLastName: [''],
    assignOwnerEmail: ['']
  });

  ngOnInit(): void {
    const obs = this.isPublicMode() ? this.saasApi.getPublicPlans() : this.saasApi.getPlans();
    obs.subscribe({
      next: (plans) => {
        this.plans.set(plans);
        if (plans.length > 0 && !this.form.controls.subscriptionPlanId.value) {
          this.form.controls.subscriptionPlanId.setValue(plans[0].id);
        }
      }
    });
  }

  goToStep(target: number): void {
    this.step.set(Math.min(5, Math.max(1, target)));
  }

  selectPlan(planId: string): void {
    this.form.controls.subscriptionPlanId.setValue(planId);
  }

  openCreated(id: string): void {
    void this.router.navigate(['/saas/colleges', id]);
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.messages.add({ severity: 'warn', summary: 'Incomplete Fields', detail: 'Please verify required institution and contact details.' });
      return;
    }

    const v = this.form.getRawValue();
    this.submitting.set(true);

    if (this.isPublicMode()) {
      this.saasApi
        .registerCollege({
          code: v.code,
          slug: v.slug,
          name: v.name,
          shortName: v.shortName || null,
          primaryContactName: v.primaryContactName,
          primaryEmail: v.primaryEmail,
          phoneNumber: v.phoneNumber || null,
          city: v.city || null,
          state: v.state || null,
          country: v.country || null,
          subscriptionPlanId: v.subscriptionPlanId || null,
          billingCycle: v.billingCycle
        })
        .subscribe({
          next: (created) => {
            this.submitting.set(false);
            this.completedCollegeId.set(created.id);
          },
          error: (err) => {
            this.submitting.set(false);
            this.messages.add({ severity: 'error', summary: 'Registration Failed', detail: parseApiError(err).detail });
          }
        });
      return;
    }

    this.saasApi
      .createCollege({
        code: v.code,
        slug: v.slug,
        name: v.name,
        shortName: v.shortName || null,
        primaryContactName: v.primaryContactName,
        primaryEmail: v.primaryEmail,
        phoneNumber: v.phoneNumber || null,
        city: v.city || null,
        state: v.state || null,
        country: v.country || null,
        subscriptionPlanId: v.subscriptionPlanId,
        billingCycle: v.billingCycle,
        startTrial: v.startTrial,
        activateImmediately: v.activateImmediately,
        assignOwnerFirstName: v.assignOwnerFirstName || null,
        assignOwnerLastName: v.assignOwnerLastName || null,
        assignOwnerEmail: v.assignOwnerEmail || null
      })
      .subscribe({
        next: (created) => {
          this.submitting.set(false);
          this.completedCollegeId.set(created.id);
          void this.tenantContext.loadCollegesForPlatformAdmin(true);
          this.messages.add({ severity: 'success', summary: 'College Provisioned', detail: `${created.name} created.` });
        },
        error: (err) => {
          this.submitting.set(false);
          this.messages.add({ severity: 'error', summary: 'Provisioning Failed', detail: parseApiError(err).detail });
        }
      });
  }
}
