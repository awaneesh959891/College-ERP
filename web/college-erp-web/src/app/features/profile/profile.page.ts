import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { CurrentUser } from '@core/auth/auth.models';
import { AuthService } from '@core/auth/auth.service';
import { ProfileApiService } from '@core/auth/profile-api.service';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-profile-page',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    SelectModule,
    PageHeaderComponent,
    FormFieldComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <app-page-header
        eyebrow="Account"
        title="User Profile"
        subtitle="Manage your personal identity attributes, localization preferences, and assigned roles."
      >
        <a routerLink="/settings/security" class="no-underline">
          <p-button label="Security & MFA Settings" icon="pi pi-shield" size="small" severity="secondary" [outlined]="true" />
        </a>
      </app-page-header>

      @if (loading()) {
        <app-skeleton-loader preset="form" />
      } @else if (error() && !profile()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" (retry)="loadProfile()" />
      } @else if (profile()) {
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <section class="surface-card p-6 space-y-5 lg:col-span-2">
            <div>
              <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">Personal Information</h2>
              <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
                Updates take effect across your active sessions immediately.
              </p>
            </div>

            @if (error()) {
              <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
                {{ error()!.detail }}
              </div>
            }

            <form [formGroup]="form" (ngSubmit)="save()" class="space-y-4">
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <app-form-field label="First Name" fieldId="profFirst" [required]="true" [control]="form.controls.firstName">
                  <input id="profFirst" type="text" pInputText formControlName="firstName" class="w-full" />
                </app-form-field>

                <app-form-field label="Last Name" fieldId="profLast" [required]="true" [control]="form.controls.lastName">
                  <input id="profLast" type="text" pInputText formControlName="lastName" class="w-full" />
                </app-form-field>
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <app-form-field label="Phone Number" fieldId="profPhone" [control]="form.controls.phoneNumber">
                  <input id="profPhone" type="tel" pInputText formControlName="phoneNumber" class="w-full" placeholder="+1 555 0100" />
                </app-form-field>

                <app-form-field label="Job Title" fieldId="profTitle" [control]="form.controls.jobTitle">
                  <input id="profTitle" type="text" pInputText formControlName="jobTitle" class="w-full" placeholder="Dean of Engineering" />
                </app-form-field>
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <app-form-field label="Time Zone" fieldId="profTz" [required]="true" [control]="form.controls.timeZone">
                  <p-select inputId="profTz" formControlName="timeZone" [options]="timeZones" styleClass="w-full" />
                </app-form-field>

                <app-form-field label="Locale" fieldId="profLocale" [required]="true" [control]="form.controls.locale">
                  <p-select inputId="profLocale" formControlName="locale" [options]="locales" styleClass="w-full" />
                </app-form-field>
              </div>

              <div class="pt-2">
                <p-button type="submit" label="Save Profile" icon="pi pi-check" size="small" [loading]="saving()" />
              </div>
            </form>
          </section>

          <aside class="space-y-4">
            <div class="surface-card p-5 space-y-4">
              <div class="flex items-center gap-3">
                <span
                  class="w-11 h-11 rounded-xl flex items-center justify-center text-sm font-semibold text-white shrink-0"
                  style="background: var(--gradient-brand);"
                >
                  {{ initials() }}
                </span>
                <div class="min-w-0">
                  <div class="text-sm font-semibold text-[var(--text-primary)] truncate">
                    {{ profile()!.displayName }}
                  </div>
                  <div class="text-xs text-[var(--text-secondary)] truncate">{{ profile()!.email }}</div>
                </div>
              </div>

              <div class="pt-3 border-t border-[var(--border-subtle)] space-y-2 text-xs">
                <div class="flex items-center justify-between">
                  <span class="text-[var(--text-secondary)]">Email Verification</span>
                  <app-status-badge
                    [label]="profile()!.emailConfirmed ? 'Verified' : 'Unverified'"
                    [tone]="profile()!.emailConfirmed ? 'success' : 'warning'"
                  />
                </div>
                <div class="flex items-center justify-between">
                  <span class="text-[var(--text-secondary)]">Two-Factor (MFA)</span>
                  <app-status-badge
                    [label]="profile()!.mfaEnabled ? 'Enabled' : 'Disabled'"
                    [tone]="profile()!.mfaEnabled ? 'success' : 'neutral'"
                  />
                </div>
                <div class="flex items-center justify-between">
                  <span class="text-[var(--text-secondary)]">Scope</span>
                  <span class="font-mono-code text-[var(--text-primary)]">
                    {{ profile()!.tenantId ? 'College Tenant' : 'Platform' }}
                  </span>
                </div>
              </div>
            </div>

            <div class="surface-card p-5 space-y-3">
              <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Assigned Roles</h3>
              <div class="flex flex-wrap gap-1.5">
                @for (role of profile()!.roles; track role) {
                  <app-status-badge [label]="role" tone="info" [dot]="false" />
                }
              </div>
            </div>
          </aside>
        </div>
      }
    </div>
  `
})
export class ProfilePageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly profileApi = inject(ProfileApiService);
  private readonly authService = inject(AuthService);
  private readonly notifications = inject(NotificationService);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly profile = signal<CurrentUser | null>(null);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly timeZones = ['Asia/Kolkata', 'UTC', 'America/New_York', 'Europe/London', 'Asia/Singapore'];
  protected readonly locales = ['en-IN', 'en-US', 'en-GB'];

  protected readonly form = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName: ['', [Validators.required, Validators.minLength(2)]],
    phoneNumber: [''],
    jobTitle: [''],
    timeZone: ['Asia/Kolkata', [Validators.required]],
    locale: ['en-IN', [Validators.required]]
  });

  ngOnInit(): void {
    this.loadProfile();
  }

  protected loadProfile(): void {
    this.loading.set(true);
    this.error.set(null);

    this.profileApi.getProfile().subscribe({
      next: (user) => {
        this.profile.set(user);
        this.form.patchValue({
          firstName: user.firstName,
          lastName: user.lastName,
          phoneNumber: user.phoneNumber ?? '',
          jobTitle: user.jobTitle ?? '',
          timeZone: user.timeZone || 'Asia/Kolkata',
          locale: user.locale || 'en-IN'
        });
        this.loading.set(false);
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.loading.set(false);
      }
    });
  }

  protected save(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.saving.set(true);
    this.error.set(null);
    const val = this.form.getRawValue();

    this.profileApi
      .updateProfile({
        firstName: val.firstName,
        lastName: val.lastName,
        phoneNumber: val.phoneNumber || null,
        jobTitle: val.jobTitle || null,
        timeZone: val.timeZone,
        locale: val.locale
      })
      .subscribe({
        next: (updated) => {
          this.profile.set(updated);
          this.authService.setAuthenticatedUser(updated);
          this.saving.set(false);
          this.notifications.success('Profile Saved', 'Your profile details were updated.');
        },
        error: (err: ApiError) => {
          this.error.set(err);
          this.saving.set(false);
        }
      });
  }

  protected initials(): string {
    const p = this.profile();
    if (!p) return 'U';
    return `${p.firstName.charAt(0)}${p.lastName.charAt(0)}`.toUpperCase();
  }
}
