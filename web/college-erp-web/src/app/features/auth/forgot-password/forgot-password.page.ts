import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { AuthApiService } from '@core/auth/auth-api.service';
import { ApiError } from '@core/models/api-error.model';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { AutoFocusDirective } from '@shared/directives/auto-focus.directive';

@Component({
  selector: 'app-forgot-password-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, ButtonModule, InputTextModule, FormFieldComponent, AutoFocusDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="surface-card p-6 sm:p-8 shadow-md space-y-5">
      <div class="space-y-1">
        <h1 class="text-xl font-semibold text-[var(--text-primary)] m-0">Forgot Password</h1>
        <p class="text-xs text-[var(--text-secondary)] m-0">
          Enter your email address and we will send password recovery instructions if an account exists.
        </p>
      </div>

      @if (submitted()) {
        <div class="p-4 rounded-lg border border-[var(--status-success-border)] bg-[var(--status-success-bg)] text-xs text-[var(--status-success-text)] space-y-2" role="status">
          <div class="font-semibold">Reset instructions dispatched</div>
          <div>If an active account matches that email, a password reset link has been sent.</div>
        </div>
      } @else {
        @if (error()) {
          <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
            {{ error()!.detail }}
          </div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
          <app-form-field label="Email Address" fieldId="fpEmail" [required]="true" [control]="form.controls.email">
            <input id="fpEmail" type="email" pInputText appAutoFocus formControlName="email" class="w-full" placeholder="you@college.edu" />
          </app-form-field>

          <p-button type="submit" label="Send Reset Link" icon="pi pi-envelope" styleClass="w-full" [loading]="loading()" />
        </form>
      }

      <div class="text-center text-xs">
        <a routerLink="/auth/login" class="text-[var(--text-brand)] font-medium no-underline hover:underline">
          Back to Sign In
        </a>
      </div>
    </div>
  `
})
export class ForgotPasswordPageComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authApi = inject(AuthApiService);

  protected readonly loading = signal(false);
  protected readonly submitted = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]]
  });

  protected submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.loading.set(true);
    this.error.set(null);

    this.authApi.forgotPassword(this.form.controls.email.value).subscribe({
      next: () => {
        this.loading.set(false);
        this.submitted.set(true);
      },
      error: (err: ApiError) => {
        this.loading.set(false);
        this.error.set(err);
      }
    });
  }
}
