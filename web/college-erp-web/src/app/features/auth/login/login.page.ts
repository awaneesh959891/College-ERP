import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { AuthApiService } from '@core/auth/auth-api.service';
import { ExternalProvider } from '@core/auth/auth.models';
import { AuthService } from '@core/auth/auth.service';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PasswordStrengthComponent } from '@shared/ui/password-strength/password-strength.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { AutoFocusDirective } from '@shared/directives/auto-focus.directive';

interface ErpPortalTile {
  id: 'student' | 'employee' | 'parent' | 'admin' | 'superadmin' | 'exam';
  label: string;
  subtitle: string;
  icon: string;
  badgeBg: string;
  badgeText: string;
  targetRoute: string;
  requiredPermission?: string;
}

@Component({
  selector: 'app-login-page',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    CheckboxModule,
    InputTextModule,
    PasswordModule,
    FormFieldComponent,
    PasswordStrengthComponent,
    SkeletonLoaderComponent,
    AutoFocusDirective
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .portal-tile {
      transition:
        transform 180ms cubic-bezier(0.2, 0, 0, 1),
        box-shadow 180ms cubic-bezier(0.2, 0, 0, 1),
        border-color 180ms ease;
    }

    .portal-tile:hover {
      transform: translateY(-4px);
    }

    @media (prefers-reduced-motion: reduce) {
      .portal-tile {
        transition: none !important;
      }
      .portal-tile:hover {
        transform: none !important;
      }
    }
  `,
  template: `
    @if (checkingBootstrap()) {
      <div class="max-w-md mx-auto surface-card p-6 sm:p-8 shadow-xl">
        <app-skeleton-loader preset="form" />
      </div>
    } @else if (requiresBootstrap()) {
      <div class="max-w-md mx-auto surface-card relative overflow-hidden p-6 sm:p-8 shadow-xl space-y-5">
        <div
          class="pointer-events-none absolute inset-x-0 top-0 h-1"
          style="background: var(--gradient-brand);"
          aria-hidden="true"
        ></div>

        <div class="space-y-1">
          <span
            class="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold uppercase tracking-wider bg-[var(--tint-indigo-bg)] text-[var(--tint-indigo-text)] border border-[var(--tint-indigo-border)]"
          >
            First-Time Platform Setup
          </span>
          <h1 class="text-xl font-bold text-[var(--text-primary)] m-0 pt-1">
            Create Platform Super Admin
          </h1>
          <p class="text-xs text-[var(--text-secondary)] m-0">
            No user accounts exist yet. Provision the initial Platform Super Admin to unlock Identity &amp; Access Management.
          </p>
        </div>

        @if (error()) {
          <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
            {{ error()!.detail }}
          </div>
        }

        <form [formGroup]="bootstrapForm" (ngSubmit)="submitBootstrap()" class="space-y-4">
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <app-form-field label="First Name" fieldId="bsFirstName" [required]="true" [control]="bootstrapForm.controls.firstName">
              <input id="bsFirstName" type="text" pInputText appAutoFocus formControlName="firstName" class="w-full" />
            </app-form-field>
            <app-form-field label="Last Name" fieldId="bsLastName" [required]="true" [control]="bootstrapForm.controls.lastName">
              <input id="bsLastName" type="text" pInputText formControlName="lastName" class="w-full" />
            </app-form-field>
          </div>

          <app-form-field label="Work Email" fieldId="bsEmail" [required]="true" [control]="bootstrapForm.controls.email">
            <input id="bsEmail" type="email" pInputText formControlName="email" class="w-full" placeholder="superadmin@collegeerp.edu" />
          </app-form-field>

          <app-form-field label="Password" fieldId="bsPassword" [required]="true" [control]="bootstrapForm.controls.password">
            <p-password inputId="bsPassword" formControlName="password" [feedback]="false" [toggleMask]="true" styleClass="w-full" inputStyleClass="w-full" />
          </app-form-field>

          <app-password-strength [password]="bootstrapForm.controls.password.value" />

          <p-button type="submit" label="Create Super Admin & Sign In" icon="pi pi-shield" styleClass="w-full" [loading]="submitting()" />
        </form>
      </div>
    } @else {
      <div class="space-y-6">
        <!-- Centered ERP Institutional Shield Header -->
        <div class="text-center space-y-2">
          <div class="inline-flex items-center justify-center w-14 h-14 rounded-2xl bg-white/15 backdrop-blur-md border border-white/25 shadow-lg">
            <span
              class="w-10 h-10 rounded-xl flex items-center justify-center text-white shadow-inner"
              style="background: var(--gradient-brand);"
            >
              <i class="pi pi-graduation-cap text-lg" aria-hidden="true"></i>
            </span>
          </div>
          <div class="text-xs font-bold uppercase tracking-[0.18em] text-teal-200">
            Intelligent Enterprise Resource Planning
          </div>
        </div>

        <!-- 6 Elevated ERP Portal Role Launcher Tiles -->
        <section aria-label="Select ERP Login Portal" class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-3.5">
          @for (tile of portalTiles; track tile.id) {
            <button
              type="button"
              (click)="selectPortal(tile)"
              [attr.aria-pressed]="selectedPortal().id === tile.id"
              class="portal-tile group text-center rounded-xl p-4 sm:p-5 bg-[var(--surface-card)] text-[var(--text-primary)] border-2 cursor-pointer flex flex-col items-center justify-center gap-2.5 shadow-lg focus-visible:outline-none"
              [class]="
                selectedPortal().id === tile.id
                  ? 'border-amber-400 ring-2 ring-amber-400/35'
                  : 'border-white/70 dark:border-slate-700/70 hover:border-teal-400'
              "
            >
              <span
                class="w-13 h-13 rounded-2xl flex items-center justify-center shadow-xs transition-transform group-hover:scale-105"
                [style.background]="tile.badgeBg"
                [style.color]="tile.badgeText"
                aria-hidden="true"
              >
                <i [class]="tile.icon + ' text-xl'"></i>
              </span>
              <div class="space-y-0.5">
                <div class="text-xs sm:text-[13px] font-bold tracking-tight text-[var(--text-primary)]">
                  {{ tile.label }}
                </div>
                <div class="text-[10px] text-[var(--text-muted)] line-clamp-1">
                  {{ tile.subtitle }}
                </div>
              </div>
            </button>
          }
        </section>

        <!-- Focused ERP Sign-In Card -->
        <div class="max-w-md mx-auto surface-card relative overflow-hidden p-6 sm:p-7 shadow-2xl space-y-5">
          <div
            class="pointer-events-none absolute inset-x-0 top-0 h-1"
            style="background: var(--gradient-brand);"
            aria-hidden="true"
          ></div>

          <div class="space-y-1.5">
            <div class="flex items-center justify-between gap-2 flex-wrap">
              <span
                class="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded text-[11px] font-bold bg-[var(--tint-violet-bg)] text-[var(--tint-violet-text)] border border-[var(--tint-violet-border)]"
              >
                <i [class]="selectedPortal().icon + ' text-[10px]'" aria-hidden="true"></i>
                <span>{{ selectedPortal().label }}</span>
              </span>
              <span class="inline-flex items-center gap-1 text-[11px] text-[var(--text-muted)] font-medium">
                <i class="pi pi-lock text-[10px]" aria-hidden="true"></i>
                Cookie Session
              </span>
            </div>

            <h1 class="text-xl sm:text-2xl font-bold tracking-tight text-[var(--text-primary)] m-0">
              Sign in to CollegeERP
            </h1>
            <p class="text-xs text-[var(--text-secondary)] m-0">
              {{ selectedPortal().subtitle }} &mdash; enter your institutional credentials to launch your workspace.
            </p>
          </div>

          @if (notice()) {
            <div class="p-3 rounded-lg border border-[var(--status-info-border)] bg-[var(--status-info-bg)] text-xs text-[var(--status-info-text)]" role="status">
              {{ notice() }}
            </div>
          }

          @if (error()) {
            <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)] space-y-1" role="alert">
              <div class="font-semibold">{{ error()!.title }}</div>
              <div>{{ error()!.detail }}</div>
            </div>
          }

          @if (emailVerificationRequired()) {
            <div class="p-3 rounded-lg border border-[var(--status-warning-border)] bg-[var(--status-warning-bg)] text-xs space-y-2">
              <div class="font-medium text-[var(--status-warning-text)]">Email verification required before sign-in.</div>
              <p-button
                label="Resend Verification Email"
                icon="pi pi-envelope"
                size="small"
                severity="warn"
                [outlined]="true"
                [loading]="resending()"
                (onClick)="resendVerification()"
              />
            </div>
          }

          <form [formGroup]="loginForm" (ngSubmit)="submitLogin()" class="space-y-3.5">
            <app-form-field label="User ID / Email Address" fieldId="loginEmail" [required]="true" [control]="loginForm.controls.email">
              <input id="loginEmail" type="email" pInputText appAutoFocus formControlName="email" class="w-full" autocomplete="email" placeholder="you@college.edu" />
            </app-form-field>

            <app-form-field label="Password" fieldId="loginPassword" [required]="true" [control]="loginForm.controls.password">
              <p-password
                inputId="loginPassword"
                formControlName="password"
                [feedback]="false"
                [toggleMask]="true"
                styleClass="w-full"
                inputStyleClass="w-full"
                autocomplete="current-password"
              />
            </app-form-field>

            <div class="flex items-center justify-between text-xs">
              <div class="flex items-center gap-2 text-[var(--text-secondary)]">
                <p-checkbox formControlName="rememberMe" [binary]="true" inputId="rememberMe" />
                <label for="rememberMe" class="cursor-pointer">Keep me signed in</label>
              </div>
              <a routerLink="/auth/forgot-password" class="text-[var(--text-brand)] hover:underline no-underline font-semibold">
                Forgot password?
              </a>
            </div>

            <p-button type="submit" [label]="'Sign In to ' + selectedPortal().label" icon="pi pi-sign-in" styleClass="w-full" [loading]="submitting()" />
          </form>

          @if (externalProviders().length > 0) {
            <div class="pt-3 border-t border-[var(--border-subtle)] space-y-2">
              <p class="text-[11px] uppercase tracking-wider text-center text-[var(--text-muted)] m-0">
                Or continue with SSO
              </p>
              <div class="grid grid-cols-1 gap-2">
                @for (provider of externalProviders(); track provider.scheme) {
                  <p-button
                    type="button"
                    [label]="'Continue with ' + provider.displayName"
                    icon="pi pi-globe"
                    severity="secondary"
                    [outlined]="true"
                    styleClass="w-full"
                    (onClick)="startExternalLogin(provider.scheme)"
                  />
                }
              </div>
            </div>
          }

          <div class="pt-2.5 border-t border-[var(--border-subtle)] flex flex-wrap items-center justify-between gap-2 text-[11px] text-[var(--text-secondary)]">
            <a routerLink="/auth/accept-invitation" class="text-[var(--text-brand)] font-semibold no-underline hover:underline">
              Accept Invitation
            </a>
            <a routerLink="/auth/register-college" class="text-[var(--text-brand)] font-semibold no-underline hover:underline">
              Onboard New College
            </a>
            @if (selectedPortal().id === 'exam') {
              <a routerLink="/verify-hall-ticket" class="text-[var(--text-brand)] font-semibold no-underline hover:underline">
                Verify Hall Ticket
              </a>
            }
          </div>
        </div>

        <!-- Centered Institutional Welcome Footer -->
        <div class="text-center text-white/90 text-xs space-y-0.5">
          <div class="font-semibold text-white">Welcome To CollegeERP</div>
          <div class="text-white/75">Multi-College Intelligent Institute Automation System</div>
        </div>
      </div>
    }
  `
})
export class LoginPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly authApi = inject(AuthApiService);
  private readonly authService = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly portalTiles: ErpPortalTile[] = [
    {
      id: 'student',
      label: 'Students Login',
      subtitle: 'Student Portal & Fees',
      icon: 'pi pi-user',
      badgeBg: '#eef2ff',
      badgeText: '#4338ca',
      targetRoute: '/students/portal',
      requiredPermission: 'students.portal'
    },
    {
      id: 'employee',
      label: 'Employees Login',
      subtitle: 'Faculty & Staff Desk',
      icon: 'pi pi-briefcase',
      badgeBg: '#fff1f2',
      badgeText: '#be123c',
      targetRoute: '/faculty/portal',
      requiredPermission: 'faculty.portal'
    },
    {
      id: 'parent',
      label: 'Parents Login',
      subtitle: 'Ward Progress & Dues',
      icon: 'pi pi-users',
      badgeBg: '#ecfdf5',
      badgeText: '#047857',
      targetRoute: '/services/parent-portal',
      requiredPermission: 'parent.portal'
    },
    {
      id: 'admin',
      label: 'College Admin',
      subtitle: 'Campus & Academics ERP',
      icon: 'pi pi-building',
      badgeBg: '#fffbeb',
      badgeText: '#b45309',
      targetRoute: '/admin/overview',
      requiredPermission: 'admin.structure.read'
    },
    {
      id: 'superadmin',
      label: 'Super Login',
      subtitle: 'Multi-College Control',
      icon: 'pi pi-shield',
      badgeBg: '#f5f3ff',
      badgeText: '#6d28d9',
      targetRoute: '/saas/dashboard',
      requiredPermission: 'colleges.read'
    },
    {
      id: 'exam',
      label: 'Online Exam',
      subtitle: 'Exams, Results & Tickets',
      icon: 'pi pi-desktop',
      badgeBg: '#ecfeff',
      badgeText: '#0e7490',
      targetRoute: '/exams/grade-cards',
      requiredPermission: 'exams.self'
    }
  ];

  protected readonly selectedPortal = signal<ErpPortalTile>(this.portalTiles[3]);

  protected readonly checkingBootstrap = signal(true);
  protected readonly requiresBootstrap = signal(false);
  protected readonly submitting = signal(false);
  protected readonly resending = signal(false);
  protected readonly emailVerificationRequired = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly externalProviders = signal<ExternalProvider[]>([]);

  protected readonly loginForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
    rememberMe: [false]
  });

  protected readonly bootstrapForm = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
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
    const reason = this.route.snapshot.queryParamMap.get('reason');
    const oauthError = this.route.snapshot.queryParamMap.get('error');
    const portalParam = this.route.snapshot.queryParamMap.get('portal');

    if (portalParam) {
      const match = this.portalTiles.find((t) => t.id === portalParam.toLowerCase());
      if (match) this.selectedPortal.set(match);
    }

    if (reason === 'session_expired') {
      this.notice.set('Your session expired or was revoked. Please sign in again.');
    } else if (oauthError) {
      this.notice.set(`External sign-in did not complete (${oauthError}).`);
    }

    this.authApi.ensureCsrfToken().subscribe();
    this.authApi.getBootstrapStatus().subscribe({
      next: (status) => {
        this.requiresBootstrap.set(status.requiresBootstrap);
        this.checkingBootstrap.set(false);
      },
      error: () => {
        this.checkingBootstrap.set(false);
      }
    });

    this.authApi.getExternalProviders().subscribe({
      next: (providers) => this.externalProviders.set(providers),
      error: () => this.externalProviders.set([])
    });
  }

  protected selectPortal(tile: ErpPortalTile): void {
    this.selectedPortal.set(tile);
    if (typeof document !== 'undefined') {
      document.getElementById('loginEmail')?.focus();
    }
  }

  protected submitBootstrap(): void {
    this.bootstrapForm.markAllAsTouched();
    if (this.bootstrapForm.invalid) return;

    this.submitting.set(true);
    this.error.set(null);

    this.authApi.bootstrapSuperAdmin(this.bootstrapForm.getRawValue()).subscribe({
      next: (user) => {
        this.authService.setAuthenticatedUser(user);
        this.submitting.set(false);
        this.notifications.success('Platform Initialized', `Welcome, ${user.displayName}!`);
        void this.router.navigateByUrl('/overview');
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.submitting.set(false);
      }
    });
  }

  protected submitLogin(): void {
    this.loginForm.markAllAsTouched();
    if (this.loginForm.invalid) return;

    this.submitting.set(true);
    this.error.set(null);
    this.emailVerificationRequired.set(false);

    this.authApi.login(this.loginForm.getRawValue()).subscribe({
      next: (res) => {
        this.submitting.set(false);
        if (res.requiresMfa) {
          this.notifications.info('MFA Required', 'Enter your 6-digit authenticator code.');
          const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
          void this.router.navigate(['/auth/mfa'], {
            queryParams: returnUrl ? { returnUrl } : undefined
          });
          return;
        }

        if (res.isLockedOut) {
          this.error.set({
            status: 423,
            title: 'Account Locked',
            detail: res.message ?? 'Your account is temporarily locked.',
            validationErrors: {}
          });
          return;
        }

        if (res.requiresEmailConfirmation) {
          this.emailVerificationRequired.set(true);
          return;
        }

        if (res.succeeded && res.user) {
          this.authService.setAuthenticatedUser(res.user);
          this.notifications.success('Signed In', `Welcome back, ${res.user.displayName}.`);

          const explicitReturnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
          if (explicitReturnUrl) {
            void this.router.navigateByUrl(explicitReturnUrl);
            return;
          }

          const portal = this.selectedPortal();
          const hasPortalPerm = !portal.requiredPermission || this.authService.hasPermission(portal.requiredPermission);
          void this.router.navigateByUrl(hasPortalPerm ? portal.targetRoute : '/overview');
        }
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.submitting.set(false);
      }
    });
  }

  protected resendVerification(): void {
    const email = this.loginForm.controls.email.value.trim();
    if (!email) return;

    this.resending.set(true);
    this.authApi.resendVerification(email).subscribe({
      next: () => {
        this.resending.set(false);
        this.notifications.success('Verification Sent', 'Check your inbox (or Development logs) for the verification link.');
      },
      error: (err: ApiError) => {
        this.resending.set(false);
        this.error.set(err);
      }
    });
  }

  protected startExternalLogin(scheme: string): void {
    if (typeof window !== 'undefined') {
      window.location.href = `/api/v1/auth/external-login/${encodeURIComponent(scheme)}`;
    }
  }
}
