import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { AuthApiService } from '@core/auth/auth-api.service';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';

@Component({
  selector: 'app-verify-email-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, ButtonModule, InputTextModule, FormFieldComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="surface-card p-6 sm:p-8 shadow-md space-y-5">
      <div class="space-y-1">
        <h1 class="text-xl font-semibold text-[var(--text-primary)] m-0">Email Verification</h1>
        <p class="text-xs text-[var(--text-secondary)] m-0">
          Confirm your email address to activate sign-in access.
        </p>
      </div>

      @if (verified()) {
        <div class="p-4 rounded-lg border border-[var(--status-success-border)] bg-[var(--status-success-bg)] text-xs text-[var(--status-success-text)] space-y-2" role="status">
          <div class="font-semibold">Email verified successfully</div>
          <div>Your account email is confirmed. You can now sign in.</div>
        </div>
      } @else {
        @if (error()) {
          <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
            {{ error()!.detail }}
          </div>
        }

        <form [formGroup]="verifyForm" (ngSubmit)="submitVerify()" class="space-y-4">
          <app-form-field label="User ID" fieldId="veUserId" [required]="true" [control]="verifyForm.controls.userId">
            <input id="veUserId" type="text" pInputText formControlName="userId" class="w-full font-mono-code text-xs" />
          </app-form-field>

          <app-form-field label="Verification Token" fieldId="veToken" [required]="true" [control]="verifyForm.controls.token">
            <input id="veToken" type="text" pInputText formControlName="token" class="w-full font-mono-code text-xs" />
          </app-form-field>

          <p-button type="submit" label="Verify Email" icon="pi pi-check-circle" styleClass="w-full" [loading]="loading()" />
        </form>
      }

      <div class="pt-3 border-t border-[var(--border-subtle)] space-y-3">
        <div class="text-xs font-medium text-[var(--text-secondary)]">Need a fresh verification link?</div>
        <form [formGroup]="resendForm" (ngSubmit)="resend()" class="flex gap-2">
          <input type="email" pInputText formControlName="email" placeholder="you@college.edu" class="flex-1 text-sm" aria-label="Resend verification email" />
          <p-button type="submit" label="Resend" size="small" severity="secondary" [outlined]="true" [loading]="resending()" />
        </form>
      </div>

      <div class="text-center text-xs">
        <a routerLink="/auth/login" class="text-[var(--text-brand)] font-medium no-underline hover:underline">
          Proceed to Sign In
        </a>
      </div>
    </div>
  `
})
export class VerifyEmailPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly authApi = inject(AuthApiService);
  private readonly notifications = inject(NotificationService);

  protected readonly loading = signal(false);
  protected readonly resending = signal(false);
  protected readonly verified = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly verifyForm = this.fb.nonNullable.group({
    userId: ['', [Validators.required]],
    token: ['', [Validators.required]]
  });

  protected readonly resendForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]]
  });

  ngOnInit(): void {
    const userId = this.route.snapshot.queryParamMap.get('userId');
    const token = this.route.snapshot.queryParamMap.get('token');
    if (userId && token) {
      this.verifyForm.setValue({ userId, token });
      this.submitVerify();
    }
  }

  protected submitVerify(): void {
    this.verifyForm.markAllAsTouched();
    if (this.verifyForm.invalid) return;

    this.loading.set(true);
    this.error.set(null);

    this.authApi.verifyEmail(this.verifyForm.getRawValue()).subscribe({
      next: () => {
        this.loading.set(false);
        this.verified.set(true);
        this.notifications.success('Email Verified', 'Your email address has been confirmed.');
      },
      error: (err: ApiError) => {
        this.loading.set(false);
        this.error.set(err);
      }
    });
  }

  protected resend(): void {
    this.resendForm.markAllAsTouched();
    if (this.resendForm.invalid) return;

    this.resending.set(true);
    this.authApi.resendVerification(this.resendForm.controls.email.value).subscribe({
      next: () => {
        this.resending.set(false);
        this.notifications.success('Verification Sent', 'Check your inbox for a fresh verification link.');
      },
      error: (err: ApiError) => {
        this.resending.set(false);
        this.error.set(err);
      }
    });
  }
}
