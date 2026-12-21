import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { InputTextModule } from 'primeng/inputtext';
import { AuthApiService } from '@core/auth/auth-api.service';
import { AuthService } from '@core/auth/auth.service';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { AutoFocusDirective } from '@shared/directives/auto-focus.directive';

@Component({
  selector: 'app-mfa-verify-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, ButtonModule, CheckboxModule, InputTextModule, FormFieldComponent, AutoFocusDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="surface-card p-6 sm:p-8 shadow-md space-y-5">
      <div class="space-y-1">
        <span class="text-xs font-semibold uppercase tracking-wider text-[var(--text-brand)]">
          Two-Factor Authentication
        </span>
        <h1 class="text-xl font-semibold text-[var(--text-primary)] m-0">Verify Your Identity</h1>
        <p class="text-xs text-[var(--text-secondary)] m-0">
          Enter the 6-digit code from your authenticator app or switch to a backup recovery code.
        </p>
      </div>

      @if (error()) {
        <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
          {{ error()!.detail }}
        </div>
      }

      <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
        <app-form-field
          [label]="form.controls.useRecoveryCode.value ? 'Recovery Code' : 'Authenticator Code'"
          fieldId="mfaCode"
          [required]="true"
          [control]="form.controls.code"
        >
          <input
            id="mfaCode"
            type="text"
            pInputText
            appAutoFocus
            formControlName="code"
            class="w-full font-mono-code tracking-widest text-center text-base"
            [placeholder]="form.controls.useRecoveryCode.value ? 'XXXXX-XXXXX' : '123456'"
            autocomplete="one-time-code"
          />
        </app-form-field>

        <div class="flex items-center gap-2 text-xs text-[var(--text-secondary)]">
          <p-checkbox formControlName="useRecoveryCode" [binary]="true" inputId="useRecovery" />
          <label for="useRecovery" class="cursor-pointer">Use a one-time backup recovery code instead</label>
        </div>

        <p-button type="submit" label="Verify & Continue" icon="pi pi-shield" styleClass="w-full" [loading]="loading()" />
      </form>

      <div class="text-center text-xs">
        <a routerLink="/auth/login" class="text-[var(--text-brand)] font-medium no-underline hover:underline">
          Cancel and return to Sign In
        </a>
      </div>
    </div>
  `
})
export class MfaVerifyPageComponent {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly authApi = inject(AuthApiService);
  private readonly authService = inject(AuthService);
  private readonly notifications = inject(NotificationService);

  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    code: ['', [Validators.required, Validators.minLength(6)]],
    useRecoveryCode: [false],
    rememberMachine: [false]
  });

  protected submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.loading.set(true);
    this.error.set(null);

    this.authApi.verifyMfa(this.form.getRawValue()).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (res.succeeded && res.user) {
          this.authService.setAuthenticatedUser(res.user);
          this.notifications.success('MFA Verified', `Welcome back, ${res.user.displayName}.`);
          const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') || '/overview';
          void this.router.navigateByUrl(returnUrl);
        }
      },
      error: (err: ApiError) => {
        this.loading.set(false);
        this.error.set(err);
      }
    });
  }
}
