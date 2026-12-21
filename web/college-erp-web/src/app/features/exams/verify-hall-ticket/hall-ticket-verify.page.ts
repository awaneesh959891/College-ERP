import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { ExamsApiService } from '@core/exams/exams-api.service';
import { PublicHallTicketVerificationDto } from '@core/exams/exams.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { AutoFocusDirective } from '@shared/directives/auto-focus.directive';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { QrCodeSvgComponent } from '@shared/ui/qr-code/qr-code-svg.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-hall-ticket-verify-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    InputTextModule,
    AutoFocusDirective,
    PageHeaderComponent,
    QrCodeSvgComponent,
    StatusBadgeComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 max-w-4xl mx-auto p-4 sm:p-6 animate-fade-in">
      <app-page-header
        eyebrow="Public QR Examination Verification"
        title="Verify Examination Hall Ticket"
        subtitle="Scan the QR code or enter a Hall Ticket Number to verify candidate eligibility and authenticity."
        icon="pi pi-qrcode"
      />

      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
        <div class="flex flex-col sm:flex-row gap-3">
          <input
            pInputText
            appAutoFocus
            [(ngModel)]="ticketInput"
            placeholder="Enter Hall Ticket Number (e.g. GITM26-HT-2026-0001)"
            class="flex-1"
            (keyup.enter)="verifyTicket()"
          />
          <p-button label="Verify Hall Ticket" icon="pi pi-shield" [loading]="loading()" (onClick)="verifyTicket()" />
        </div>
      </div>

      @if (error(); as err) {
        <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.correlationId" (retry)="verifyTicket()" />
      } @else if (result(); as res) {
        <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 shadow-xs space-y-5">
          <div class="flex flex-wrap items-center justify-between gap-3 border-b border-[var(--border-subtle)] pb-4">
            <div>
              <p class="text-xs uppercase tracking-wider text-[var(--text-muted)] m-0">Examination Verification Result</p>
              <h2 class="text-lg font-semibold font-mono-code m-0 mt-1">{{ res.ticketNumber }}</h2>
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
                  <div class="text-xs text-[var(--text-muted)]">Candidate Details</div>
                  <div class="font-semibold">{{ res.studentName }}</div>
                  <div class="text-xs text-[var(--text-secondary)] font-mono-code">
                    ID: {{ res.studentIdNumber }}{{ res.rollNumber ? ' · Roll: ' + res.rollNumber : '' }}
                  </div>
                  <div class="text-xs text-[var(--text-secondary)]">{{ res.courseName }} · {{ res.semesterName }}</div>
                </div>
                <div class="rounded-xl bg-[var(--surface-subtle)] p-4 space-y-1">
                  <div class="text-xs text-[var(--text-muted)]">Examination &amp; Issuance</div>
                  <div class="font-semibold">{{ res.examCycleName }}</div>
                  <div class="text-xs text-[var(--text-secondary)]">
                    {{ res.institutionName }} · {{ res.examSessionLabel }}
                  </div>
                  <div class="text-xs text-[var(--text-secondary)]">
                    Version {{ res.documentVersion }} · Issued {{ res.issuedAtUtc | date: 'mediumDate' }} · {{ res.scheduledPapersCount }} Paper(s)
                  </div>
                  <div class="font-mono-code text-[11px] text-[var(--text-muted)]">
                    Ref: {{ res.verificationReference }}
                  </div>
                </div>
              </div>
              <app-qr-code-svg
                [value]="buildVerifyUrl(res.ticketNumber)"
                [displayValue]="res.ticketNumber"
                [size]="132"
              />
            </div>
          }
        </div>
      } @else {
        <app-empty-state
          title="Scan Hall Ticket QR or enter Ticket Number"
          description="Verify examination admit card validity, eligibility status, and document version against official institutional records."
          icon="pi pi-qrcode"
        />
      }
    </div>
  `
})
export class HallTicketVerifyPage implements OnInit {
  private readonly api = inject(ExamsApiService);
  private readonly route = inject(ActivatedRoute);

  protected ticketInput = '';
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly result = signal<PublicHallTicketVerificationDto | null>(null);

  ngOnInit(): void {
    const paramTicket = this.route.snapshot.paramMap.get('ticketNumber');
    if (paramTicket) {
      this.ticketInput = paramTicket;
      void this.verifyTicket();
    }
  }

  protected buildVerifyUrl(ticketNumber: string): string {
    const origin = typeof window !== 'undefined' ? window.location.origin : '';
    return `${origin}/verify-hall-ticket/${encodeURIComponent(ticketNumber)}`;
  }

  async verifyTicket(): Promise<void> {
    const num = this.ticketInput.trim();
    if (!num) return;
    this.loading.set(true);
    this.error.set(null);
    try {
      this.result.set(await firstValueFrom(this.api.verifyHallTicketPublic(num)));
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }
}
