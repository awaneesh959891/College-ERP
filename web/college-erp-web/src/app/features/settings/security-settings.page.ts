import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { TabsModule } from 'primeng/tabs';
import { LoginHistoryEntry, MfaSetup, UserSession } from '@core/auth/auth.models';
import { AuthService } from '@core/auth/auth.service';
import { ProfileApiService } from '@core/auth/profile-api.service';
import { ApiError } from '@core/models/api-error.model';
import { ConfirmDialogService } from '@core/services/confirm-dialog.service';
import { NotificationService } from '@core/services/notification.service';
import { DataTableColumn, DataTableComponent, DataTableQueryChange } from '@shared/ui/data-table/data-table.component';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { PasswordStrengthComponent } from '@shared/ui/password-strength/password-strength.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-security-settings-page',
  standalone: true,
  imports: [
    CommonModule,
    DatePipe,
    ReactiveFormsModule,
    ButtonModule,
    InputTextModule,
    PasswordModule,
    TabsModule,
    PageHeaderComponent,
    FormFieldComponent,
    PasswordStrengthComponent,
    StatusBadgeComponent,
    DataTableComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <app-page-header
        eyebrow="Account Security"
        title="Security Settings"
        subtitle="Manage your password, multi-factor authentication, active device sessions, and personal sign-in activity."
      />

      <p-tabs value="0">
        <p-tablist>
          <p-tab value="0">Password &amp; MFA</p-tab>
          <p-tab value="1">Active Sessions &amp; Devices</p-tab>
          <p-tab value="2">Personal Login History</p-tab>
        </p-tablist>

        <p-tabpanels>
          <p-tabpanel value="0">
            <div class="grid grid-cols-1 xl:grid-cols-2 gap-6 pt-2">
              <section class="surface-card p-6 space-y-4">
                <div>
                  <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">Change Password</h2>
                  <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
                    Changing your password revokes all other active sessions.
                  </p>
                </div>

                @if (pwError()) {
                  <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
                    {{ pwError()!.detail }}
                  </div>
                }

                <form [formGroup]="passwordForm" (ngSubmit)="changePassword()" class="space-y-4">
                  <app-form-field label="Current Password" fieldId="secCurPw" [required]="true" [control]="passwordForm.controls.currentPassword">
                    <p-password inputId="secCurPw" formControlName="currentPassword" [feedback]="false" [toggleMask]="true" styleClass="w-full" inputStyleClass="w-full" />
                  </app-form-field>

                  <app-form-field label="New Password" fieldId="secNewPw" [required]="true" [control]="passwordForm.controls.newPassword" [serverError]="pwError()?.validationErrors?.['newPassword']?.[0] ?? null">
                    <p-password inputId="secNewPw" formControlName="newPassword" [feedback]="false" [toggleMask]="true" styleClass="w-full" inputStyleClass="w-full" />
                  </app-form-field>

                  <app-password-strength [password]="passwordForm.controls.newPassword.value" />

                  <p-button type="submit" label="Update Password" icon="pi pi-key" size="small" [loading]="changingPw()" />
                </form>
              </section>

              <section class="surface-card p-6 space-y-4">
                <div class="flex items-start justify-between gap-2">
                  <div>
                    <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">
                      Authenticator App (TOTP MFA)
                    </h2>
                    <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
                      Protect your account with a 6-digit rotating verification code.
                    </p>
                  </div>
                  <app-status-badge
                    [label]="mfaEnabled() ? 'Enabled' : 'Disabled'"
                    [tone]="mfaEnabled() ? 'success' : 'warning'"
                  />
                </div>

                @if (mfaError()) {
                  <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
                    {{ mfaError()!.detail }}
                  </div>
                }

                @if (!mfaEnabled()) {
                  @if (!mfaSetup()) {
                    <p-button
                      label="Set Up Authenticator App"
                      icon="pi pi-qrcode"
                      size="small"
                      [loading]="loadingMfa()"
                      (onClick)="startMfaSetup(false)"
                    />
                  } @else {
                    <div class="p-4 rounded-lg bg-[var(--surface-muted)] border border-[var(--border-subtle)] space-y-2 text-xs">
                      <div class="font-semibold text-[var(--text-primary)]">1. Add account to your Authenticator app</div>
                      <div>Manual Secret Key:</div>
                      <div class="font-mono-code text-sm font-semibold text-[var(--text-brand)] select-all">
                        {{ mfaSetup()!.formattedKey }}
                      </div>
                      <div class="text-[var(--text-muted)] break-all">
                        OTPAuth URI: {{ mfaSetup()!.authenticatorUri }}
                      </div>
                    </div>

                    <form [formGroup]="enableMfaForm" (ngSubmit)="enableMfa()" class="space-y-3">
                      <app-form-field label="6-Digit Verification Code" fieldId="mfaSetupCode" [required]="true" [control]="enableMfaForm.controls.verificationCode">
                        <input id="mfaSetupCode" type="text" pInputText formControlName="verificationCode" class="w-full font-mono-code" placeholder="123456" />
                      </app-form-field>
                      <div class="flex gap-2">
                        <p-button type="submit" label="Verify & Enable MFA" icon="pi pi-check" size="small" [loading]="loadingMfa()" />
                        <p-button type="button" label="Regenerate Key" size="small" severity="secondary" [outlined]="true" (onClick)="startMfaSetup(true)" />
                      </div>
                    </form>
                  }
                } @else {
                  <div class="space-y-4">
                    <div class="flex flex-wrap gap-2">
                      <p-button
                        label="Regenerate Recovery Codes"
                        icon="pi pi-refresh"
                        size="small"
                        severity="secondary"
                        [outlined]="true"
                        [loading]="loadingMfa()"
                        (onClick)="regenerateCodes()"
                      />
                    </div>

                    <form [formGroup]="disableMfaForm" (ngSubmit)="disableMfa()" class="pt-3 border-t border-[var(--border-subtle)] space-y-3">
                      <app-form-field label="Confirm Password to Disable MFA" fieldId="disableMfaPw" [required]="true" [control]="disableMfaForm.controls.currentPassword">
                        <p-password inputId="disableMfaPw" formControlName="currentPassword" [feedback]="false" [toggleMask]="true" styleClass="w-full" inputStyleClass="w-full" />
                      </app-form-field>
                      <p-button type="submit" label="Disable MFA" icon="pi pi-times" size="small" severity="danger" [outlined]="true" [loading]="loadingMfa()" />
                    </form>
                  </div>
                }

                @if (recoveryCodes().length > 0) {
                  <div class="p-4 rounded-lg border border-[var(--status-warning-border)] bg-[var(--status-warning-bg)] space-y-2">
                    <div class="text-xs font-semibold text-[var(--status-warning-text)]">
                      Save these one-time backup recovery codes now (shown once):
                    </div>
                    <div class="grid grid-cols-2 gap-1.5 font-mono-code text-xs text-[var(--text-primary)]">
                      @for (code of recoveryCodes(); track code) {
                        <span class="px-2 py-1 rounded bg-[var(--surface-card)] border border-[var(--border-subtle)]">{{ code }}</span>
                      }
                    </div>
                  </div>
                }
              </section>
            </div>
          </p-tabpanel>

          <p-tabpanel value="1">
            <div class="pt-2 space-y-4">
              <app-data-table
                title="Active Devices & Sessions"
                subtitle="Revoking a session immediately invalidates its authentication cookie on the server."
                [columns]="sessionColumns"
                [rows]="sessionRows()"
                [loading]="loadingSessions()"
                [paginator]="false"
                emptyTitle="No active sessions"
                emptyDescription="Your active authenticated sessions appear here."
              >
                <div table-actions>
                  <p-button
                    label="Sign Out Other Devices"
                    icon="pi pi-sign-out"
                    size="small"
                    severity="danger"
                    [outlined]="true"
                    (onClick)="revokeOthers()"
                  />
                </div>
                <ng-template #rowTemplate let-session>
                  <td class="py-3 text-sm">
                    <div class="font-medium text-[var(--text-primary)] flex items-center gap-2">
                      <span>{{ session.deviceName }}</span>
                      @if (session.isCurrentSession) {
                        <app-status-badge label="Current" tone="success" />
                      }
                    </div>
                    <div class="text-xs text-[var(--text-muted)] truncate max-w-xs">{{ session.userAgent }}</div>
                  </td>
                  <td class="py-3 text-xs font-mono-code text-[var(--text-secondary)]">{{ session.ipAddress }}</td>
                  <td class="py-3 text-xs text-[var(--text-secondary)]">{{ session.lastActivityAtUtc | date: 'short' }}</td>
                  <td class="py-3 text-xs text-[var(--text-secondary)]">{{ session.expiresAtUtc | date: 'short' }}</td>
                  <td class="py-3 text-right">
                    <p-button
                      label="Revoke"
                      icon="pi pi-ban"
                      size="small"
                      severity="danger"
                      [text]="true"
                      (onClick)="revokeSession(session)"
                    />
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <p-tabpanel value="2">
            <div class="pt-2">
              <app-data-table
                title="Personal Login History"
                subtitle="Recent sign-in attempts, IP addresses, and suspicious activity alerts"
                [columns]="historyColumns"
                [rows]="historyRows()"
                [lazy]="true"
                [totalRecords]="historyTotal()"
                [pageSize]="10"
                [loading]="loadingHistory()"
                (queryChange)="loadMyHistory($event)"
              >
                <ng-template #rowTemplate let-entry>
                  <td class="py-3 text-xs text-[var(--text-secondary)]">{{ entry.occurredAtUtc | date: 'medium' }}</td>
                  <td class="py-3">
                    <app-status-badge
                      [label]="entry.succeeded ? 'Succeeded' : 'Failed'"
                      [tone]="entry.succeeded ? 'success' : 'danger'"
                    />
                  </td>
                  <td class="py-3 text-xs font-mono-code text-[var(--text-secondary)]">{{ entry.ipAddress }}</td>
                  <td class="py-3 text-xs text-[var(--text-secondary)]">
                    @if (entry.isSuspicious) {
                      <app-status-badge [label]="entry.suspiciousReason || 'Suspicious'" tone="warning" />
                    } @else {
                      <span>{{ entry.failureReason || 'Normal' }}</span>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>
    </div>
  `
})
export class SecuritySettingsPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly profileApi = inject(ProfileApiService);
  private readonly authService = inject(AuthService);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly notifications = inject(NotificationService);

  protected readonly changingPw = signal(false);
  protected readonly pwError = signal<ApiError | null>(null);
  protected readonly loadingMfa = signal(false);
  protected readonly mfaError = signal<ApiError | null>(null);
  protected readonly mfaSetup = signal<MfaSetup | null>(null);
  protected readonly recoveryCodes = signal<string[]>([]);
  protected readonly loadingSessions = signal(true);
  protected readonly sessions = signal<UserSession[]>([]);
  protected readonly loadingHistory = signal(false);
  protected readonly history = signal<LoginHistoryEntry[]>([]);
  protected readonly historyTotal = signal(0);

  protected readonly mfaEnabled = computed(() => this.authService.user()?.mfaEnabled ?? false);
  protected readonly sessionRows = computed(() => this.sessions() as unknown as Record<string, unknown>[]);
  protected readonly historyRows = computed(() => this.history() as unknown as Record<string, unknown>[]);

  protected readonly sessionColumns: DataTableColumn[] = [
    { field: 'deviceName', header: 'Device & Browser' },
    { field: 'ipAddress', header: 'IP Address' },
    { field: 'lastActivityAtUtc', header: 'Last Active' },
    { field: 'expiresAtUtc', header: 'Expires' },
    { field: 'id', header: 'Action', align: 'right' }
  ];

  protected readonly historyColumns: DataTableColumn[] = [
    { field: 'occurredAtUtc', header: 'Timestamp' },
    { field: 'succeeded', header: 'Outcome' },
    { field: 'ipAddress', header: 'IP Address' },
    { field: 'suspiciousReason', header: 'Security Notes' }
  ];

  protected readonly passwordForm = this.fb.nonNullable.group({
    currentPassword: ['', [Validators.required]],
    newPassword: [
      '',
      [
        Validators.required,
        Validators.minLength(12),
        Validators.pattern(/(?=.*[A-Z])(?=.*[a-z])(?=.*[0-9])(?=.*[^a-zA-Z0-9])/)
      ]
    ]
  });

  protected readonly enableMfaForm = this.fb.nonNullable.group({
    verificationCode: ['', [Validators.required, Validators.minLength(6)]]
  });

  protected readonly disableMfaForm = this.fb.nonNullable.group({
    currentPassword: ['', [Validators.required]]
  });

  ngOnInit(): void {
    this.loadSessions();
  }

  protected changePassword(): void {
    this.passwordForm.markAllAsTouched();
    if (this.passwordForm.invalid) return;

    this.changingPw.set(true);
    this.pwError.set(null);

    this.profileApi.changePassword(this.passwordForm.getRawValue()).subscribe({
      next: () => {
        this.changingPw.set(false);
        this.passwordForm.reset();
        this.notifications.success('Password Changed', 'Other active sessions were revoked.');
        this.loadSessions();
      },
      error: (err: ApiError) => {
        this.pwError.set(err);
        this.changingPw.set(false);
      }
    });
  }

  protected startMfaSetup(resetKey: boolean): void {
    this.loadingMfa.set(true);
    this.mfaError.set(null);

    this.profileApi.getMfaSetup(resetKey).subscribe({
      next: (setup) => {
        this.mfaSetup.set(setup);
        this.loadingMfa.set(false);
      },
      error: (err: ApiError) => {
        this.mfaError.set(err);
        this.loadingMfa.set(false);
      }
    });
  }

  protected enableMfa(): void {
    this.enableMfaForm.markAllAsTouched();
    if (this.enableMfaForm.invalid) return;

    this.loadingMfa.set(true);
    this.mfaError.set(null);

    this.profileApi.enableMfa(this.enableMfaForm.controls.verificationCode.value).subscribe({
      next: async (codes) => {
        this.recoveryCodes.set(codes.recoveryCodes);
        this.mfaSetup.set(null);
        this.enableMfaForm.reset();
        await this.authService.refreshCurrentUser();
        this.loadingMfa.set(false);
        this.notifications.success('MFA Enabled', 'Store your backup recovery codes in a safe place.');
      },
      error: (err: ApiError) => {
        this.mfaError.set(err);
        this.loadingMfa.set(false);
      }
    });
  }

  protected disableMfa(): void {
    this.disableMfaForm.markAllAsTouched();
    if (this.disableMfaForm.invalid) return;

    this.loadingMfa.set(true);
    this.mfaError.set(null);

    this.profileApi.disableMfa(this.disableMfaForm.controls.currentPassword.value).subscribe({
      next: async () => {
        this.recoveryCodes.set([]);
        this.disableMfaForm.reset();
        await this.authService.refreshCurrentUser();
        this.loadingMfa.set(false);
        this.notifications.info('MFA Disabled', 'Two-factor authentication has been turned off.');
      },
      error: (err: ApiError) => {
        this.mfaError.set(err);
        this.loadingMfa.set(false);
      }
    });
  }

  protected regenerateCodes(): void {
    this.loadingMfa.set(true);
    this.profileApi.regenerateRecoveryCodes().subscribe({
      next: (res) => {
        this.recoveryCodes.set(res.recoveryCodes);
        this.loadingMfa.set(false);
        this.notifications.success('Recovery Codes Regenerated', 'Previous unused codes are no longer valid.');
      },
      error: (err: ApiError) => {
        this.mfaError.set(err);
        this.loadingMfa.set(false);
      }
    });
  }

  protected loadSessions(): void {
    this.loadingSessions.set(true);
    this.profileApi.getSessions().subscribe({
      next: (items) => {
        this.sessions.set(items);
        this.loadingSessions.set(false);
      },
      error: () => this.loadingSessions.set(false)
    });
  }

  protected async revokeSession(session: UserSession): Promise<void> {
    const confirmed = await this.confirmDialog.confirm({
      header: 'Revoke Session',
      message: session.isCurrentSession
        ? 'Revoking your current session will sign you out immediately. Continue?'
        : `Sign out "${session.deviceName}" (${session.ipAddress})?`,
      severity: 'danger',
      acceptLabel: 'Revoke'
    });
    if (!confirmed) return;

    this.profileApi.revokeSession(session.id).subscribe({
      next: () => {
        if (session.isCurrentSession) {
          void this.authService.logout(true);
          return;
        }
        this.notifications.success('Session Revoked', 'Device session terminated.');
        this.loadSessions();
      }
    });
  }

  protected async revokeOthers(): Promise<void> {
    const confirmed = await this.confirmDialog.confirm({
      header: 'Sign Out All Other Devices',
      message: 'Every session except your current browser will be invalidated immediately.',
      severity: 'danger',
      acceptLabel: 'Revoke All Others'
    });
    if (!confirmed) return;

    this.profileApi.revokeOtherSessions().subscribe({
      next: () => {
        this.notifications.success('Sessions Revoked', 'All other active sessions were signed out.');
        this.loadSessions();
      }
    });
  }

  protected loadMyHistory(query: DataTableQueryChange): void {
    this.loadingHistory.set(true);
    this.profileApi.getMyLoginHistory(query).subscribe({
      next: (res) => {
        this.history.set(res.items);
        this.historyTotal.set(res.totalCount);
        this.loadingHistory.set(false);
      },
      error: () => this.loadingHistory.set(false)
    });
  }
}
