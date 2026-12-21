import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ServicesPortalApiService } from '@core/services-portal/services-portal-api.service';
import { PublicCertificateVerificationDto } from '@core/services-portal/services-portal.models';
import { AutoFocusDirective } from '@shared/directives/auto-focus.directive';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { QrCodeSvgComponent } from '@shared/ui/qr-code/qr-code-svg.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-certificate-verify-page',
  standalone: true,
  imports: [CommonModule, FormsModule, ButtonModule, InputTextModule, AutoFocusDirective, PageHeaderComponent, QrCodeSvgComponent, StatusBadgeComponent, EmptyStateComponent, ErrorStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 max-w-4xl mx-auto animate-fade-in">
      <app-page-header
        eyebrow="Public QR Verification"
        title="Verify Official Student Certificate"
        subtitle="Validate Bonafide, Transfer, Migration, and No-Dues certificates using the QR verification code."
        icon="pi pi-qrcode"
      />

      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
        <div class="flex flex-col sm:flex-row gap-3">
          <input
            pInputText
            appAutoFocus
            [(ngModel)]="codeInput"
            placeholder="Enter QR Verification Code (e.g. CERT-2026-001)"
            class="flex-1"
            (keyup.enter)="verifyCode()"
          />
          <p-button label="Verify Authenticity" icon="pi pi-shield" [loading]="loading()" (onClick)="verifyCode()" />
        </div>
      </div>

      @if (error(); as err) {
        <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.correlationId" (retry)="verifyCode()" />
      } @else if (result(); as res) {
        <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 shadow-xs space-y-5">
          <div class="flex flex-wrap items-center justify-between gap-3 border-b border-[var(--border-subtle)] pb-4">
            <div>
              <p class="text-xs uppercase tracking-wider text-[var(--text-muted)] m-0">Verification Result</p>
              <h2 class="text-lg font-semibold m-0 mt-1">{{ res.certificateNumber ?? res.verificationCode }}</h2>
            </div>
            <app-status-badge [label]="res.statusLabel" [tone]="res.isValid ? 'success' : 'danger'" />
          </div>

          <p class="text-sm m-0" [class]="res.isValid ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-rose-600 dark:text-rose-400 font-medium'">
            {{ res.verificationMessage }}
          </p>

          @if (res.found) {
            <div class="flex flex-col md:flex-row gap-5 items-start">
              <div class="flex-1 grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm w-full">
                <div class="rounded-xl bg-[var(--surface-subtle)] p-4 space-y-1">
                  <div class="text-xs text-[var(--text-muted)]">Student &amp; Registration</div>
                  <div class="font-semibold">{{ res.studentFullName }} ({{ res.studentIdNumber }})</div>
                  <div class="text-xs text-[var(--text-secondary)]">{{ res.courseName }} &bull; {{ res.collegeName }}</div>
                </div>
                <div class="rounded-xl bg-[var(--surface-subtle)] p-4 space-y-1">
                  <div class="text-xs text-[var(--text-muted)]">Document &amp; Signature</div>
                  <div class="font-semibold">{{ res.certificateType }}</div>
                  <div class="text-xs text-[var(--text-secondary)]">Issued by {{ res.issuedBy }} on {{ res.issuedAtUtc | date: 'mediumDate' }}</div>
                  <div class="font-mono-code text-[11px] text-[var(--text-muted)] truncate">SHA-256: {{ res.digitalSignatureHash }}</div>
                </div>
                @if (res.summaryText) {
                  <div class="sm:col-span-2 rounded-xl border border-[var(--border-subtle)] p-4 text-sm text-[var(--text-secondary)]">
                    {{ res.summaryText }}
                  </div>
                }
              </div>
              <app-qr-code-svg
                [value]="buildVerifyUrl(res.verificationCode ?? codeInput)"
                [displayValue]="res.verificationCode ?? codeInput"
                [size]="132"
              />
            </div>
          }
        </div>
      } @else {
        <app-empty-state
          title="Scan QR code or enter verification ID"
          description="Official certificates issued through CollegeERP include a QR verification code and SHA-256 signature."
          icon="pi pi-qrcode"
        />
      }
    </div>
  `
})
export class CertificateVerifyPage implements OnInit {
  private readonly api = inject(ServicesPortalApiService);
  private readonly route = inject(ActivatedRoute);

  protected codeInput = '';
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly result = signal<PublicCertificateVerificationDto | null>(null);

  ngOnInit(): void {
    const paramCode = this.route.snapshot.paramMap.get('code');
    if (paramCode) {
      this.codeInput = paramCode;
      void this.verifyCode();
    }
  }

  protected buildVerifyUrl(code: string): string {
    const origin = typeof window !== 'undefined' ? window.location.origin : '';
    return `${origin}/verify-certificate/${encodeURIComponent(code)}`;
  }

  protected async verifyCode(): Promise<void> {
    if (!this.codeInput.trim()) return;
    this.loading.set(true);
    this.error.set(null);
    try {
      this.result.set(await firstValueFrom(this.api.verifyCertificateByCode(this.codeInput.trim())));
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }
}
