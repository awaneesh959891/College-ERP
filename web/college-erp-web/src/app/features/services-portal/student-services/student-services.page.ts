import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { ServicesPortalApiService } from '@core/services-portal/services-portal-api.service';
import {
  ApprovalStepDecision,
  GrievanceCategory,
  GrievancePriority,
  GrievanceStatus,
  HelpdeskTicketCategory,
  HelpdeskTicketDto,
  HelpdeskTicketStatus,
  ServiceApprovalAuditLogDto,
  ServiceApprovalChainDto,
  ServiceApprovalChainStepInput,
  ServiceRequestStatus,
  StudentGrievanceDto,
  StudentServiceRequestDto,
  StudentServicesSummaryDto,
  StudentServiceType,
  VerifiableCertificateDto
} from '@core/services-portal/services-portal.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { QrCodeSvgComponent } from '@shared/ui/qr-code/qr-code-svg.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-student-services-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    TextareaModule,
    CollegeContextBarComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    MetricCardComponent,
    PageHeaderComponent,
    QrCodeSvgComponent,
    SkeletonLoaderComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-fade-in">
      <app-page-header
        eyebrow="Campus Services & Governance"
        title="Student Services & Certificate Hub"
        subtitle="Bonafide, Transfer, Migration, No-Dues clearances, document verification, configurable multi-stage approvals, QR certificates, grievances, and helpdesk."
        icon="pi pi-file-check"
      >
        <div headerActions class="flex flex-wrap items-center gap-2">
          <a
            routerLink="/verify-certificate"
            class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-card)] hover:bg-[var(--surface-hover)] text-xs font-medium text-[var(--text-primary)] no-underline"
          >
            <i class="pi pi-qrcode text-xs"></i> Public QR Verify
          </a>
          <p-button label="New Request" icon="pi pi-plus" size="small" (onClick)="openRequestDialog()" />
          <p-button label="File Grievance" icon="pi pi-shield" size="small" [outlined]="true" (onClick)="grievanceDialogOpen = true" />
          <p-button label="Open Ticket" icon="pi pi-ticket" size="small" [outlined]="true" (onClick)="ticketDialogOpen = true" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      @if (error(); as err) {
        <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.traceId" (retry)="loadAll()" />
      } @else if (loading() && !summary()) {
        <app-skeleton-loader preset="kpi-grid" />
      } @else if (summary(); as s) {
        <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
          <app-metric-card
            label="Service Requests"
            [value]="'' + s.totalServiceRequests"
            [hint]="s.pendingApprovalRequests + ' awaiting approval'"
            icon="pi pi-inbox"
            badgeTone="info"
          />
          <app-metric-card
            label="QR Certificates Issued"
            [value]="'' + s.issuedCertificatesCount"
            [hint]="s.completedRequests + ' completed requests'"
            icon="pi pi-qrcode"
            badgeTone="success"
          />
          <app-metric-card
            label="Active Grievances"
            [value]="'' + s.openGrievancesCount"
            hint="Confidential & tracked SLA"
            icon="pi pi-exclamation-triangle"
            [badgeTone]="s.openGrievancesCount > 0 ? 'warning' : 'success'"
          />
          <app-metric-card
            label="Helpdesk Tickets"
            [value]="'' + s.openHelpdeskTicketsCount"
            hint="Open student support items"
            icon="pi pi-comments"
            badgeTone="neutral"
          />
        </div>

        <p-tabs [value]="activeTab()" (valueChange)="activeTab.set($any($event))">
          <p-tablist>
            <p-tab value="requests">Requests & Approvals ({{ requests().length }})</p-tab>
            <p-tab value="certificates">QR Certificates ({{ certificates().length }})</p-tab>
            <p-tab value="grievances">Grievances ({{ grievances().length }})</p-tab>
            <p-tab value="tickets">Helpdesk ({{ tickets().length }})</p-tab>
            <p-tab value="workflows">Approval Chains & Audit Logs</p-tab>
          </p-tablist>

          <p-tabpanels>
            <!-- Service Requests & Multi-Step Approval Stepper -->
            <p-tabpanel value="requests">
              <div class="pt-3 space-y-4">
                @if (requests().length === 0) {
                  <app-empty-state
                    title="No service requests yet"
                    description="Submit a Bonafide, Transfer, Migration, No-Dues clearance, or Document Verification request."
                  />
                } @else {
                  <div class="space-y-4">
                    @for (req of requests(); track req.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                        <div class="flex flex-wrap items-start justify-between gap-3">
                          <div>
                            <div class="flex items-center gap-2">
                              <span class="font-mono-code text-xs font-semibold text-[var(--brand-primary)]">{{ req.requestNumber }}</span>
                              <app-status-badge [label]="req.serviceType" tone="info" />
                              <app-status-badge [label]="req.status" [tone]="statusTone(req.status)" />
                              <app-status-badge [label]="'Doc: ' + req.verificationStatus" [tone]="docTone(req.verificationStatus)" />
                            </div>
                            <h3 class="text-sm font-semibold m-0 mt-1.5">{{ req.studentName }} ({{ req.studentIdNumber }}) &mdash; {{ req.purpose }}</h3>
                            <div class="text-xs text-[var(--text-muted)] mt-0.5">
                              Workflow: {{ req.approvalChainName }} &bull; Stage {{ req.currentStepOrder }} of {{ req.totalSteps }}
                              @if (req.targetInstitutionName) {
                                <span> &bull; Target: {{ req.targetInstitutionName }}</span>
                              }
                            </div>
                          </div>

                          <div class="flex flex-wrap items-center gap-2">
                            @if (canApprove() && (req.status === 'InReview' || req.status === 'Submitted')) {
                              <p-button label="Decide Stage #{{ req.currentStepOrder }}" icon="pi pi-check-square" size="small" (onClick)="openDecisionDialog(req)" />
                            }
                            @if ((canApprove() || canManage()) && req.verificationStatus === 'Pending') {
                              <p-button label="Verify Doc" icon="pi pi-verified" size="small" [outlined]="true" (onClick)="openVerifyDocDialog(req)" />
                            }
                            @if ((canApprove() || canManage()) && req.status === 'Approved' && !req.issuedCertificateId && req.serviceType !== 'DocumentVerification') {
                              <p-button label="Issue QR Certificate" icon="pi pi-qrcode" size="small" (onClick)="issueCertForRequest(req)" />
                            }
                          </div>
                        </div>

                        <!-- Visual Approval Chain Stepper -->
                        <div class="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
                          @for (step of req.approvalSteps; track step.id) {
                            <div
                              class="rounded-xl border p-3 text-xs space-y-1"
                              [class]="
                                step.decision === 'Approved'
                                  ? 'border-emerald-500/40 bg-emerald-500/5'
                                  : step.decision === 'Rejected'
                                    ? 'border-rose-500/40 bg-rose-500/5'
                                    : step.stepOrder === req.currentStepOrder && req.status === 'InReview'
                                      ? 'border-[var(--brand-primary)] bg-[var(--brand-primary)]/5'
                                      : 'border-[var(--border-subtle)] bg-[var(--surface-subtle)]'
                              "
                            >
                              <div class="flex items-center justify-between">
                                <span class="font-semibold">{{ step.stepOrder }}. {{ step.stepName }}</span>
                                <app-status-badge [label]="step.decision" [tone]="stepTone(step.decision)" />
                              </div>
                              <div class="text-[11px] text-[var(--text-muted)]">{{ step.requiredRole }} &bull; {{ step.departmentLabel }}</div>
                              @if (step.decidedByName) {
                                <div class="text-[11px] text-[var(--text-secondary)]">By {{ step.decidedByName }}</div>
                              }
                            </div>
                          }
                        </div>
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <!-- Verifiable QR Certificates -->
            <p-tabpanel value="certificates">
              <div class="pt-3">
                @if (certificates().length === 0) {
                  <app-empty-state
                    title="No certificates issued yet"
                    description="Approved Bonafide, Transfer, Migration, and No-Dues requests issue QR-verifiable certificates."
                  />
                } @else {
                  <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                    @for (cert of certificates(); track cert.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                        <div class="flex items-start justify-between gap-3">
                          <div>
                            <span class="font-mono-code text-xs font-semibold text-[var(--brand-primary)]">{{ cert.certificateNumber }}</span>
                            <h3 class="text-sm font-semibold m-0 mt-1">{{ cert.studentFullName }} ({{ cert.studentIdNumber }})</h3>
                            <div class="text-xs text-[var(--text-muted)]">{{ cert.certificateType }} &bull; {{ cert.courseName }}</div>
                          </div>
                          <app-status-badge [label]="cert.isRevoked ? 'Revoked' : 'QR Verified'" [tone]="cert.isRevoked ? 'danger' : 'success'" />
                        </div>

                        <p class="text-xs text-[var(--text-secondary)] m-0">{{ cert.summaryText }}</p>

                        <div class="rounded-xl bg-[var(--surface-subtle)] p-3 flex items-center justify-between gap-3 text-xs">
                          <div class="min-w-0">
                            <div class="font-semibold">QR Verification Code: <span class="font-mono-code">{{ cert.verificationCode }}</span></div>
                            <div class="text-[11px] text-[var(--text-muted)] truncate">SHA-256: {{ cert.digitalSignatureHash }}</div>
                          </div>
                          <div class="flex items-center gap-2 shrink-0">
                            <p-button label="Print Certificate" icon="pi pi-print" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openServiceCertificate(cert)" />
                            <p-button label="Show QR" icon="pi pi-qrcode" size="small" [outlined]="true" (onClick)="openQrDialog(cert)" />
                            <a
                              [routerLink]="['/verify-certificate', cert.verificationCode]"
                              class="px-2.5 py-1.5 rounded-lg bg-[var(--brand-primary)] text-white text-xs font-medium no-underline"
                            >
                              Verify QR
                            </a>
                            @if (canManage() && !cert.isRevoked) {
                              <p-button label="Revoke" severity="danger" size="small" [outlined]="true" (onClick)="revokeCert(cert)" />
                            }
                          </div>
                        </div>
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <!-- Grievances -->
            <p-tabpanel value="grievances">
              <div class="pt-3 space-y-4">
                @if (grievances().length === 0) {
                  <app-empty-state title="No grievances logged" description="Students can submit confidential or identified grievances for resolution and escalation." />
                } @else {
                  <div class="space-y-3">
                    @for (g of grievances(); track g.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 text-xs space-y-2">
                        <div class="flex flex-wrap items-center justify-between gap-2">
                          <div class="flex items-center gap-2">
                            <span class="font-mono-code font-semibold">{{ g.grievanceNumber }}</span>
                            <app-status-badge [label]="g.category" tone="neutral" />
                            <app-status-badge [label]="g.priority" [tone]="g.priority === 'Urgent' || g.priority === 'High' ? 'danger' : 'warning'" />
                            <app-status-badge [label]="g.status" [tone]="g.status === 'Resolved' || g.status === 'Closed' ? 'success' : 'info'" />
                          </div>
                          @if (canApprove() || canManage()) {
                            <p-button label="Update / Escalate" icon="pi pi-sliders-h" size="small" [text]="true" (onClick)="openGrievanceUpdateDialog(g)" />
                          }
                        </div>
                        <div class="text-sm font-semibold">{{ g.subject }}</div>
                        <div class="text-[var(--text-muted)]">By {{ g.studentDisplayName }} &bull; Escalation L{{ g.escalationLevel }}</div>
                        <p class="m-0 text-[var(--text-secondary)]">{{ g.description }}</p>
                        @if (g.resolutionNotes) {
                          <div class="rounded-lg bg-[var(--surface-subtle)] p-2.5">Resolution: {{ g.resolutionNotes }}</div>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <!-- Helpdesk Tickets -->
            <p-tabpanel value="tickets">
              <div class="pt-3 space-y-4">
                @if (tickets().length === 0) {
                  <app-empty-state title="No helpdesk tickets" description="Open an IT, ID card, certificate, fee, or library support ticket." />
                } @else {
                  <div class="space-y-3">
                    @for (t of tickets(); track t.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 text-xs space-y-2.5">
                        <div class="flex flex-wrap items-center justify-between gap-2">
                          <div class="flex items-center gap-2">
                            <span class="font-mono-code font-semibold">{{ t.ticketNumber }}</span>
                            <app-status-badge [label]="t.category" tone="info" />
                            <app-status-badge [label]="t.status" [tone]="t.status === 'Resolved' || t.status === 'Closed' ? 'success' : 'warning'" />
                          </div>
                          <div class="flex items-center gap-2">
                            <p-button label="Add Comment" icon="pi pi-comment" size="small" [text]="true" (onClick)="openTicketCommentDialog(t)" />
                            @if (canManage()) {
                              <p-button label="Resolve" icon="pi pi-check" size="small" [text]="true" (onClick)="resolveTicket(t)" />
                            }
                          </div>
                        </div>
                        <div class="text-sm font-semibold">{{ t.subject }}</div>
                        <p class="m-0 text-[var(--text-secondary)]">{{ t.description }}</p>
                        @if (t.comments.length > 0) {
                          <div class="space-y-1.5 pt-2 border-t border-[var(--border-subtle)]">
                            @for (c of t.comments; track c.id) {
                              <div class="rounded-lg bg-[var(--surface-subtle)] p-2">
                                <strong>{{ c.authorName }}</strong> ({{ c.authorRole }}): {{ c.body }}
                              </div>
                            }
                          </div>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <!-- Configurable Approval Chains & Audit Logs -->
            <p-tabpanel value="workflows">
              <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-3">
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-semibold m-0">Configurable Approval Chains</h3>
                    @if (canManage()) {
                      <p-button label="Configure Chain" icon="pi pi-cog" size="small" (onClick)="chainDialogOpen = true" />
                    }
                  </div>
                  @if (chains().length === 0) {
                    <app-empty-state title="Using automatic defaults" description="Configure custom multi-stage chains per certificate or clearance type." />
                  } @else {
                    <div class="space-y-3">
                      @for (ch of chains(); track ch.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-3.5 text-xs space-y-2">
                          <div class="flex items-center justify-between">
                            <span class="font-semibold text-sm">{{ ch.name }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ ch.code }})</span></span>
                            <app-status-badge [label]="ch.serviceType" tone="info" />
                          </div>
                          <div class="flex flex-wrap gap-1.5">
                            @for (st of ch.steps; track st.id) {
                              <span class="px-2 py-1 rounded-md bg-[var(--surface-subtle)] text-[11px]">
                                {{ st.stepOrder }}. {{ st.stepName }} ({{ st.approverRole }})
                              </span>
                            }
                          </div>
                        </div>
                      }
                    </div>
                  }
                </div>

                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                  <h3 class="text-sm font-semibold m-0">Immutable Approval Audit Trail</h3>
                  @if (auditLogs().length === 0) {
                    <app-empty-state title="No approval audit events yet" description="Every request submission, decision, document check, and certificate issue is logged here." />
                  } @else {
                    <div class="space-y-2 max-h-96 overflow-y-auto">
                      @for (log of auditLogs(); track log.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs space-y-1">
                          <div class="flex items-center justify-between">
                            <span class="font-mono-code font-semibold">{{ log.requestNumber }} &bull; {{ log.action }}</span>
                            <span class="text-[11px] text-[var(--text-muted)]">{{ log.occurredAtUtc | date: 'short' }}</span>
                          </div>
                          <div class="text-[var(--text-secondary)]">
                            Stage {{ log.stepOrder }} ({{ log.stepName }}): {{ log.previousStatus }} &rarr; <strong>{{ log.newStatus }}</strong>
                          </div>
                          <div class="text-[11px] text-[var(--text-muted)]">Actor: {{ log.actorEmail }} ({{ log.actorRole }}) {{ log.remarks ? '· ' + log.remarks : '' }}</div>
                        </div>
                      }
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <!-- New Service Request Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Submit Student Service Request" [(visible)]="reqDialogOpen" [modal]="true" [style]="{ width: '32rem' }">
        <div class="space-y-3 text-sm">
          <div>
            <span class="block text-xs font-medium mb-1">Service / Certificate Type</span>
            <p-select [options]="serviceTypeOptions" [(ngModel)]="reqType" styleClass="w-full" />
          </div>
          <div>
            <label for="reqPurposeInput" class="block text-xs font-medium mb-1">Purpose</label>
            <input id="reqPurposeInput" pInputText [(ngModel)]="reqPurpose" placeholder="e.g. Passport application / Higher studies / Semester clearance" class="w-full" />
          </div>
          <div>
            <label for="reqTargetInstInput" class="block text-xs font-medium mb-1">Target Institution / Recipient (optional)</label>
            <input id="reqTargetInstInput" pInputText [(ngModel)]="reqTargetInstitution" class="w-full" />
          </div>
          <div>
            <label for="reqDocRefInput" class="block text-xs font-medium mb-1">Document Reference Name (for verification)</label>
            <input id="reqDocRefInput" pInputText [(ngModel)]="reqDocName" placeholder="e.g. Transcript PDF / Identity Proof" class="w-full" />
          </div>
          <div>
            <label for="reqDetailsInput" class="block text-xs font-medium mb-1">Additional Details</label>
            <textarea id="reqDetailsInput" pTextarea [(ngModel)]="reqDetails" rows="2" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="reqDialogOpen = false" />
          <p-button label="Submit Request" icon="pi pi-check" [loading]="submitting()" (onClick)="submitServiceRequest()" />
        </ng-template>
      </p-dialog>

      <!-- Step Decision Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Decide Approval Stage" [(visible)]="decisionDialogOpen" [modal]="true" [style]="{ width: '28rem' }">
        <div class="space-y-3 text-sm">
          <div>Request: <strong>{{ decidingReq?.requestNumber }}</strong> (Stage #{{ decidingReq?.currentStepOrder }})</div>
          <div>
            <span class="block text-xs font-medium mb-1">Decision</span>
            <p-select [options]="['Approved', 'Rejected', 'ReturnedForClarification']" [(ngModel)]="decisionChoice" styleClass="w-full" />
          </div>
          <div>
            <label for="decRemarksInput" class="block text-xs font-medium mb-1">Audit Remarks</label>
            <textarea id="decRemarksInput" pTextarea [(ngModel)]="decisionRemarks" rows="2" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="decisionDialogOpen = false" />
          <p-button label="Record Decision" icon="pi pi-check" [loading]="submitting()" (onClick)="submitDecision()" />
        </ng-template>
      </p-dialog>

      <!-- Document Verification Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Verify Supporting Document" [(visible)]="verifyDocDialogOpen" [modal]="true" [style]="{ width: '28rem' }">
        <div class="space-y-3 text-sm">
          <div class="flex items-center gap-2">
            <p-checkbox [(ngModel)]="verifyIsApproved" [binary]="true" inputId="verDocChk" />
            <label for="verDocChk">Document Authentic & Verified</label>
          </div>
          <div>
            <label for="verifyNotesInput" class="block text-xs font-medium mb-1">Verification Notes</label>
            <textarea id="verifyNotesInput" pTextarea [(ngModel)]="verifyNotes" rows="2" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="verifyDocDialogOpen = false" />
          <p-button label="Save Verification" icon="pi pi-verified" [loading]="submitting()" (onClick)="submitDocumentVerification()" />
        </ng-template>
      </p-dialog>

      <!-- Grievance Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="File Student Grievance" [(visible)]="grievanceDialogOpen" [modal]="true" [style]="{ width: '30rem' }">
        <div class="space-y-3 text-sm">
          <div class="grid grid-cols-2 gap-3">
            <div>
              <span class="block text-xs font-medium mb-1">Category</span>
              <p-select [options]="grievanceCategories" [(ngModel)]="grvCategory" styleClass="w-full" />
            </div>
            <div>
              <span class="block text-xs font-medium mb-1">Priority</span>
              <p-select [options]="['Low', 'Medium', 'High', 'Urgent']" [(ngModel)]="grvPriority" styleClass="w-full" />
            </div>
          </div>
          <div>
            <label for="grvSubjInput" class="block text-xs font-medium mb-1">Subject</label>
            <input id="grvSubjInput" pInputText [(ngModel)]="grvSubject" class="w-full" />
          </div>
          <div>
            <label for="grvDescInput" class="block text-xs font-medium mb-1">Description</label>
            <textarea id="grvDescInput" pTextarea [(ngModel)]="grvDescription" rows="3" class="w-full"></textarea>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox [(ngModel)]="grvAnonymous" [binary]="true" inputId="anonGrv" />
            <label for="anonGrv" class="text-xs">Submit anonymously to grievance committee</label>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="grievanceDialogOpen = false" />
          <p-button label="Submit Grievance" icon="pi pi-check" [loading]="submitting()" (onClick)="submitGrievance()" />
        </ng-template>
      </p-dialog>

      <!-- Update Grievance Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Update Grievance Status" [(visible)]="updateGrievanceDialogOpen" [modal]="true" [style]="{ width: '28rem' }">
        <div class="space-y-3 text-sm">
          <div>
            <span class="block text-xs font-medium mb-1">Status</span>
            <p-select [options]="['Open', 'UnderInvestigation', 'Escalated', 'Resolved', 'Closed']" [(ngModel)]="updGrvStatus" styleClass="w-full" />
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox [(ngModel)]="updGrvEscalate" [binary]="true" inputId="escGrv" />
            <label for="escGrv" class="text-xs">Escalate level (+1)</label>
          </div>
          <div>
            <label for="updGrvNotesInput" class="block text-xs font-medium mb-1">Resolution Notes</label>
            <textarea id="updGrvNotesInput" pTextarea [(ngModel)]="updGrvNotes" rows="2" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="updateGrievanceDialogOpen = false" />
          <p-button label="Save" icon="pi pi-check" [loading]="submitting()" (onClick)="submitGrievanceUpdate()" />
        </ng-template>
      </p-dialog>

      <!-- Helpdesk Ticket Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Open Helpdesk Support Ticket" [(visible)]="ticketDialogOpen" [modal]="true" [style]="{ width: '30rem' }">
        <div class="space-y-3 text-sm">
          <div class="grid grid-cols-2 gap-3">
            <div>
              <span class="block text-xs font-medium mb-1">Category</span>
              <p-select [options]="ticketCategories" [(ngModel)]="tktCategory" styleClass="w-full" />
            </div>
            <div>
              <span class="block text-xs font-medium mb-1">Priority</span>
              <p-select [options]="['Low', 'Medium', 'High', 'Urgent']" [(ngModel)]="tktPriority" styleClass="w-full" />
            </div>
          </div>
          <div>
            <label for="tktSubjInput" class="block text-xs font-medium mb-1">Subject</label>
            <input id="tktSubjInput" pInputText [(ngModel)]="tktSubject" class="w-full" />
          </div>
          <div>
            <label for="tktDescInput" class="block text-xs font-medium mb-1">Description</label>
            <textarea id="tktDescInput" pTextarea [(ngModel)]="tktDescription" rows="3" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="ticketDialogOpen = false" />
          <p-button label="Create Ticket" icon="pi pi-ticket" [loading]="submitting()" (onClick)="submitTicket()" />
        </ng-template>
      </p-dialog>

      <!-- Helpdesk Comment Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Reply to Helpdesk Ticket" [(visible)]="commentDialogOpen" [modal]="true" [style]="{ width: '28rem' }">
        <div class="space-y-3 text-sm">
          <textarea pTextarea [(ngModel)]="commentBody" rows="3" placeholder="Enter your reply..." class="w-full" aria-label="Helpdesk reply body"></textarea>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="commentDialogOpen = false" />
          <p-button label="Post Reply" icon="pi pi-send" [loading]="submitting()" (onClick)="submitTicketComment()" />
        </ng-template>
      </p-dialog>

      <!-- Certificate QR Preview Dialog -->
      <p-dialog
        header="Official QR Certificate Pass"
        [(visible)]="qrDialogOpen"
        [modal]="true"
        appendTo="body"
        [maximizable]="true"
        [dismissableMask]="true"
        [style]="{ width: '28rem', maxWidth: '95vw' }"
      >
        @if (previewCert; as cert) {
          <div class="flex flex-col items-center text-center gap-3 py-2">
            <div class="text-sm font-semibold text-[var(--text-primary)]">{{ cert.certificateType }} — {{ cert.studentFullName }}</div>
            <div class="text-xs text-[var(--text-muted)]">{{ cert.certificateNumber }} &bull; {{ cert.courseName }}</div>
            <app-qr-code-svg
              [value]="buildVerifyUrl(cert.verificationCode)"
              [displayValue]="cert.verificationCode"
              label="Scan to Verify Authenticity"
            />
            <div class="w-full rounded-xl bg-[var(--surface-subtle)] p-2.5 text-[11px] font-mono-code text-[var(--text-muted)] break-all">
              SHA-256: {{ cert.digitalSignatureHash }}
            </div>
          </div>
        }
        <ng-template #footer>
          <p-button label="Close" [text]="true" (onClick)="qrDialogOpen = false" />
          @if (previewCert; as cert) {
            <a [routerLink]="['/verify-certificate', cert.verificationCode]" (click)="qrDialogOpen = false" class="no-underline">
              <p-button label="Open Verification Page" icon="pi pi-external-link" size="small" />
            </a>
          }
        </ng-template>
      </p-dialog>

      <!-- Configure Approval Chain Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Configure Custom Approval Chain" [(visible)]="chainDialogOpen" [modal]="true" [style]="{ width: '32rem' }">
        <div class="space-y-3 text-sm">
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label for="chainCodeInput" class="block text-xs font-medium mb-1">Chain Code</label>
              <input id="chainCodeInput" pInputText [(ngModel)]="chainCode" class="w-full" />
            </div>
            <div>
              <span class="block text-xs font-medium mb-1">Service Type</span>
              <p-select [options]="serviceTypeOptions" [(ngModel)]="chainType" styleClass="w-full" />
            </div>
          </div>
          <div>
            <label for="chainNameInput" class="block text-xs font-medium mb-1">Chain Name</label>
            <input id="chainNameInput" pInputText [(ngModel)]="chainName" class="w-full" />
          </div>
          <div class="rounded-xl border border-[var(--border-subtle)] p-3 space-y-2 text-xs">
            <div class="font-semibold">Configured 2-Stage Pipeline Preview</div>
            <div>1. {{ chainStep1Name }} ({{ chainStep1Role }})</div>
            <div>2. {{ chainStep2Name }} ({{ chainStep2Role }})</div>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="chainDialogOpen = false" />
          <p-button label="Save Workflow" icon="pi pi-check" [loading]="submitting()" (onClick)="submitApprovalChain()" />
        </ng-template>
      </p-dialog>
    </div>
  `
})
export class StudentServicesPage implements OnInit {
  private readonly api = inject(ServicesPortalApiService);
  private readonly collegeContext = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly summary = signal<StudentServicesSummaryDto | null>(null);
  protected readonly requests = signal<StudentServiceRequestDto[]>([]);
  protected readonly certificates = signal<VerifiableCertificateDto[]>([]);
  protected readonly grievances = signal<StudentGrievanceDto[]>([]);
  protected readonly tickets = signal<HelpdeskTicketDto[]>([]);
  protected readonly chains = signal<ServiceApprovalChainDto[]>([]);
  protected readonly auditLogs = signal<ServiceApprovalAuditLogDto[]>([]);
  protected readonly activeTab = signal('requests');

  protected readonly canApprove = computed(() => this.auth.hasPermission('services.approve'));
  protected readonly canManage = computed(() => this.auth.hasPermission('services.manage'));

  protected readonly serviceTypeOptions: StudentServiceType[] = [
    'BonafideCertificate',
    'TransferCertificate',
    'MigrationCertificate',
    'NoDuesClearance',
    'DocumentVerification'
  ];
  protected readonly grievanceCategories: GrievanceCategory[] = [
    'Academic',
    'Examination',
    'FinanceAndFees',
    'Hostel',
    'Transport',
    'HarassmentOrConduct',
    'Infrastructure',
    'Other'
  ];
  protected readonly ticketCategories: HelpdeskTicketCategory[] = [
    'ItSupport',
    'PortalAccess',
    'IdCard',
    'Certificates',
    'FeesAndBilling',
    'Library',
    'General'
  ];

  // Modal fields
  protected reqDialogOpen = false;
  protected reqType: StudentServiceType = 'BonafideCertificate';
  protected reqPurpose = '';
  protected reqTargetInstitution = '';
  protected reqDocName = '';
  protected reqDetails = '';

  protected decisionDialogOpen = false;
  protected decidingReq: StudentServiceRequestDto | null = null;
  protected decisionChoice: ApprovalStepDecision = 'Approved';
  protected decisionRemarks = '';

  protected verifyDocDialogOpen = false;
  protected verifyingReq: StudentServiceRequestDto | null = null;
  protected verifyIsApproved = true;
  protected verifyNotes = '';

  protected grievanceDialogOpen = false;
  protected grvCategory: GrievanceCategory = 'Academic';
  protected grvPriority: GrievancePriority = 'Medium';
  protected grvSubject = '';
  protected grvDescription = '';
  protected grvAnonymous = false;

  protected updateGrievanceDialogOpen = false;
  protected updatingGrv: StudentGrievanceDto | null = null;
  protected updGrvStatus: GrievanceStatus = 'UnderInvestigation';
  protected updGrvEscalate = false;
  protected updGrvNotes = '';

  protected ticketDialogOpen = false;
  protected tktCategory: HelpdeskTicketCategory = 'ItSupport';
  protected tktPriority: GrievancePriority = 'Medium';
  protected tktSubject = '';
  protected tktDescription = '';

  protected commentDialogOpen = false;
  protected commentingTicket: HelpdeskTicketDto | null = null;
  protected commentBody = '';

  protected chainDialogOpen = false;
  protected chainCode = 'CUSTOM_BONAFIDE';
  protected chainName = '2-Stage Bonafide Verification';
  protected chainType: StudentServiceType = 'BonafideCertificate';
  protected chainStep1Name = 'Mentor Verification';
  protected chainStep1Role = 'Faculty';
  protected chainStep2Name = 'Registrar Sign-off';
  protected chainStep2Role = 'CollegeAdmin';

  protected qrDialogOpen = false;
  protected previewCert: VerifiableCertificateDto | null = null;

  ngOnInit(): void {
    void this.loadAll();
  }

  protected onCollegeChanged(): void {
    void this.loadAll();
  }

  protected async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.collegeContext.selectedCollegeId();
    try {
      const [summary, requests, certificates, grievances, tickets, chains, logs] = await Promise.all([
        firstValueFrom(this.api.getServicesSummary(collegeId)),
        firstValueFrom(this.api.getServiceRequests(collegeId)),
        firstValueFrom(this.api.getCertificates(collegeId)),
        firstValueFrom(this.api.getGrievances(collegeId)),
        firstValueFrom(this.api.getTickets(collegeId)),
        firstValueFrom(this.api.getApprovalChains(collegeId)),
        firstValueFrom(this.api.getAuditLogs(collegeId))
      ]);
      this.summary.set(summary);
      this.requests.set(requests);
      this.certificates.set(certificates);
      this.grievances.set(grievances);
      this.tickets.set(tickets);
      this.chains.set(chains);
      this.auditLogs.set(logs);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected statusTone(status: ServiceRequestStatus): BadgeTone {
    switch (status) {
      case 'Approved':
      case 'Completed':
        return 'success';
      case 'Rejected':
      case 'Cancelled':
        return 'danger';
      case 'InReview':
        return 'warning';
      default:
        return 'info';
    }
  }

  protected stepTone(decision: ApprovalStepDecision): BadgeTone {
    switch (decision) {
      case 'Approved':
        return 'success';
      case 'Rejected':
        return 'danger';
      case 'ReturnedForClarification':
        return 'warning';
      default:
        return 'neutral';
    }
  }

  protected docTone(status: string): BadgeTone {
    return status === 'Verified' ? 'success' : status === 'Rejected' ? 'danger' : 'neutral';
  }

  protected openQrDialog(cert: VerifiableCertificateDto): void {
    this.previewCert = cert;
    this.qrDialogOpen = true;
  }

  protected buildVerifyUrl(code: string): string {
    const origin = typeof window !== 'undefined' ? window.location.origin : '';
    return `${origin}/verify-certificate/${encodeURIComponent(code)}`;
  }

  protected openRequestDialog(): void {
    this.reqPurpose = '';
    this.reqDetails = '';
    this.reqTargetInstitution = '';
    this.reqDocName = '';
    this.reqDialogOpen = true;
  }

  protected async submitServiceRequest(): Promise<void> {
    if (!this.reqPurpose.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.submitServiceRequest({
          collegeId: this.collegeContext.selectedCollegeId(),
          serviceType: this.reqType,
          purpose: this.reqPurpose,
          additionalDetails: this.reqDetails || null,
          targetInstitutionName: this.reqTargetInstitution || null,
          documentReferenceName: this.reqDocName || null
        })
      );
      this.reqDialogOpen = false;
      this.toast.success('Request submitted', 'Approval workflow initialized.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Submission failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openDecisionDialog(req: StudentServiceRequestDto): void {
    this.decidingReq = req;
    this.decisionChoice = 'Approved';
    this.decisionRemarks = '';
    this.decisionDialogOpen = true;
  }

  protected async submitDecision(): Promise<void> {
    if (!this.decidingReq) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.decideApprovalStep(this.decidingReq.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          stepOrder: this.decidingReq.currentStepOrder,
          decision: this.decisionChoice,
          remarks: this.decisionRemarks || null
        })
      );
      this.decisionDialogOpen = false;
      this.toast.success('Stage recorded', 'Approval audit trail updated.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Decision failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openVerifyDocDialog(req: StudentServiceRequestDto): void {
    this.verifyingReq = req;
    this.verifyIsApproved = true;
    this.verifyNotes = '';
    this.verifyDocDialogOpen = true;
  }

  protected async submitDocumentVerification(): Promise<void> {
    if (!this.verifyingReq) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.verifyDocument(this.verifyingReq.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          isVerified: this.verifyIsApproved,
          verificationNotes: this.verifyNotes || null
        })
      );
      this.verifyDocDialogOpen = false;
      this.toast.success('Document verification saved', 'Status updated in audit log.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Verification failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected async issueCertForRequest(req: StudentServiceRequestDto): Promise<void> {
    this.submitting.set(true);
    try {
      const cert = await firstValueFrom(
        this.api.issueCertificate(req.id, { collegeId: this.collegeContext.selectedCollegeId() })
      );
      this.toast.success('QR Certificate issued', `${cert.certificateNumber} (${cert.verificationCode})`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Issuance failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected async revokeCert(cert: VerifiableCertificateDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.revokeCertificate(cert.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          reason: 'Administrative revocation'
        })
      );
      this.toast.success('Certificate revoked', cert.certificateNumber);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Revocation failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected async submitGrievance(): Promise<void> {
    if (!this.grvSubject.trim() || !this.grvDescription.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.submitGrievance({
          collegeId: this.collegeContext.selectedCollegeId(),
          isAnonymous: this.grvAnonymous,
          category: this.grvCategory,
          priority: this.grvPriority,
          subject: this.grvSubject,
          description: this.grvDescription
        })
      );
      this.grievanceDialogOpen = false;
      this.toast.success('Grievance filed', 'Tracking number generated.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Failed to file grievance', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openGrievanceUpdateDialog(g: StudentGrievanceDto): void {
    this.updatingGrv = g;
    this.updGrvStatus = g.status;
    this.updGrvEscalate = false;
    this.updGrvNotes = g.resolutionNotes ?? '';
    this.updateGrievanceDialogOpen = true;
  }

  protected async submitGrievanceUpdate(): Promise<void> {
    if (!this.updatingGrv) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.updateGrievance(this.updatingGrv.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          status: this.updGrvStatus,
          escalate: this.updGrvEscalate,
          resolutionNotes: this.updGrvNotes || null
        })
      );
      this.updateGrievanceDialogOpen = false;
      this.toast.success('Grievance updated', this.updatingGrv.grievanceNumber);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Update failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected async submitTicket(): Promise<void> {
    if (!this.tktSubject.trim() || !this.tktDescription.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createTicket({
          collegeId: this.collegeContext.selectedCollegeId(),
          category: this.tktCategory,
          priority: this.tktPriority,
          subject: this.tktSubject,
          description: this.tktDescription
        })
      );
      this.ticketDialogOpen = false;
      this.toast.success('Ticket opened', 'Helpdesk team notified.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Failed to create ticket', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openTicketCommentDialog(t: HelpdeskTicketDto): void {
    this.commentingTicket = t;
    this.commentBody = '';
    this.commentDialogOpen = true;
  }

  protected async submitTicketComment(): Promise<void> {
    if (!this.commentingTicket || !this.commentBody.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.addTicketComment(this.commentingTicket.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          body: this.commentBody,
          isInternalNote: false
        })
      );
      this.commentDialogOpen = false;
      this.toast.success('Comment posted', this.commentingTicket.ticketNumber);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Failed to post comment', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected async resolveTicket(t: HelpdeskTicketDto): Promise<void> {
    this.submitting.set(true);
    try {
      const nextStatus: HelpdeskTicketStatus = 'Resolved';
      await firstValueFrom(
        this.api.updateTicketStatus(t.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          status: nextStatus,
          resolutionSummary: 'Resolved by helpdesk staff'
        })
      );
      this.toast.success('Ticket resolved', t.ticketNumber);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Update failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected async submitApprovalChain(): Promise<void> {
    if (!this.chainCode.trim() || !this.chainName.trim()) return;
    const steps: ServiceApprovalChainStepInput[] = [
      {
        stepOrder: 1,
        stepName: this.chainStep1Name,
        approverRole: this.chainStep1Role,
        departmentLabel: 'Academic Department',
        slaHours: 24,
        isMandatory: true
      },
      {
        stepOrder: 2,
        stepName: this.chainStep2Name,
        approverRole: this.chainStep2Role,
        departmentLabel: 'Registrar Office',
        slaHours: 24,
        isMandatory: true
      }
    ];

    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.upsertApprovalChain({
          collegeId: this.collegeContext.selectedCollegeId(),
          code: this.chainCode,
          name: this.chainName,
          serviceType: this.chainType,
          isDefault: true,
          isActive: true,
          steps
        })
      );
      this.chainDialogOpen = false;
      this.toast.success('Workflow saved', this.chainName);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Save failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }
}
