import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { TenantContextService } from '@core/services/tenant-context.service';
import { SaasApiService } from '@core/saas/saas-api.service';
import { SAAS_FEATURES, SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import {
  AcademicSystemType,
  BillingCycle,
  Campus,
  CollegeDetail,
  CollegeSetting,
  CollegeStatus,
  GradingScaleType,
  SaasAuditLog,
  SaasFeatureDefinition,
  SubscriptionPlan,
  TenantDataExport
} from '@core/saas/saas.models';
import { DataTableColumn, DataTableComponent, DataTableQueryChange } from '@shared/ui/data-table/data-table.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { UsageMeterComponent } from '@shared/ui/charts/usage-meter.component';
import { InrCurrencyPipe } from '@shared/pipes/inr-currency.pipe';

@Component({
  selector: 'app-college-detail-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
    DatePipe,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputNumberModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    PageHeaderComponent,
    FormFieldComponent,
    StatusBadgeComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    DataTableComponent,
    UsageMeterComponent,
    InrCurrencyPipe
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      @if (noCollegeYet()) {
        <app-empty-state
          title="No College Workspace Available Yet"
          description="Your platform currently has zero colleges onboarded. Create your first institution to configure campuses, branding, subscriptions, and academic calendars."
          icon="pi pi-building"
          actionLabel="Onboard First College"
          actionIcon="pi pi-plus-circle"
          (action)="goToOnboarding()"
        />
      } @else if (error()) {
        <app-error-state
          title="Unable to load college workspace"
          [detail]="error()!.detail"
          [correlationId]="error()!.correlationId"
          (retry)="load()"
        />
      } @else if (college(); as col) {
        <app-page-header
          [eyebrow]="'Tenant Workspace · ' + col.code"
          [title]="col.name"
          [subtitle]="'Slug: ' + col.slug + ' · Primary Contact: ' + col.primaryEmail"
        >
          <app-status-badge [label]="col.status" [tone]="statusTone(col.status)" />
          @if (!isSelfWorkspace()) {
            <p-button label="Directory" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" size="small" routerLink="/saas/colleges" />
          }
          @if (canApprove() && col.status === 'PendingApproval') {
            <p-button label="Approve & Activate" icon="pi pi-check" size="small" (onClick)="approve()" />
          }
          @if (canManageStatus() && col.status === 'Active') {
            <p-button label="Suspend" icon="pi pi-ban" severity="danger" [outlined]="true" size="small" (onClick)="openSuspendDialog()" />
          }
          @if (canManageStatus() && (col.status === 'Suspended' || col.status === 'Inactive')) {
            <p-button label="Resume / Activate" icon="pi pi-play" size="small" (onClick)="resumeOrActivate()" />
          }
        </app-page-header>

        <p-tabs value="0">
          <p-tablist>
            <p-tab value="0">Overview & Usage</p-tab>
            <p-tab value="1">Profile & Contact</p-tab>
            <p-tab value="2">Campuses ({{ col.campuses.length }})</p-tab>
            @if (!isSelfWorkspace() || col.effectiveFeatures[features.CUSTOM_BRANDING]) {
              <p-tab value="3">Branding & Logo</p-tab>
            }
            <p-tab value="4">Academic Config</p-tab>
            <p-tab value="5">Subscription & Features</p-tab>
            <p-tab value="6">Settings ({{ settings().length }})</p-tab>
            <p-tab value="7">Audits & Export</p-tab>
          </p-tablist>

          <p-tabpanels>
            <!-- Tab 0: Overview & Admin Assignment -->
            <p-tabpanel value="0">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-3 gap-5">
                <section class="surface-card p-5 space-y-4 lg:col-span-2">
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Resource Quotas & Real-Time Usage</h2>
                  <div class="space-y-4">
                    <app-usage-meter label="Active Campuses" [used]="col.usage.campusesUsed" [limit]="col.usage.maxCampuses" />
                    <app-usage-meter label="Provisioned Active Users" [used]="col.usage.usersUsed" [limit]="col.usage.maxUsers" />
                    <app-usage-meter label="Tenant File Storage" [used]="col.usage.storageUsedMb" [limit]="col.usage.maxStorageMb" unit="MB" />
                  </div>
                  <div class="grid grid-cols-2 sm:grid-cols-4 gap-3 pt-2 border-t border-[var(--border-subtle)] text-xs">
                    <div>
                      <div class="text-[var(--text-muted)]">Onboarding Step</div>
                      <div class="font-semibold text-[var(--text-primary)] mt-0.5">{{ col.onboardingStep }} / 5</div>
                    </div>
                    <div>
                      <div class="text-[var(--text-muted)]">Student Ceiling</div>
                      <div class="font-semibold text-[var(--text-primary)] mt-0.5">{{ col.usage.maxStudents }}</div>
                    </div>
                    <div>
                      <div class="text-[var(--text-muted)]">Faculty Ceiling</div>
                      <div class="font-semibold text-[var(--text-primary)] mt-0.5">{{ col.usage.maxFaculty }}</div>
                    </div>
                    <div>
                      <div class="text-[var(--text-muted)]">Academic Year</div>
                      <div class="font-semibold text-[var(--text-primary)] mt-0.5">{{ col.currentAcademicYear }}</div>
                    </div>
                  </div>
                </section>

                <section class="surface-card p-5 space-y-4">
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Assign College Admin / Owner</h2>
                  <p class="text-xs text-[var(--text-secondary)] m-0">
                    Provision or invite a dedicated administrator scoped exclusively to {{ col.name }}.
                  </p>
                  @if (canAssignAdmin()) {
                    <form [formGroup]="assignAdminForm" (ngSubmit)="assignAdmin()" class="space-y-3">
                      <app-form-field label="Email" fieldId="adEmail" [required]="true" [control]="assignAdminForm.controls.email">
                        <input id="adEmail" type="email" pInputText formControlName="email" class="w-full" />
                      </app-form-field>
                      <div class="grid grid-cols-2 gap-2">
                        <app-form-field label="First Name" fieldId="adFirst" [required]="true" [control]="assignAdminForm.controls.firstName">
                          <input id="adFirst" type="text" pInputText formControlName="firstName" class="w-full" />
                        </app-form-field>
                        <app-form-field label="Last Name" fieldId="adLast" [required]="true" [control]="assignAdminForm.controls.lastName">
                          <input id="adLast" type="text" pInputText formControlName="lastName" class="w-full" />
                        </app-form-field>
                      </div>
                      <div class="flex items-center gap-2 text-xs text-[var(--text-primary)]">
                        <p-checkbox inputId="adOwner" formControlName="assignAsOwner" [binary]="true" />
                        <label for="adOwner" class="cursor-pointer">Grant College Owner role</label>
                      </div>
                      <p-button type="submit" label="Assign / Invite Admin" icon="pi pi-user-plus" size="small" styleClass="w-full" [loading]="saving()" />
                    </form>
                  } @else {
                    <p class="text-xs text-[var(--text-muted)] m-0">Requires platform admin assignment permission.</p>
                  }
                </section>
              </div>
            </p-tabpanel>

            <!-- Tab 1: Profile & Contact -->
            <p-tabpanel value="1">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-2 gap-5">
                <form [formGroup]="profileForm" (ngSubmit)="saveProfile()" class="surface-card p-5 space-y-4">
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Institution Profile</h2>
                  <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <app-form-field label="College Name" fieldId="cpName" [required]="true" [control]="profileForm.controls.name">
                      <input id="cpName" type="text" pInputText formControlName="name" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Short Name" fieldId="cpShort" [control]="profileForm.controls.shortName">
                      <input id="cpShort" type="text" pInputText formControlName="shortName" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Affiliation Number" fieldId="cpAffil" [control]="profileForm.controls.affiliationNumber">
                      <input id="cpAffil" type="text" pInputText formControlName="affiliationNumber" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Accreditation Grade" fieldId="cpAccr" [control]="profileForm.controls.accreditationGrade">
                      <input id="cpAccr" type="text" pInputText formControlName="accreditationGrade" class="w-full" placeholder="NAAC A++" />
                    </app-form-field>
                    <app-form-field label="Established Year" fieldId="cpYear" [control]="profileForm.controls.establishedYear">
                      <p-inputnumber inputId="cpYear" formControlName="establishedYear" [useGrouping]="false" styleClass="w-full" />
                    </app-form-field>
                    <app-form-field label="Website URL" fieldId="cpWeb" [control]="profileForm.controls.websiteUrl">
                      <input id="cpWeb" type="url" pInputText formControlName="websiteUrl" class="w-full" />
                    </app-form-field>
                  </div>
                  @if (canEditProfile()) {
                    <div class="flex justify-end">
                      <p-button type="submit" label="Save Profile" icon="pi pi-check" size="small" [loading]="saving()" />
                    </div>
                  }
                </form>

                <form [formGroup]="contactForm" (ngSubmit)="saveContact()" class="surface-card p-5 space-y-4">
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Contact & Address</h2>
                  <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <app-form-field label="Primary Contact Name" fieldId="ccContact" [required]="true" [control]="contactForm.controls.primaryContactName">
                      <input id="ccContact" type="text" pInputText formControlName="primaryContactName" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Primary Email" fieldId="ccEmail" [required]="true" [control]="contactForm.controls.primaryEmail">
                      <input id="ccEmail" type="email" pInputText formControlName="primaryEmail" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Support Email" fieldId="ccSupport" [control]="contactForm.controls.supportEmail">
                      <input id="ccSupport" type="email" pInputText formControlName="supportEmail" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Phone" fieldId="ccPhone" [control]="contactForm.controls.phoneNumber">
                      <input id="ccPhone" type="text" pInputText formControlName="phoneNumber" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Address Line 1" fieldId="ccAddr1" [control]="contactForm.controls.addressLine1">
                      <input id="ccAddr1" type="text" pInputText formControlName="addressLine1" class="w-full" />
                    </app-form-field>
                    <app-form-field label="City" fieldId="ccCity" [control]="contactForm.controls.city">
                      <input id="ccCity" type="text" pInputText formControlName="city" class="w-full" />
                    </app-form-field>
                    <app-form-field label="State" fieldId="ccState" [control]="contactForm.controls.state">
                      <input id="ccState" type="text" pInputText formControlName="state" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Country" fieldId="ccCountry" [control]="contactForm.controls.country">
                      <input id="ccCountry" type="text" pInputText formControlName="country" class="w-full" />
                    </app-form-field>
                  </div>
                  @if (canEditProfile()) {
                    <div class="flex justify-end">
                      <p-button type="submit" label="Save Contact" icon="pi pi-check" size="small" [loading]="saving()" />
                    </div>
                  }
                </form>
              </div>
            </p-tabpanel>

            <!-- Tab 2: Multi-Campus Management -->
            <p-tabpanel value="2">
              <div class="pt-4 space-y-4">
                <div class="flex items-center justify-between">
                  <div>
                    <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Institution Campuses</h2>
                    <p class="text-xs text-[var(--text-secondary)] m-0">Enforces multi_campus feature flag and MaxCampuses plan limit.</p>
                  </div>
                  @if (canEditProfile() && (col.campuses.length === 0 || col.effectiveFeatures[features.MULTI_CAMPUS])) {
                    <p-button label="Add Campus" icon="pi pi-plus" size="small" (onClick)="openCampusDialog()" />
                  } @else if (canEditProfile() && !col.effectiveFeatures[features.MULTI_CAMPUS]) {
                    <app-status-badge label="Multi-Campus requires Growth/Enterprise Plan" tone="warning" />
                  }
                </div>

                <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                  @for (campus of col.campuses; track campus.id) {
                    <article class="surface-card p-4 flex flex-col justify-between gap-3">
                      <div>
                        <div class="flex items-center justify-between gap-2">
                          <span class="text-sm font-semibold text-[var(--text-primary)]">{{ campus.name }}</span>
                          <div class="flex items-center gap-1.5">
                            @if (campus.isMainCampus) {
                              <app-status-badge label="Main" tone="info" />
                            }
                            <app-status-badge [label]="campus.isActive ? 'Active' : 'Inactive'" [tone]="campus.isActive ? 'success' : 'neutral'" />
                          </div>
                        </div>
                        <div class="text-xs font-mono-code text-[var(--text-muted)] mt-0.5">{{ campus.code }}</div>
                        <p class="text-xs text-[var(--text-secondary)] mt-2 mb-0">
                          {{ campus.addressLine1 || 'Address not set' }}
                          @if (campus.city) { · {{ campus.city }} }
                          @if (campus.studentCapacity) { · Capacity {{ campus.studentCapacity }} }
                        </p>
                      </div>
                      @if (canEditProfile()) {
                        <div class="flex justify-end gap-2 pt-2 border-t border-[var(--border-subtle)]">
                          <p-button label="Edit" size="small" severity="secondary" [text]="true" (onClick)="openCampusDialog(campus)" />
                          @if (!campus.isMainCampus) {
                            <p-button label="Delete" size="small" severity="danger" [text]="true" (onClick)="deleteCampus(campus)" />
                          }
                        </div>
                      }
                    </article>
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- Tab 3: Branding & Logo -->
            @if (!isSelfWorkspace() || col.effectiveFeatures[features.CUSTOM_BRANDING]) {
            <p-tabpanel value="3">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-2 gap-5">
                <form [formGroup]="brandingForm" (ngSubmit)="saveBranding()" class="surface-card p-5 space-y-4">
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Theme & Visual Identity</h2>
                  <div class="grid grid-cols-3 gap-3">
                    <app-form-field label="Primary Color" fieldId="brPrimary" [control]="brandingForm.controls.primaryColor">
                      <input id="brPrimary" type="color" formControlName="primaryColor" class="w-full h-10 rounded border border-[var(--border-subtle)] bg-transparent p-1" />
                    </app-form-field>
                    <app-form-field label="Secondary Color" fieldId="brSecondary" [control]="brandingForm.controls.secondaryColor">
                      <input id="brSecondary" type="color" formControlName="secondaryColor" class="w-full h-10 rounded border border-[var(--border-subtle)] bg-transparent p-1" />
                    </app-form-field>
                    <app-form-field label="Accent Color" fieldId="brAccent" [control]="brandingForm.controls.accentColor">
                      <input id="brAccent" type="color" formControlName="accentColor" class="w-full h-10 rounded border border-[var(--border-subtle)] bg-transparent p-1" />
                    </app-form-field>
                  </div>
                  <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <app-form-field label="Theme Mode" fieldId="brMode" [control]="brandingForm.controls.themeMode">
                      <p-select inputId="brMode" formControlName="themeMode" [options]="themeOptions" optionLabel="label" optionValue="value" styleClass="w-full" />
                    </app-form-field>
                    @if (col.effectiveFeatures[features.CUSTOM_DOMAIN]) {
                      <app-form-field label="Custom Domain (Enterprise)" fieldId="brDomain" [control]="brandingForm.controls.customDomain">
                        <input id="brDomain" type="text" pInputText formControlName="customDomain" class="w-full" placeholder="erp.college.edu" />
                      </app-form-field>
                    }
                  </div>
                  <app-form-field label="Design Notes" fieldId="brNotes" [control]="brandingForm.controls.customCssNotes">
                    <input id="brNotes" type="text" pInputText formControlName="customCssNotes" class="w-full" />
                  </app-form-field>
                  @if (canEditProfile()) {
                    <div class="flex justify-end">
                      <p-button type="submit" label="Save Branding" icon="pi pi-palette" size="small" [loading]="saving()" />
                    </div>
                  }
                </form>

                <section class="surface-card p-5 space-y-4">
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Custom Institutional Logo</h2>
                  <p class="text-xs text-[var(--text-secondary)] m-0">
                    Stored in tenant-isolated file storage (max 2 MB: PNG, JPEG, WebP, SVG).
                  </p>
                  <div class="flex items-center gap-4 p-4 rounded-xl border border-[var(--border-subtle)]">
                    @if (col.hasLogo) {
                      <img
                        [src]="logoUrl()"
                        [alt]="col.name + ' logo'"
                        class="w-16 h-16 rounded-xl object-contain bg-[var(--surface-muted)] p-1 border border-[var(--border-subtle)]"
                      />
                    } @else {
                      <span
                        class="w-16 h-16 rounded-xl flex items-center justify-center text-white font-semibold text-lg"
                        [style.background]="col.primaryColor"
                      >
                        {{ col.code.slice(0, 3) }}
                      </span>
                    }
                    <div class="text-xs">
                      <div class="font-medium text-[var(--text-primary)]">{{ col.logoFileName || 'No custom logo uploaded' }}</div>
                      <div class="text-[var(--text-muted)] mt-0.5">Storage scoped to tenants/{{ col.id }}/branding</div>
                    </div>
                  </div>
                  @if (canEditProfile()) {
                    <div>
                      <label for="logoFile" class="block text-xs font-medium text-[var(--text-primary)] mb-1">Upload New Logo</label>
                      <input id="logoFile" type="file" accept="image/png,image/jpeg,image/webp,image/svg+xml" (change)="onLogoSelected($event)" class="text-xs text-[var(--text-secondary)]" />
                    </div>
                  }
                </section>
              </div>
            </p-tabpanel>
            }

            <!-- Tab 4: Academic Config -->
            <p-tabpanel value="4">
              <div class="pt-4">
                <form [formGroup]="academicForm" (ngSubmit)="saveAcademic()" class="surface-card p-5 space-y-4 max-w-2xl">
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Academic Calendar & Grading Configuration</h2>
                  <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <app-form-field label="Academic Year Start Month" fieldId="acStart" [required]="true" [control]="academicForm.controls.academicYearStartMonth">
                      <input id="acStart" type="text" pInputText formControlName="academicYearStartMonth" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Current Academic Year" fieldId="acYear" [required]="true" [control]="academicForm.controls.currentAcademicYear">
                      <input id="acYear" type="text" pInputText formControlName="currentAcademicYear" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Academic System" fieldId="acSys" [control]="academicForm.controls.academicSystem">
                      <p-select inputId="acSys" formControlName="academicSystem" [options]="academicSystems" styleClass="w-full" />
                    </app-form-field>
                    <app-form-field label="Grading Scale" fieldId="acGrade" [control]="academicForm.controls.gradingScale">
                      <p-select inputId="acGrade" formControlName="gradingScale" [options]="gradingScales" styleClass="w-full" />
                    </app-form-field>
                    <app-form-field label="Minimum Attendance %" fieldId="acAtt" [control]="academicForm.controls.minimumAttendancePercentage">
                      <p-inputnumber inputId="acAtt" formControlName="minimumAttendancePercentage" [min]="0" [max]="100" styleClass="w-full" />
                    </app-form-field>
                    <app-form-field label="Time Zone" fieldId="acTz" [required]="true" [control]="academicForm.controls.timeZone">
                      <input id="acTz" type="text" pInputText formControlName="timeZone" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Currency Code" fieldId="acCur" [required]="true" [control]="academicForm.controls.currencyCode">
                      <input id="acCur" type="text" pInputText formControlName="currencyCode" class="w-full uppercase" />
                    </app-form-field>
                    <app-form-field label="Locale" fieldId="acLoc" [required]="true" [control]="academicForm.controls.locale">
                      <input id="acLoc" type="text" pInputText formControlName="locale" class="w-full" />
                    </app-form-field>
                  </div>
                  @if (canEditProfile()) {
                    <div class="flex justify-end">
                      <p-button type="submit" label="Save Academic Config" icon="pi pi-check" size="small" [loading]="saving()" />
                    </div>
                  }
                </form>
              </div>
            </p-tabpanel>

            <!-- Tab 5: Subscription & Features -->
            <p-tabpanel value="5">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-2 gap-5">
                <section class="surface-card p-5 space-y-4">
                  <div class="flex items-center justify-between">
                    <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Active Subscription</h2>
                    @if (col.subscription; as sub) {
                      <app-status-badge [label]="sub.status" [tone]="sub.status === 'Active' ? 'success' : sub.status === 'Trial' ? 'info' : 'warning'" />
                    }
                  </div>
                  @if (col.subscription; as sub) {
                    <div class="text-xs space-y-1 text-[var(--text-secondary)]">
                      <div>Plan: <strong class="text-[var(--text-primary)]">{{ sub.planName }} ({{ sub.planCode }})</strong></div>
                      <div>Cycle: {{ sub.billingCycle }} · Rate: {{ sub.unitPriceSnapshot | inr:sub.currencyCode:0 }}</div>
                      <div>Period Ends: {{ sub.currentPeriodEndUtc | date: 'mediumDate' }}</div>
                    </div>
                  }

                  @if (canManageSubscriptions()) {
                    <form [formGroup]="subForm" (ngSubmit)="changeSubscription()" class="space-y-3 pt-3 border-t border-[var(--border-subtle)]">
                      <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        <app-form-field label="Subscription Plan" fieldId="sbPlan" [control]="subForm.controls.subscriptionPlanId">
                          <p-select inputId="sbPlan" formControlName="subscriptionPlanId" [options]="plans()" optionLabel="name" optionValue="id" styleClass="w-full" />
                        </app-form-field>
                        <app-form-field label="Billing Cycle" fieldId="sbCycle" [control]="subForm.controls.billingCycle">
                          <p-select inputId="sbCycle" formControlName="billingCycle" [options]="billingCycles" styleClass="w-full" />
                        </app-form-field>
                        <app-form-field label="Custom Max Campuses" fieldId="sbCamp" [control]="subForm.controls.customMaxCampuses">
                          <p-inputnumber inputId="sbCamp" formControlName="customMaxCampuses" [min]="1" styleClass="w-full" />
                        </app-form-field>
                        <app-form-field label="Custom Max Users" fieldId="sbUsr" [control]="subForm.controls.customMaxUsers">
                          <p-inputnumber inputId="sbUsr" formControlName="customMaxUsers" [min]="1" styleClass="w-full" />
                        </app-form-field>
                      </div>
                      <div class="flex flex-wrap gap-2">
                        <p-button type="submit" label="Update Plan & Limits" icon="pi pi-save" size="small" [loading]="saving()" />
                        <p-button type="button" label="Activate" severity="success" [outlined]="true" size="small" (onClick)="transitionSub('Activate')" />
                        <p-button type="button" label="Renew" severity="secondary" [outlined]="true" size="small" (onClick)="transitionSub('Renew')" />
                        <p-button type="button" label="Extend Trial (+14d)" severity="secondary" [outlined]="true" size="small" (onClick)="transitionSub('ExtendTrial', 14)" />
                        <p-button type="button" label="Suspend Billing" severity="danger" [outlined]="true" size="small" (onClick)="transitionSub('Suspend')" />
                      </div>
                    </form>
                  }
                </section>

                <section class="surface-card p-5 space-y-4">
                  <div class="flex items-center justify-between">
                    <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Effective SaaS Features</h2>
                    @if (canManageSubscriptions()) {
                      <p-button label="Save Overrides" icon="pi pi-check" size="small" [loading]="saving()" (onClick)="saveFeatureOverrides()" />
                    }
                  </div>
                  <div class="divide-y divide-[var(--border-subtle)] max-h-96 overflow-y-auto">
                    @for (feat of featureCatalog(); track feat.key) {
                      <div class="py-2.5 flex items-center justify-between gap-3">
                        <label [for]="'feat-' + feat.key" class="min-w-0 cursor-pointer">
                          <div class="text-xs font-medium text-[var(--text-primary)]">{{ feat.name }}</div>
                          <div class="text-[11px] text-[var(--text-muted)]">{{ feat.category }} · {{ feat.minimumTier }} tier</div>
                        </label>
                        @if (canManageSubscriptions()) {
                          <p-checkbox
                            [inputId]="'feat-' + feat.key"
                            [binary]="true"
                            [ngModel]="overrideState()[feat.key] ?? col.effectiveFeatures[feat.key]"
                            (ngModelChange)="toggleFeatureDraft(feat.key, $event)"
                          />
                        } @else {
                          <app-status-badge
                            [label]="col.effectiveFeatures[feat.key] ? 'Enabled' : 'Disabled'"
                            [tone]="col.effectiveFeatures[feat.key] ? 'success' : 'neutral'"
                          />
                        }
                      </div>
                    }
                  </div>
                </section>
              </div>
            </p-tabpanel>

            <!-- Tab 6: College Settings -->
            <p-tabpanel value="6">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-3 gap-5">
                <section class="surface-card p-5 space-y-3 lg:col-span-2">
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">College-Specific Settings</h2>
                  <div class="divide-y divide-[var(--border-subtle)]">
                    @for (s of settings(); track s.id) {
                      <div class="py-2.5 flex items-center justify-between gap-3 text-xs">
                        <div class="min-w-0">
                          <div class="font-medium text-[var(--text-primary)]">{{ s.category }} · <span class="font-mono-code">{{ s.key }}</span></div>
                          <div class="text-[var(--text-secondary)] truncate">{{ s.value }}</div>
                        </div>
                        @if (canManageSettings()) {
                          <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" ariaLabel="Delete setting" (onClick)="deleteSetting(s.id)" />
                        }
                      </div>
                    }
                    @if (settings().length === 0) {
                      <p class="text-xs text-[var(--text-muted)] py-4 m-0">No custom settings configured yet.</p>
                    }
                  </div>
                </section>

                @if (canManageSettings()) {
                  <form [formGroup]="settingForm" (ngSubmit)="saveSetting()" class="surface-card p-5 space-y-3">
                    <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Upsert Setting</h2>
                    <app-form-field label="Category" fieldId="stCat" [required]="true" [control]="settingForm.controls.category">
                      <input id="stCat" type="text" pInputText formControlName="category" class="w-full" />
                    </app-form-field>
                    <app-form-field label="Key" fieldId="stKey" [required]="true" [control]="settingForm.controls.key">
                      <input id="stKey" type="text" pInputText formControlName="key" class="w-full font-mono-code" />
                    </app-form-field>
                    <app-form-field label="Value" fieldId="stVal" [control]="settingForm.controls.value">
                      <input id="stVal" type="text" pInputText formControlName="value" class="w-full" />
                    </app-form-field>
                    <div class="flex items-center gap-2 text-xs">
                      <p-checkbox inputId="stSec" formControlName="isSecret" [binary]="true" />
                      <label for="stSec" class="cursor-pointer">Mask value as secret</label>
                    </div>
                    <p-button type="submit" label="Save Setting" icon="pi pi-save" size="small" styleClass="w-full" [loading]="saving()" />
                  </form>
                }
              </div>
            </p-tabpanel>

            <!-- Tab 7: Tenant Audits & Data Export -->
            <p-tabpanel value="7">
              <div class="pt-4 space-y-5">
                @if (col.effectiveFeatures[features.DATA_EXPORT]) {
                  <section class="surface-card p-5 space-y-4">
                    <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
                      <div>
                        <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Tenant Data Export (ZIP Archive)</h2>
                        <p class="text-xs text-[var(--text-secondary)] m-0">Generates a strict tenant-scoped JSON compliance bundle stored in isolated tenant storage.</p>
                      </div>
                      @if (canExportData()) {
                        <p-button label="Generate Export" icon="pi pi-download" size="small" [loading]="exporting()" (onClick)="requestExport()" />
                      }
                    </div>
                    <div class="divide-y divide-[var(--border-subtle)]">
                      @for (exp of exports(); track exp.id) {
                        <div class="py-2.5 flex items-center justify-between gap-3 text-xs">
                          <div>
                            <div class="font-medium text-[var(--text-primary)]">{{ exp.fileName || exp.id }}</div>
                            <div class="text-[var(--text-muted)]">Requested by {{ exp.requestedByEmail }} · {{ exp.createdAtUtc | date: 'short' }}</div>
                          </div>
                          <div class="flex items-center gap-2">
                            <app-status-badge [label]="exp.status" [tone]="exp.status === 'Completed' ? 'success' : 'info'" />
                            @if (exp.status === 'Completed') {
                              <p-button label="Download ZIP" icon="pi pi-file-export" size="small" severity="secondary" [outlined]="true" (onClick)="downloadExport(exp)" />
                            }
                          </div>
                        </div>
                      }
                      @if (exports().length === 0) {
                        <p class="text-xs text-[var(--text-muted)] py-2 m-0">No tenant exports generated yet.</p>
                      }
                    </div>
                  </section>
                }

                <app-data-table
                  title="Tenant Audit Logs"
                  subtitle="Immutable audit trail scoped strictly to this college tenant"
                  [columns]="auditColumns"
                  [rows]="auditTableRows()"
                  [lazy]="true"
                  [totalRecords]="auditTotal()"
                  [pageSize]="10"
                  [loading]="loadingAudits()"
                  searchPlaceholder="Filter action or actor..."
                  (queryChange)="loadAudits($event)"
                >
                  <ng-template #rowTemplate let-a>
                    <td class="py-2.5 text-xs text-[var(--text-secondary)]">{{ a.occurredAtUtc | date: 'short' }}</td>
                    <td class="py-2.5"><app-status-badge [label]="a.action" tone="info" /></td>
                    <td class="py-2.5 text-xs font-medium text-[var(--text-primary)]">{{ a.actorId }}</td>
                    <td class="py-2.5 text-xs font-mono-code text-[var(--text-secondary)]">{{ a.entityName }}:{{ a.entityId | slice: 0 : 8 }}</td>
                  </ng-template>
                </app-data-table>
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>

        <!-- Campus Modal -->
        <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true"
          [header]="editingCampus() ? 'Edit Campus' : 'Add Campus'"
          [visible]="campusDialogOpen()"
          (visibleChange)="campusDialogOpen.set($event)"
          [modal]="true"
          [style]="{ width: '480px', maxWidth: '94vw' }"
        >
          <form [formGroup]="campusForm" (ngSubmit)="saveCampus()" class="space-y-3 pt-2">
            @if (!editingCampus()) {
              <app-form-field label="Campus Code" fieldId="cmCode" [required]="true" [control]="campusForm.controls.code">
                <input id="cmCode" type="text" pInputText formControlName="code" class="w-full uppercase font-mono-code" />
              </app-form-field>
            }
            <app-form-field label="Campus Name" fieldId="cmName" [required]="true" [control]="campusForm.controls.name">
              <input id="cmName" type="text" pInputText formControlName="name" class="w-full" />
            </app-form-field>
            <div class="grid grid-cols-2 gap-3">
              <app-form-field label="City" fieldId="cmCity" [control]="campusForm.controls.city">
                <input id="cmCity" type="text" pInputText formControlName="city" class="w-full" />
              </app-form-field>
              <app-form-field label="Capacity" fieldId="cmCap" [control]="campusForm.controls.studentCapacity">
                <p-inputnumber inputId="cmCap" formControlName="studentCapacity" [min]="1" styleClass="w-full" />
              </app-form-field>
            </div>
            <div class="flex items-center gap-4 text-xs pt-1">
              <div class="flex items-center gap-2">
                <p-checkbox inputId="cmMain" formControlName="isMainCampus" [binary]="true" />
                <label for="cmMain" class="cursor-pointer">Main Campus</label>
              </div>
              @if (editingCampus()) {
                <div class="flex items-center gap-2">
                  <p-checkbox inputId="cmAct" formControlName="isActive" [binary]="true" />
                  <label for="cmAct" class="cursor-pointer">Active</label>
                </div>
              }
            </div>
            <div class="flex justify-end gap-2 pt-2">
              <p-button type="button" label="Cancel" severity="secondary" [outlined]="true" size="small" (onClick)="campusDialogOpen.set(false)" />
              <p-button type="submit" label="Save Campus" icon="pi pi-check" size="small" [loading]="saving()" />
            </div>
          </form>
        </p-dialog>

        <!-- Suspend Dialog -->
        <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Suspend College Tenant" [visible]="suspendDialogOpen()" (visibleChange)="suspendDialogOpen.set($event)" [modal]="true" [style]="{ width: '420px', maxWidth: '94vw' }">
          <div class="space-y-4 pt-2">
            <div>
              <label for="suspReason" class="block text-xs font-medium text-[var(--text-primary)] mb-1">Suspension Reason *</label>
              <input id="suspReason" type="text" pInputText class="w-full" [ngModel]="suspendReason()" (ngModelChange)="suspendReason.set($event)" />
            </div>
            <div class="flex justify-end gap-2">
              <p-button type="button" label="Cancel" severity="secondary" [outlined]="true" size="small" (onClick)="suspendDialogOpen.set(false)" />
              <p-button type="button" label="Confirm Suspend" severity="danger" size="small" [disabled]="suspendReason().trim().length < 5" (onClick)="confirmSuspend()" />
            </div>
          </div>
        </p-dialog>
      }
    </div>
  `
})
export class CollegeDetailPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly saasApi = inject(SaasApiService);
  private readonly auth = inject(AuthService);
  private readonly tenantContext = inject(TenantContextService);
  private readonly entitlements = inject(SubscriptionEntitlementService);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  protected readonly features = SAAS_FEATURES;

  protected readonly themeOptions = [
    { label: 'System Adaptive', value: 'system' },
    { label: 'Light Default', value: 'light' },
    { label: 'Dark Default', value: 'dark' }
  ];
  protected readonly billingCycles: BillingCycle[] = ['Monthly', 'Quarterly', 'Annual'];
  protected readonly academicSystems: AcademicSystemType[] = ['Semester', 'Trimester', 'Annual', 'Quarter'];
  protected readonly gradingScales: GradingScaleType[] = ['Cgpa10', 'Gpa4', 'Percentage', 'LetterGrade'];
  protected readonly auditColumns: DataTableColumn[] = [
    { field: 'occurredAtUtc', header: 'Timestamp' },
    { field: 'action', header: 'Action' },
    { field: 'actorId', header: 'Actor' },
    { field: 'entity', header: 'Target' }
  ];

  protected readonly isSelfWorkspace = computed(() => Boolean(this.route.snapshot.data['selfWorkspace']));
  protected readonly noCollegeYet = signal(false);
  protected readonly college = signal<CollegeDetail | null>(null);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly saving = signal(false);
  protected readonly exporting = signal(false);
  protected readonly logoBust = signal(Date.now());
  protected readonly plans = signal<SubscriptionPlan[]>([]);
  protected readonly featureCatalog = signal<SaasFeatureDefinition[]>([]);
  protected readonly settings = signal<CollegeSetting[]>([]);
  protected readonly exports = signal<TenantDataExport[]>([]);
  protected readonly auditRows = signal<SaasAuditLog[]>([]);
  protected readonly auditTableRows = computed(() => this.auditRows() as unknown as Record<string, unknown>[]);
  protected readonly auditTotal = signal(0);
  protected readonly loadingAudits = signal(false);
  protected readonly overrideState = signal<Record<string, boolean>>({});

  protected readonly campusDialogOpen = signal(false);
  protected readonly editingCampus = signal<Campus | null>(null);
  protected readonly suspendDialogOpen = signal(false);
  protected readonly suspendReason = signal('');

  protected readonly canApprove = computed(() => this.auth.hasPermission('colleges.approve'));
  protected readonly canManageStatus = computed(() => this.auth.hasPermission('colleges.manage_status'));
  protected readonly canAssignAdmin = computed(() => this.auth.hasPermission('colleges.assign_admin'));
  protected readonly canManageSubscriptions = computed(() => this.auth.hasPermission('subscriptions.manage'));
  protected readonly canEditProfile = computed(
    () => this.auth.hasPermission('colleges.create') || this.auth.hasPermission('tenant.profile.manage')
  );
  protected readonly canManageSettings = computed(
    () => this.auth.hasPermission('colleges.create') || this.auth.hasPermission('tenant.settings.manage')
  );
  protected readonly canExportData = computed(
    () => this.auth.hasPermission('colleges.read') || this.auth.hasPermission('tenant.export.manage')
  );

  protected readonly logoUrl = computed(() => {
    const c = this.college();
    return c ? this.saasApi.getLogoUrl(c.id, this.logoBust()) : '';
  });

  protected readonly profileForm = this.fb.nonNullable.group({
    name: ['', Validators.required],
    shortName: [''],
    affiliationNumber: [''],
    accreditationGrade: [''],
    establishedYear: [null as number | null],
    websiteUrl: ['']
  });

  protected readonly contactForm = this.fb.nonNullable.group({
    primaryContactName: ['', Validators.required],
    primaryEmail: ['', [Validators.required, Validators.email]],
    supportEmail: [''],
    phoneNumber: [''],
    addressLine1: [''],
    city: [''],
    state: [''],
    country: ['']
  });

  protected readonly brandingForm = this.fb.nonNullable.group({
    primaryColor: ['#6366f1', Validators.required],
    secondaryColor: ['#0ea5e9', Validators.required],
    accentColor: ['#10b981', Validators.required],
    themeMode: ['system', Validators.required],
    customDomain: [''],
    customCssNotes: ['']
  });

  protected readonly academicForm = this.fb.nonNullable.group({
    academicYearStartMonth: ['August', Validators.required],
    currentAcademicYear: ['2026-2027', Validators.required],
    academicSystem: ['Semester' as AcademicSystemType],
    gradingScale: ['Cgpa10' as GradingScaleType],
    minimumAttendancePercentage: [75],
    timeZone: ['Asia/Kolkata', Validators.required],
    currencyCode: ['INR', Validators.required],
    locale: ['en-IN', Validators.required]
  });

  protected readonly subForm = this.fb.nonNullable.group({
    subscriptionPlanId: ['', Validators.required],
    billingCycle: ['Monthly' as BillingCycle],
    customMaxCampuses: [null as number | null],
    customMaxUsers: [null as number | null]
  });

  protected readonly assignAdminForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    assignAsOwner: [true]
  });

  protected readonly campusForm = this.fb.nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    city: [''],
    studentCapacity: [null as number | null],
    isMainCampus: [false],
    isActive: [true]
  });

  protected readonly settingForm = this.fb.nonNullable.group({
    category: ['General', Validators.required],
    key: ['', Validators.required],
    value: ['', Validators.required],
    isSecret: [false]
  });

  ngOnInit(): void {
    this.saasApi.getFeatureCatalog().subscribe({ next: (f) => this.featureCatalog.set(f) });
    if (this.canManageSubscriptions()) {
      this.saasApi.getPlans().subscribe({ next: (p) => this.plans.set(p) });
    }
    void this.initAndLoad();
  }

  private async initAndLoad(): Promise<void> {
    if (this.isSelfWorkspace() && this.auth.isPlatformAdmin()) {
      await this.tenantContext.loadCollegesForPlatformAdmin();
      if (this.tenantContext.colleges().length === 0) {
        this.noCollegeYet.set(true);
        return;
      }
    }
    this.load();
  }

  protected goToOnboarding(): void {
    void this.router.navigate(['/saas/onboarding']);
  }

  load(): void {
    this.error.set(null);
    this.noCollegeYet.set(false);
    const id = this.route.snapshot.paramMap.get('collegeId');
    const obs = !this.isSelfWorkspace() && id
      ? this.saasApi.getCollegeById(id)
      : this.saasApi.getCurrentCollege();

    obs.subscribe({
      next: (col) => {
        this.applyCollege(col);
        this.loadSecondaryData(col.id);
      },
      error: (err) => this.error.set(parseApiError(err))
    });
  }

  private applyCollege(col: CollegeDetail): void {
    this.college.set(col);
    this.profileForm.patchValue({
      name: col.name,
      shortName: col.shortName ?? '',
      affiliationNumber: col.affiliationNumber ?? '',
      accreditationGrade: col.accreditationGrade ?? '',
      establishedYear: col.establishedYear ?? null,
      websiteUrl: col.websiteUrl ?? ''
    });
    this.contactForm.patchValue({
      primaryContactName: col.primaryContactName,
      primaryEmail: col.primaryEmail,
      supportEmail: col.supportEmail ?? '',
      phoneNumber: col.phoneNumber ?? '',
      addressLine1: col.addressLine1 ?? '',
      city: col.city ?? '',
      state: col.state ?? '',
      country: col.country ?? ''
    });
    this.brandingForm.patchValue({
      primaryColor: col.primaryColor,
      secondaryColor: col.secondaryColor,
      accentColor: col.accentColor,
      themeMode: col.themeMode,
      customDomain: col.customDomain ?? '',
      customCssNotes: col.customCssNotes ?? ''
    });
    this.academicForm.patchValue({
      academicYearStartMonth: col.academicYearStartMonth,
      currentAcademicYear: col.currentAcademicYear,
      academicSystem: col.academicSystem,
      gradingScale: col.gradingScale,
      minimumAttendancePercentage: col.minimumAttendancePercentage,
      timeZone: col.timeZone,
      currencyCode: col.currencyCode,
      locale: col.locale
    });
    if (col.subscription) {
      this.subForm.patchValue({
        subscriptionPlanId: col.subscription.subscriptionPlanId,
        billingCycle: col.subscription.billingCycle,
        customMaxCampuses: col.subscription.customMaxCampuses ?? null,
        customMaxUsers: col.subscription.customMaxUsers ?? null
      });
    }
  }

  private loadSecondaryData(collegeId: string): void {
    this.saasApi.getSettings(collegeId).subscribe({ next: (s) => this.settings.set(s) });
    if (this.canExportData()) {
      this.saasApi.getExports(collegeId).subscribe({ next: (e) => this.exports.set(e) });
    }
    this.loadAudits({ pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'desc' });
  }

  loadAudits(q: DataTableQueryChange): void {
    const col = this.college();
    if (!col) return;
    this.loadingAudits.set(true);
    this.saasApi
      .getTenantAuditLogs(col.id, {
        pageNumber: q.pageNumber,
        pageSize: q.pageSize,
        searchTerm: q.searchTerm,
        sortDirection: q.sortDirection
      })
      .subscribe({
        next: (res) => {
          this.auditRows.set(res.items);
          this.auditTotal.set(res.totalCount);
          this.loadingAudits.set(false);
        },
        error: () => this.loadingAudits.set(false)
      });
  }

  approve(): void {
    const col = this.college();
    if (!col) return;
    this.saasApi.approveCollege(col.id, true).subscribe({
      next: (u) => {
        this.applyCollege(u);
        this.messages.add({ severity: 'success', summary: 'Approved', detail: `${u.name} is active.` });
      },
      error: (err) => this.notifyError(err)
    });
  }

  openSuspendDialog(): void {
    this.suspendReason.set('');
    this.suspendDialogOpen.set(true);
  }

  confirmSuspend(): void {
    const col = this.college();
    if (!col) return;
    this.saasApi.suspendCollege(col.id, this.suspendReason().trim()).subscribe({
      next: (u) => {
        this.suspendDialogOpen.set(false);
        this.applyCollege(u);
        this.messages.add({ severity: 'warn', summary: 'Suspended', detail: 'Tenant suspended and sessions revoked.' });
      },
      error: (err) => this.notifyError(err)
    });
  }

  resumeOrActivate(): void {
    const col = this.college();
    if (!col) return;
    const obs = col.status === 'Suspended' ? this.saasApi.resumeCollege(col.id) : this.saasApi.activateCollege(col.id);
    obs.subscribe({
      next: (u) => {
        this.applyCollege(u);
        this.messages.add({ severity: 'success', summary: 'Tenant Active', detail: `${u.name} resumed.` });
      },
      error: (err) => this.notifyError(err)
    });
  }

  assignAdmin(): void {
    const col = this.college();
    if (!col || this.assignAdminForm.invalid) return;
    this.saving.set(true);
    this.saasApi.assignCollegeAdmin(col.id, this.assignAdminForm.getRawValue()).subscribe({
      next: (u) => {
        this.saving.set(false);
        this.applyCollege(u);
        this.assignAdminForm.reset({ email: '', firstName: '', lastName: '', assignAsOwner: true });
        this.messages.add({ severity: 'success', summary: 'Admin Assigned', detail: 'Administrator role/invitation recorded.' });
      },
      error: (err) => {
        this.saving.set(false);
        this.notifyError(err);
      }
    });
  }

  saveProfile(): void {
    const col = this.college();
    if (!col || this.profileForm.invalid) return;
    this.saving.set(true);
    const v = this.profileForm.getRawValue();
    this.saasApi.updateProfile(col.id, v).subscribe({
      next: (u) => {
        this.saving.set(false);
        this.applyCollege(u);
        this.messages.add({ severity: 'success', summary: 'Saved', detail: 'Institution profile updated.' });
      },
      error: (err) => {
        this.saving.set(false);
        this.notifyError(err);
      }
    });
  }

  saveContact(): void {
    const col = this.college();
    if (!col || this.contactForm.invalid) return;
    this.saving.set(true);
    this.saasApi.updateContact(col.id, this.contactForm.getRawValue()).subscribe({
      next: (u) => {
        this.saving.set(false);
        this.applyCollege(u);
        this.messages.add({ severity: 'success', summary: 'Saved', detail: 'Contact details updated.' });
      },
      error: (err) => {
        this.saving.set(false);
        this.notifyError(err);
      }
    });
  }

  saveBranding(): void {
    const col = this.college();
    if (!col || this.brandingForm.invalid) return;
    this.saving.set(true);
    this.saasApi.updateBranding(col.id, this.brandingForm.getRawValue()).subscribe({
      next: (u) => {
        this.saving.set(false);
        this.applyCollege(u);
        this.messages.add({ severity: 'success', summary: 'Saved', detail: 'Branding & theme updated.' });
      },
      error: (err) => {
        this.saving.set(false);
        this.notifyError(err);
      }
    });
  }

  onLogoSelected(event: Event): void {
    const col = this.college();
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!col || !file) return;
    this.saasApi.uploadLogo(col.id, file).subscribe({
      next: (u) => {
        this.logoBust.set(Date.now());
        this.applyCollege(u);
        this.messages.add({ severity: 'success', summary: 'Logo Uploaded', detail: 'Custom logo stored in tenant storage.' });
      },
      error: (err) => this.notifyError(err)
    });
  }

  saveAcademic(): void {
    const col = this.college();
    if (!col || this.academicForm.invalid) return;
    this.saving.set(true);
    this.saasApi.updateAcademicConfig(col.id, this.academicForm.getRawValue()).subscribe({
      next: (u) => {
        this.saving.set(false);
        this.applyCollege(u);
        this.messages.add({ severity: 'success', summary: 'Saved', detail: 'Academic rules updated.' });
      },
      error: (err) => {
        this.saving.set(false);
        this.notifyError(err);
      }
    });
  }

  openCampusDialog(campus?: Campus): void {
    this.editingCampus.set(campus ?? null);
    this.campusForm.reset({
      code: campus?.code ?? '',
      name: campus?.name ?? '',
      city: campus?.city ?? '',
      studentCapacity: campus?.studentCapacity ?? null,
      isMainCampus: campus?.isMainCampus ?? false,
      isActive: campus?.isActive ?? true
    });
    this.campusDialogOpen.set(true);
  }

  saveCampus(): void {
    const col = this.college();
    if (!col || this.campusForm.invalid) return;
    this.saving.set(true);
    const v = this.campusForm.getRawValue();
    const editing = this.editingCampus();

    const obs = editing
      ? this.saasApi.updateCampus(col.id, editing.id, {
          name: v.name,
          city: v.city || null,
          studentCapacity: v.studentCapacity,
          isMainCampus: v.isMainCampus,
          isActive: v.isActive
        })
      : this.saasApi.createCampus(col.id, {
          code: v.code,
          name: v.name,
          city: v.city || null,
          studentCapacity: v.studentCapacity,
          isMainCampus: v.isMainCampus
        });

    obs.subscribe({
      next: () => {
        this.saving.set(false);
        this.campusDialogOpen.set(false);
        this.load();
        this.messages.add({ severity: 'success', summary: 'Campus Saved', detail: `${v.name} persisted.` });
      },
      error: (err) => {
        this.saving.set(false);
        this.notifyError(err);
      }
    });
  }

  deleteCampus(campus: Campus): void {
    const col = this.college();
    if (!col) return;
    this.confirm.confirm({
      header: 'Delete Campus',
      message: `Remove campus ${campus.name} (${campus.code})?`,
      accept: () => {
        this.saasApi.deleteCampus(col.id, campus.id).subscribe({
          next: () => {
            this.load();
            this.messages.add({ severity: 'info', summary: 'Campus Removed', detail: campus.name });
          },
          error: (err) => this.notifyError(err)
        });
      }
    });
  }

  changeSubscription(): void {
    const col = this.college();
    if (!col || this.subForm.invalid) return;
    this.saving.set(true);
    const v = this.subForm.getRawValue();
    this.saasApi
      .assignOrChangePlan(col.id, {
        subscriptionPlanId: v.subscriptionPlanId,
        billingCycle: v.billingCycle,
        autoRenew: true,
        customMaxCampuses: v.customMaxCampuses,
        customMaxUsers: v.customMaxUsers
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.overrideState.set({});
          this.load();
          void this.entitlements.refresh();
          this.messages.add({ severity: 'success', summary: 'Subscription Updated', detail: 'Plan and quotas updated.' });
        },
        error: (err) => {
          this.saving.set(false);
          this.notifyError(err);
        }
      });
  }

  transitionSub(action: string, extraTrialDays?: number): void {
    const col = this.college();
    if (!col) return;
    this.saasApi.transitionSubscriptionLifecycle(col.id, { action, extraTrialDays: extraTrialDays ?? null }).subscribe({
      next: () => {
        this.load();
        void this.entitlements.refresh();
        this.messages.add({ severity: 'success', summary: 'Lifecycle Updated', detail: `Action: ${action}` });
      },
      error: (err) => this.notifyError(err)
    });
  }

  toggleFeatureDraft(key: string, enabled: boolean): void {
    this.overrideState.update((m) => ({ ...m, [key]: enabled }));
  }

  saveFeatureOverrides(): void {
    const col = this.college();
    if (!col) return;
    const draft = this.overrideState();
    const overrides = Object.entries(draft).map(([featureKey, isEnabled]) => ({
      featureKey,
      isEnabled,
      reason: 'Updated from College Workspace'
    }));
    this.saving.set(true);
    this.saasApi.setFeatureOverrides(col.id, overrides).subscribe({
      next: () => {
        this.saving.set(false);
        this.overrideState.set({});
        this.load();
        void this.entitlements.refresh();
        this.messages.add({ severity: 'success', summary: 'Features Saved', detail: 'Effective feature gates updated.' });
      },
      error: (err) => {
        this.saving.set(false);
        this.notifyError(err);
      }
    });
  }

  saveSetting(): void {
    const col = this.college();
    if (!col || this.settingForm.invalid) return;
    this.saving.set(true);
    const v = this.settingForm.getRawValue();
    this.saasApi
      .upsertSetting(col.id, {
        category: v.category,
        key: v.key,
        value: v.value,
        valueType: 'string',
        isSecret: v.isSecret
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.settingForm.reset({ category: v.category, key: '', value: '', isSecret: false });
          this.saasApi.getSettings(col.id).subscribe({ next: (s) => this.settings.set(s) });
          this.messages.add({ severity: 'success', summary: 'Setting Saved', detail: `${v.category}.${v.key} updated.` });
        },
        error: (err) => {
          this.saving.set(false);
          this.notifyError(err);
        }
      });
  }

  deleteSetting(settingId: string): void {
    const col = this.college();
    if (!col) return;
    this.saasApi.deleteSetting(col.id, settingId).subscribe({
      next: () => {
        this.saasApi.getSettings(col.id).subscribe({ next: (s) => this.settings.set(s) });
      },
      error: (err) => this.notifyError(err)
    });
  }

  requestExport(): void {
    const col = this.college();
    if (!col) return;
    this.exporting.set(true);
    this.saasApi.requestExport(col.id).subscribe({
      next: () => {
        this.exporting.set(false);
        this.saasApi.getExports(col.id).subscribe({ next: (e) => this.exports.set(e) });
        this.messages.add({ severity: 'success', summary: 'Export Ready', detail: 'Tenant compliance ZIP archive created.' });
      },
      error: (err) => {
        this.exporting.set(false);
        this.notifyError(err);
      }
    });
  }

  downloadExport(exp: TenantDataExport): void {
    const col = this.college();
    if (!col) return;
    this.saasApi.downloadExport(col.id, exp.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = exp.fileName || `${col.slug}-export.zip`;
        anchor.click();
        URL.revokeObjectURL(url);
      },
      error: (err) => this.notifyError(err)
    });
  }

  statusTone(status: CollegeStatus): BadgeTone {
    switch (status) {
      case 'Active':
        return 'success';
      case 'Onboarding':
        return 'info';
      case 'PendingApproval':
        return 'warning';
      case 'Suspended':
      case 'Rejected':
        return 'danger';
      default:
        return 'neutral';
    }
  }

  private notifyError(err: unknown): void {
    this.messages.add({ severity: 'error', summary: 'Operation Failed', detail: parseApiError(err).detail });
  }
}
