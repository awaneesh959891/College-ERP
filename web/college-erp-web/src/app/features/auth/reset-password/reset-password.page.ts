import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { AuthApiService } from '@core/auth/auth-api.service';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PasswordStrengthComponent } from '@shared/ui/password-strength/password-strength.component';
import { AutoFocusDirective } from '@shared/directives/auto-focus.directive';

@Component({
  selector: 'app-reset-password-page',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    PasswordModule,
    FormFieldComponent,
    PasswordStrengthComponent,
    AutoFocusDirective
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="surface-card p-6 sm:p-8 shadow-md space-y-5">
      <div class="space-y-1">
        <h1 class="text-xl font-semibold text-[var(--text-primary)] m-0">Reset Password</h1>
        <p class="text-xs text-[var(--text-secondary)] m-0">
          Choose a strong new password. Previous 5 passwords cannot be reused.
        </p>
      </div>

      @if (error()) {
        <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
          {{ error()!.detail }}
        </div>
      }

      <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
        <app-form-field label="Email Address" fieldId="rpEmail" [required]="true" [control]="form.controls.email">
          <input id="rpEmail" type="email" pInputText appAutoFocus formControlName="email" class="w-full" />
        </app-form-field>

        <app-form-field label="Reset Token" fieldId="rpToken" [required]="true" [control]="form.controls.token">
          <input id="rpToken" type="text" pInputText formControlName="token" class="w-full font-mono-code text-xs" />
        </app-form-field>

        <app-form-field label="New Password" fieldId="rpPassword" [required]="true" [control]="form.controls.newPassword" [serverError]="newPasswordError()">
          <p-password inputId="rpPassword" formControlName="newPassword" [feedback]="false" [toggleMask]="true" styleClass="w-full" inputStyleClass="w-full" />
        </app-form-field>

        <app-password-strength [password]="form.controls.newPassword.value" />

        <p-button type="submit" label="Update Password" icon="pi pi-check" styleClass="w-full" [loading]="loading()" />
      </form>

      <div class="text-center text-xs">
        <a routerLink="/auth/login" class="text-[var(--text-brand)] font-medium no-underline hover:underline">
          Back to Sign In
        </a>
      </div>
    </div>
  `
})
export class ResetPasswordPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly authApi = inject(AuthApiService);
  private readonly notifications = inject(NotificationService);

  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    token: ['', [Validators.required]],
    newPassword: [
      '',
      [
        Validators.required,
        Validators.minLength(12),
        Validators.pattern(/(?=.*[A-Z])(?=.*[a-z])(?=.*[0-9])(?=.*[^a-zA-Z0-9])/)
      ]
    ]
  });

  ngOnInit(): void {
    const email = this.route.snapshot.queryParamMap.get('email');
    const token = this.route.snapshot.queryParamMap.get('token');
    if (email) this.form.controls.email.setValue(email);
    if (token) this.form.controls.token.setValue(token);
  }

  protected newPasswordError(): string | null {
    return this.error()?.validationErrors?.['newPassword']?.[0] ?? null;
  }

  protected submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.loading.set(true);
    this.error.set(null);

    this.authApi.resetPassword(this.form.getRawValue()).subscribe({
      next: () => {
        this.loading.set(false);
        this.notifications.success('Password Reset', 'Your password has been updated. Please sign in.');
        void this.router.navigateByUrl('/auth/login');
      },
      error: (err: ApiError) => {
        this.loading.set(false);
        this.error.set(err);
      }
    });
  }
}
