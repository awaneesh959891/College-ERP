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

@Component({
  selector: 'app-accept-invitation-page',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    PasswordModule,
    FormFieldComponent,
    PasswordStrengthComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="surface-card p-6 sm:p-8 shadow-md space-y-5">
      <div class="space-y-1">
        <span class="text-xs font-semibold uppercase tracking-wider text-[var(--text-brand)]">
          Registration by Invitation
        </span>
        <h1 class="text-xl font-semibold text-[var(--text-primary)] m-0">Complete Your Account</h1>
        <p class="text-xs text-[var(--text-secondary)] m-0">
          Set your name and strong password to activate your invited CollegeERP account.
        </p>
      </div>

      @if (error()) {
        <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
          {{ error()!.detail }}
        </div>
      }

      <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
        <app-form-field label="Invitation Token" fieldId="invToken" [required]="true" [control]="form.controls.token">
          <input id="invToken" type="text" pInputText formControlName="token" class="w-full font-mono-code text-xs" />
        </app-form-field>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <app-form-field label="First Name" fieldId="invFirst" [required]="true" [control]="form.controls.firstName">
            <input id="invFirst" type="text" pInputText formControlName="firstName" class="w-full" />
          </app-form-field>
          <app-form-field label="Last Name" fieldId="invLast" [required]="true" [control]="form.controls.lastName">
            <input id="invLast" type="text" pInputText formControlName="lastName" class="w-full" />
          </app-form-field>
        </div>

        <app-form-field label="Password" fieldId="invPassword" [required]="true" [control]="form.controls.password">
          <p-password inputId="invPassword" formControlName="password" [feedback]="false" [toggleMask]="true" styleClass="w-full" inputStyleClass="w-full" />
        </app-form-field>

        <app-password-strength [password]="form.controls.password.value" />

        <p-button type="submit" label="Activate Account" icon="pi pi-user-plus" styleClass="w-full" [loading]="loading()" />
      </form>

      <div class="text-center text-xs">
        <a routerLink="/auth/login" class="text-[var(--text-brand)] font-medium no-underline hover:underline">
          Already registered? Sign In
        </a>
      </div>
    </div>
  `
})
export class AcceptInvitationPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly authApi = inject(AuthApiService);
  private readonly notifications = inject(NotificationService);

  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    token: ['', [Validators.required]],
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName: ['', [Validators.required, Validators.minLength(2)]],
    password: [
      '',
      [
        Validators.required,
        Validators.minLength(12),
        Validators.pattern(/(?=.*[A-Z])(?=.*[a-z])(?=.*[0-9])(?=.*[^a-zA-Z0-9])/)
      ]
    ]
  });

  ngOnInit(): void {
    const queryMap = this.route.snapshot.queryParamMap;
    const token = queryMap.get('token');
    const firstName = queryMap.get('firstName');
    const lastName = queryMap.get('lastName');
    if (token) {
      this.form.controls.token.setValue(token);
    }
    if (firstName) {
      this.form.controls.firstName.setValue(firstName);
    }
    if (lastName) {
      this.form.controls.lastName.setValue(lastName);
    }
  }

  protected submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.loading.set(true);
    this.error.set(null);

    this.authApi.acceptInvitation(this.form.getRawValue()).subscribe({
      next: () => {
        this.loading.set(false);
        this.notifications.success('Account Activated', 'You can now sign in with your credentials.');
        void this.router.navigateByUrl('/auth/login');
      },
      error: (err: ApiError) => {
        this.loading.set(false);
        this.error.set(err);
      }
    });
  }
}
