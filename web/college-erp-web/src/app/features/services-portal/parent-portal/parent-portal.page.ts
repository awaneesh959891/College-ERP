import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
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
  ParentFacultyMessageDto,
  ParentFeeDueItemDto,
  ParentMeetingRequestDto,
  ParentMeetingStatus,
  ParentPortalDashboardDto
} from '@core/services-portal/services-portal.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { formatInr } from '@shared/pipes/inr-currency.pipe';

@Component({
  selector: 'app-parent-portal-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    TextareaModule,
    CollegeContextBarComponent,
    BarChartComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    MetricCardComponent,
    PageHeaderComponent,
    SkeletonLoaderComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-fade-in">
      <app-page-header
        eyebrow="Family & Guardian Experience"
        title="Parent & Guardian Portal"
        subtitle="Track linked students' attendance, academic progress, timetables, fee payments, announcements, faculty messages, and meeting schedules."
        icon="pi pi-users"
      >
        <div headerActions class="flex flex-wrap items-center gap-2">
          @if (canManageLinks()) {
            <p-button label="Link Parent to Student" icon="pi pi-user-plus" size="small" [outlined]="true" (onClick)="openLinkDialog()" />
          }
          <p-button label="Message Faculty" icon="pi pi-comments" size="small" [outlined]="true" [disabled]="!dashboard()?.hasLinkedStudents" (onClick)="openMessageDialog()" />
          <p-button label="Request Meeting" icon="pi pi-calendar-plus" size="small" [disabled]="!dashboard()?.hasLinkedStudents" (onClick)="openMeetingDialog()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      @if (error(); as err) {
        <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.traceId" (retry)="loadDashboard()" />
      } @else if (loading() && !dashboard()) {
        <app-skeleton-loader preset="kpi-grid" />
      } @else if (dashboard(); as dash) {
        @if (!dash.hasLinkedStudents) {
          <app-empty-state
            title="No linked student profiles"
            [description]="dash.emptyStateMessage || 'Ask your college administrator to link your guardian account to your student.'"
            icon="pi pi-users"
          />
        } @else {
          <!-- Linked Student Selector -->
          <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
            <div class="flex flex-wrap items-center gap-2">
              @for (child of dash.linkedStudents; track child.studentId) {
                <button
                  type="button"
                  (click)="selectStudent(child.studentId)"
                  class="px-3.5 py-2 rounded-xl border text-left transition-colors cursor-pointer"
                  [class]="
                    dash.activeStudent?.studentId === child.studentId
                      ? 'border-[var(--brand-primary)] bg-[var(--brand-primary)]/10 text-[var(--text-primary)]'
                      : 'border-[var(--border-subtle)] bg-[var(--surface-subtle)] text-[var(--text-secondary)] hover:bg-[var(--surface-hover)]'
                  "
                >
                  <div class="text-xs font-semibold">{{ child.studentFullName }}</div>
                  <div class="text-[11px] text-[var(--text-muted)]">
                    {{ child.studentIdNumber }} &bull; {{ child.courseName }} ({{ child.relationship }})
                  </div>
                </button>
              }
            </div>
            @if (dash.activeStudent; as stu) {
              <div class="text-right text-xs text-[var(--text-muted)]">
                <div>{{ dash.collegeName }}</div>
                <div>Guardian: <strong class="text-[var(--text-primary)]">{{ stu.parentName }}</strong></div>
              </div>
            }
          </div>

          <!-- KPI Cards -->
          <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
            <app-metric-card
              label="Attendance Percentage"
              [value]="(dash.attendanceOverview?.overallPercentage ?? 0) + '%'"
              [hint]="(dash.attendanceOverview?.shortageAlertsCount ?? 0) + ' shortage alerts'"
              icon="pi pi-calendar-check"
              [badgeLabel]="(dash.attendanceOverview?.overallPercentage ?? 100) >= 75 ? 'Healthy' : 'Alert'"
              [badgeTone]="(dash.attendanceOverview?.overallPercentage ?? 100) >= 75 ? 'success' : 'warning'"
            />
            <app-metric-card
              label="Cumulative GPA"
              [value]="(dash.activeStudent?.cumulativeGpa ?? 0).toFixed(2)"
              [hint]="dash.academicResults.length + ' published / active subjects'"
              icon="pi pi-chart-line"
              badgeTone="info"
            />
            <app-metric-card
              label="Outstanding Fee Dues"
              [value]="formatMoney(dash.totalOutstandingFees)"
              [hint]="dash.feePayments.length + ' verified payments'"
              icon="pi pi-wallet"
              [badgeTone]="dash.totalOutstandingFees > 0 ? 'warning' : 'success'"
            />
            <app-metric-card
              label="Messages & Meetings"
              [value]="dash.facultyMessages.length + ' / ' + dash.meetingRequests.length"
              hint="Faculty threads / PTM requests"
              icon="pi pi-comments"
              badgeTone="neutral"
            />
          </div>

          <p-tabs [value]="activeTab()" (valueChange)="activeTab.set($any($event))">
            <p-tablist>
              <p-tab value="overview">Academics & Progress</p-tab>
              <p-tab value="fees">Fees & Payments</p-tab>
              <p-tab value="timetable">Timetable & Notices</p-tab>
              <p-tab value="communication">Faculty Messages & Meetings</p-tab>
            </p-tablist>

            <p-tabpanels>
              <!-- Academics, Attendance & Progress -->
              <p-tabpanel value="overview">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-3">
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                    <h3 class="text-sm font-semibold m-0">Semester Progress & Attendance Trend</h3>
                    @if (progressChartData().length === 0) {
                      <app-empty-state title="No semester trend yet" description="GPA and attendance progress appear after semester registration." />
                    } @else {
                      <app-bar-chart [data]="progressChartData()" ariaLabel="Student semester progress" />
                    }
                    @if (dash.attendanceOverview; as att) {
                      <div class="grid grid-cols-2 gap-2 pt-2 border-t border-[var(--border-subtle)] text-xs">
                        <div class="rounded-lg bg-[var(--surface-subtle)] p-2.5">Present: <strong>{{ att.presentSessions }}</strong></div>
                        <div class="rounded-lg bg-[var(--surface-subtle)] p-2.5">Absent: <strong>{{ att.absentSessions }}</strong></div>
                        <div class="rounded-lg bg-[var(--surface-subtle)] p-2.5">Late: <strong>{{ att.lateSessions }}</strong></div>
                        <div class="rounded-lg bg-[var(--surface-subtle)] p-2.5">Excused: <strong>{{ att.excusedSessions }}</strong></div>
                      </div>
                    }
                  </div>

                  <div class="lg:col-span-2 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                    <h3 class="text-sm font-semibold m-0">Academic Results & Grades</h3>
                    @if (dash.academicResults.length === 0) {
                      <app-empty-state title="No published results yet" description="Examination marks and course grades appear here once published." />
                    } @else {
                      <div class="overflow-x-auto">
                        <table class="w-full text-left border-collapse text-xs">
                          <thead>
                            <tr class="border-b border-[var(--border-subtle)] text-[var(--text-muted)]">
                              <th class="py-2 pr-3">Subject</th>
                              <th class="py-2 pr-3">Credits</th>
                              <th class="py-2 pr-3">Internal / External</th>
                              <th class="py-2 pr-3">Total</th>
                              <th class="py-2">Grade</th>
                            </tr>
                          </thead>
                          <tbody>
                            @for (res of dash.academicResults; track res.subjectCode + res.subjectName) {
                              <tr class="border-b border-[var(--border-subtle)]/60">
                                <td class="py-2.5 pr-3">
                                  <div class="font-medium">{{ res.subjectName }}</div>
                                  <div class="font-mono-code text-[11px] text-[var(--text-muted)]">{{ res.subjectCode }}</div>
                                </td>
                                <td class="py-2.5 pr-3">{{ res.credits }}</td>
                                <td class="py-2.5 pr-3 font-mono-code">{{ res.internalMarks ?? '-' }} / {{ res.externalMarks ?? '-' }}</td>
                                <td class="py-2.5 pr-3 font-semibold">{{ res.totalMarks ?? '-' }}</td>
                                <td class="py-2.5">
                                  <app-status-badge [label]="res.letterGrade || 'Pending'" tone="info" />
                                </td>
                              </tr>
                            }
                          </tbody>
                        </table>
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- Fee Dues & Payments -->
              <p-tabpanel value="fees">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-3">
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                    <h3 class="text-sm font-semibold m-0">Student Fee Dues</h3>
                    @if (dash.feeDues.length === 0) {
                      <app-empty-state title="No fee dues found" description="Invoices and semester fee schedules for your linked student appear here." />
                    } @else {
                      <div class="space-y-3">
                        @for (due of dash.feeDues; track due.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-4 flex flex-wrap items-center justify-between gap-3">
                            <div>
                              <div class="text-sm font-semibold">{{ due.titleOrNumber }}</div>
                              <div class="text-xs text-[var(--text-muted)]">Due {{ due.dueDate | date: 'mediumDate' }} &bull; Total {{ due.currencyCode }} {{ due.totalAmount.toFixed(2) }}</div>
                            </div>
                            <div class="flex items-center gap-3">
                              <div class="text-right">
                                <div class="text-sm font-bold">{{ due.currencyCode }} {{ due.balanceAmount.toFixed(2) }}</div>
                                <app-status-badge [label]="due.status" [tone]="due.balanceAmount > 0 ? 'warning' : 'success'" />
                              </div>
                              @if (due.balanceAmount > 0 && dash.activeStudent?.canPayFees) {
                                <p-button label="Pay Now" icon="pi pi-credit-card" size="small" (onClick)="openPayDialog(due)" />
                              }
                            </div>
                          </div>
                        }
                      </div>
                    }
                  </div>

                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                    <h3 class="text-sm font-semibold m-0">Payment History & Receipts</h3>
                    @if (dash.feePayments.length === 0) {
                      <app-empty-state title="No payments recorded" description="Receipts from parent and student fee payments are listed here." />
                    } @else {
                      <div class="space-y-2.5">
                        @for (pay of dash.feePayments; track pay.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-3 text-xs">
                            <div>
                              <div class="font-semibold">{{ pay.receiptNumber }}</div>
                              <div class="text-[var(--text-muted)]">{{ pay.channelOrMethod }} &bull; {{ pay.paidAtUtc | date: 'medium' }}</div>
                            </div>
                            <div class="flex items-center gap-2.5">
                              <div class="text-right">
                                <div class="font-semibold text-sm">{{ pay.currencyCode }} {{ pay.amount.toFixed(2) }}</div>
                                <app-status-badge [label]="pay.status" tone="success" />
                              </div>
                              <p-button
                                label="Receipt"
                                icon="pi pi-print"
                                size="small"
                                severity="secondary"
                                [outlined]="true"
                                (onClick)="officialDocs.openPortalFeeReceipt({
                                  receiptNumber: pay.receiptNumber,
                                  referenceNumber: pay.referenceNumber,
                                  studentName: dash.activeStudent?.studentFullName || 'Student',
                                  studentIdNumber: dash.activeStudent?.studentIdNumber || '-',
                                  courseName: dash.activeStudent?.courseName,
                                  feeTitle: 'Academic Fee Payment',
                                  channelOrMethod: pay.channelOrMethod,
                                  amount: pay.amount,
                                  currencyCode: pay.currencyCode,
                                  paidAtUtc: pay.paidAtUtc,
                                  status: pay.status
                                }, { collegeName: dash.collegeName })"
                              />
                            </div>
                          </div>
                        }
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- Timetable, Announcements & Notifications -->
              <p-tabpanel value="timetable">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-3">
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Weekly Class Timetable</h3>
                    @if (dash.timetable.length === 0) {
                      <app-empty-state title="No timetable entries" description="Published class slots will appear here." />
                    } @else {
                      <div class="space-y-2">
                        @for (slot of dash.timetable; track $index) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs">
                            <div class="flex items-center justify-between font-semibold">
                              <span>{{ slot.subjectName }}</span>
                              <span class="font-mono-code text-[var(--brand-primary)]">{{ slot.dayOfWeek }} {{ slot.startTime }}</span>
                            </div>
                            <div class="text-[var(--text-muted)] mt-0.5">{{ slot.facultyName }} &bull; Room {{ slot.roomLabel }}</div>
                          </div>
                        }
                      </div>
                    }
                  </div>

                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                    <h3 class="text-sm font-semibold m-0">College Announcements</h3>
                    @if (dash.announcements.length === 0) {
                      <app-empty-state title="No announcements" description="Published college notices appear here." />
                    } @else {
                      <div class="space-y-2">
                        @for (notice of dash.announcements; track notice.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs space-y-1">
                            <div class="flex items-center justify-between gap-2">
                              <span class="font-semibold">{{ notice.title }}</span>
                              <app-status-badge [label]="notice.category" [tone]="notice.isPinned ? 'warning' : 'neutral'" />
                            </div>
                            <p class="m-0 text-[var(--text-secondary)]">{{ notice.content }}</p>
                          </div>
                        }
                      </div>
                    }
                  </div>

                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Recent Notifications</h3>
                    @if (dash.notifications.length === 0) {
                      <app-empty-state title="No parent notifications" description="Attendance, fee, and academic alerts appear here." />
                    } @else {
                      <div class="space-y-2">
                        @for (n of dash.notifications; track n.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs space-y-1">
                            <div class="flex items-center justify-between">
                              <span class="font-semibold">{{ n.title }}</span>
                              <span class="text-[11px] text-[var(--text-muted)]">{{ n.createdAtUtc | date: 'short' }}</span>
                            </div>
                            <p class="m-0 text-[var(--text-secondary)]">{{ n.body }}</p>
                          </div>
                        }
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- Faculty Communication & Meetings -->
              <p-tabpanel value="communication">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-3">
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Faculty Communication Threads</h3>
                      <p-button label="New Message" icon="pi pi-send" size="small" (onClick)="openMessageDialog()" />
                    </div>
                    @if (dash.facultyMessages.length === 0) {
                      <app-empty-state title="No messages yet" description="Send an inquiry directly to your child's faculty advisor." />
                    } @else {
                      <div class="space-y-3">
                        @for (msg of dash.facultyMessages; track msg.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3.5 text-xs space-y-2">
                            <div class="flex items-center justify-between">
                              <span class="font-semibold text-sm">{{ msg.subject }}</span>
                              <app-status-badge [label]="msg.status" [tone]="msg.status === 'Resolved' ? 'success' : 'info'" />
                            </div>
                            <div class="text-[var(--text-muted)]">To: {{ msg.facultyName }} &bull; {{ msg.sentAtUtc | date: 'short' }}</div>
                            <p class="m-0 text-[var(--text-secondary)]">{{ msg.messageBody }}</p>
                            @if (msg.facultyReply) {
                              <div class="rounded-lg bg-[var(--surface-subtle)] p-2.5 border-l-2 border-[var(--brand-primary)]">
                                <div class="font-semibold">Reply from {{ msg.repliedBy }}:</div>
                                <div>{{ msg.facultyReply }}</div>
                              </div>
                            } @else if (canManageLinks()) {
                              <p-button label="Reply" icon="pi pi-reply" size="small" [text]="true" (onClick)="openReplyDialog(msg)" />
                            }
                          </div>
                        }
                      </div>
                    }
                  </div>

                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Parent-Faculty Meeting Requests</h3>
                      <p-button label="Schedule PTM" icon="pi pi-calendar-plus" size="small" (onClick)="openMeetingDialog()" />
                    </div>
                    @if (dash.meetingRequests.length === 0) {
                      <app-empty-state title="No meeting requests" description="Request an in-person or virtual parent-teacher meeting." />
                    } @else {
                      <div class="space-y-3">
                        @for (mtg of dash.meetingRequests; track mtg.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3.5 text-xs space-y-1.5">
                            <div class="flex items-center justify-between">
                              <span class="font-semibold text-sm">{{ mtg.topic }}</span>
                              <app-status-badge [label]="mtg.status" [tone]="meetingTone(mtg.status)" />
                            </div>
                            <div class="text-[var(--text-muted)]">
                              With {{ mtg.facultyName }} ({{ mtg.meetingMode }}) &bull;
                              {{ (mtg.confirmedDateTimeUtc || mtg.preferredDateTimeUtc) | date: 'medium' }}
                            </div>
                            @if (mtg.meetingLocationOrLink) {
                              <div class="text-[var(--brand-primary)] font-medium">Location/Link: {{ mtg.meetingLocationOrLink }}</div>
                            }
                            @if (mtg.responseNotes) {
                              <div class="text-[var(--text-secondary)]">Notes: {{ mtg.responseNotes }}</div>
                            }
                            @if (canManageLinks() && mtg.status === 'Requested') {
                              <p-button label="Confirm / Respond" icon="pi pi-check" size="small" [text]="true" (onClick)="openRespondMeetingDialog(mtg)" />
                            }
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
      }

      <!-- Pay Fee Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Pay Student Fee" [(visible)]="payDialogOpen" [modal]="true" [style]="{ width: '28rem' }">
        <div class="space-y-3 text-sm">
          <div>Item: <strong>{{ selectedFee?.titleOrNumber }}</strong></div>
          <div>
            <label for="payAmountInput" class="block text-xs font-medium mb-1">Amount ({{ selectedFee?.currencyCode }})</label>
            <input id="payAmountInput" pInputText type="number" [(ngModel)]="payAmount" class="w-full" />
          </div>
          <div>
            <span class="block text-xs font-medium mb-1">Payment Method (No card numbers stored)</span>
            <p-select inputId="payMethodSelect" [options]="['Hosted Online Checkout', 'UPI / Instant Bank', 'ACH Direct']" [(ngModel)]="payMethod" styleClass="w-full" />
          </div>
          <div>
            <label for="payRemarksInput" class="block text-xs font-medium mb-1">Remarks</label>
            <input id="payRemarksInput" pInputText [(ngModel)]="payRemarks" class="w-full" />
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="payDialogOpen = false" />
          <p-button label="Confirm Payment" icon="pi pi-check" [loading]="submitting()" (onClick)="submitPayment()" />
        </ng-template>
      </p-dialog>

      <!-- Message Faculty Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Message Faculty" [(visible)]="msgDialogOpen" [modal]="true" [style]="{ width: '30rem' }">
        <div class="space-y-3 text-sm">
          <div>
            <label for="msgFacInput" class="block text-xs font-medium mb-1">Faculty Name</label>
            <input id="msgFacInput" pInputText [(ngModel)]="msgFacultyName" class="w-full" />
          </div>
          <div>
            <label for="msgSubjInput" class="block text-xs font-medium mb-1">Subject</label>
            <input id="msgSubjInput" pInputText [(ngModel)]="msgSubject" class="w-full" />
          </div>
          <div>
            <label for="msgBodyInput" class="block text-xs font-medium mb-1">Message</label>
            <textarea id="msgBodyInput" pTextarea [(ngModel)]="msgBody" rows="3" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="msgDialogOpen = false" />
          <p-button label="Send Message" icon="pi pi-send" [loading]="submitting()" (onClick)="submitMessage()" />
        </ng-template>
      </p-dialog>

      <!-- Reply Faculty Message Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Faculty Reply" [(visible)]="replyDialogOpen" [modal]="true" [style]="{ width: '28rem' }">
        <div class="space-y-3 text-sm">
          <div>
            <label for="replyBodyInput" class="block text-xs font-medium mb-1">Reply Body</label>
            <textarea id="replyBodyInput" pTextarea [(ngModel)]="replyBody" rows="3" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="replyDialogOpen = false" />
          <p-button label="Send Reply" icon="pi pi-check" [loading]="submitting()" (onClick)="submitReply()" />
        </ng-template>
      </p-dialog>

      <!-- Request Meeting Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Request Parent-Faculty Meeting" [(visible)]="mtgDialogOpen" [modal]="true" [style]="{ width: '30rem' }">
        <div class="space-y-3 text-sm">
          <div>
            <label for="mtgFacInput" class="block text-xs font-medium mb-1">Faculty / Advisor Name</label>
            <input id="mtgFacInput" pInputText [(ngModel)]="mtgFacultyName" class="w-full" />
          </div>
          <div>
            <label for="mtgTopicInput" class="block text-xs font-medium mb-1">Topic</label>
            <input id="mtgTopicInput" pInputText [(ngModel)]="mtgTopic" class="w-full" />
          </div>
          <div>
            <span class="block text-xs font-medium mb-1">Mode</span>
            <p-select inputId="mtgModeSelect" [options]="['In-Person', 'Virtual Video Call', 'Phone Call']" [(ngModel)]="mtgMode" styleClass="w-full" />
          </div>
          <div>
            <label for="mtgNotesInput" class="block text-xs font-medium mb-1">Notes</label>
            <textarea id="mtgNotesInput" pTextarea [(ngModel)]="mtgNotes" rows="2" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="mtgDialogOpen = false" />
          <p-button label="Submit Request" icon="pi pi-calendar-plus" [loading]="submitting()" (onClick)="submitMeetingRequest()" />
        </ng-template>
      </p-dialog>

      <!-- Respond Meeting Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Confirm Parent Meeting" [(visible)]="respondMtgDialogOpen" [modal]="true" [style]="{ width: '28rem' }">
        <div class="space-y-3 text-sm">
          <div>
            <span class="block text-xs font-medium mb-1">Status</span>
            <p-select inputId="respMtgSelect" [options]="['Confirmed', 'Rescheduled', 'Completed', 'Cancelled']" [(ngModel)]="respondMtgStatus" styleClass="w-full" />
          </div>
          <div>
            <label for="respMtgLocInput" class="block text-xs font-medium mb-1">Room or Video Link</label>
            <input id="respMtgLocInput" pInputText [(ngModel)]="respondMtgLocation" class="w-full" />
          </div>
          <div>
            <label for="respMtgNotesInput" class="block text-xs font-medium mb-1">Response Notes</label>
            <textarea id="respMtgNotesInput" pTextarea [(ngModel)]="respondMtgNotes" rows="2" class="w-full"></textarea>
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="respondMtgDialogOpen = false" />
          <p-button label="Update Meeting" icon="pi pi-check" [loading]="submitting()" (onClick)="submitMeetingResponse()" />
        </ng-template>
      </p-dialog>

      <!-- Admin Link Parent Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Link Parent Account to Student" [(visible)]="linkDialogOpen" [modal]="true" [style]="{ width: '30rem' }">
        <div class="space-y-3 text-sm">
          <div>
            <label for="linkEmailInput" class="block text-xs font-medium mb-1">Parent Email</label>
            <input id="linkEmailInput" pInputText [(ngModel)]="linkEmail" class="w-full" />
          </div>
          <div>
            <label for="linkNameInput" class="block text-xs font-medium mb-1">Parent Name</label>
            <input id="linkNameInput" pInputText [(ngModel)]="linkName" class="w-full" />
          </div>
          <div>
            <label for="linkStudentInput" class="block text-xs font-medium mb-1">Student ID (GUID)</label>
            <input id="linkStudentInput" pInputText [(ngModel)]="linkStudentId" class="w-full" />
          </div>
          <div>
            <span class="block text-xs font-medium mb-1">Relationship</span>
            <p-select inputId="linkRelSelect" [options]="['Mother', 'Father', 'Guardian']" [(ngModel)]="linkRelationship" styleClass="w-full" />
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="linkDialogOpen = false" />
          <p-button label="Save Link" icon="pi pi-check" [loading]="submitting()" (onClick)="submitParentLink()" />
        </ng-template>
      </p-dialog>
    </div>
  `
})
export class ParentPortalPage implements OnInit {
  private readonly api = inject(ServicesPortalApiService);
  private readonly collegeContext = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly dashboard = signal<ParentPortalDashboardDto | null>(null);
  protected readonly selectedStudentId = signal<string | null>(null);
  protected readonly activeTab = signal('overview');

  protected formatMoney(val: number, code = 'INR'): string {
    return formatInr(val, code);
  }
  protected readonly canManageLinks = computed(() => this.auth.hasPermission('parent.manage'));

  protected readonly progressChartData = computed<BarDatum[]>(() =>
    (this.dashboard()?.progressTrend ?? []).map((p) => ({
      label: p.label,
      value: Number((p.gpa ?? 0).toFixed(2)),
      subLabel: `${p.attendancePercentage ?? 0}% att · ${p.totalCredits} cr`
    }))
  );

  // Dialog states
  protected payDialogOpen = false;
  protected selectedFee: ParentFeeDueItemDto | null = null;
  protected payAmount = 0;
  protected payMethod = 'Hosted Online Checkout';
  protected payRemarks = 'Parent portal payment';

  protected msgDialogOpen = false;
  protected msgFacultyName = 'Academic Advisor';
  protected msgSubject = '';
  protected msgBody = '';

  protected replyDialogOpen = false;
  protected replyingMsg: ParentFacultyMessageDto | null = null;
  protected replyBody = '';

  protected mtgDialogOpen = false;
  protected mtgFacultyName = 'Academic Advisor';
  protected mtgTopic = '';
  protected mtgMode = 'In-Person';
  protected mtgNotes = '';

  protected respondMtgDialogOpen = false;
  protected respondingMtg: ParentMeetingRequestDto | null = null;
  protected respondMtgStatus: ParentMeetingStatus = 'Confirmed';
  protected respondMtgLocation = 'Faculty Lounge / Meet Link';
  protected respondMtgNotes = '';

  protected linkDialogOpen = false;
  protected linkEmail = '';
  protected linkName = '';
  protected linkStudentId = '';
  protected linkRelationship = 'Guardian';

  ngOnInit(): void {
    void this.loadDashboard();
  }

  protected onCollegeChanged(): void {
    this.selectedStudentId.set(null);
    void this.loadDashboard();
  }

  protected selectStudent(studentId: string): void {
    this.selectedStudentId.set(studentId);
    void this.loadDashboard();
  }

  protected async loadDashboard(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const data = await firstValueFrom(
        this.api.getParentDashboard(this.selectedStudentId(), this.collegeContext.selectedCollegeId())
      );
      this.dashboard.set(data);
      if (data.activeStudent) {
        this.selectedStudentId.set(data.activeStudent.studentId);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected meetingTone(status: ParentMeetingStatus): BadgeTone {
    switch (status) {
      case 'Confirmed':
      case 'Completed':
        return 'success';
      case 'Rescheduled':
        return 'warning';
      case 'Cancelled':
        return 'danger';
      default:
        return 'info';
    }
  }

  protected openPayDialog(due: ParentFeeDueItemDto): void {
    this.selectedFee = due;
    this.payAmount = due.balanceAmount;
    this.payDialogOpen = true;
  }

  protected async submitPayment(): Promise<void> {
    const dash = this.dashboard();
    if (!dash?.activeStudent || !this.selectedFee || this.payAmount <= 0) return;
    this.submitting.set(true);
    try {
      const receipt = await firstValueFrom(
        this.api.payParentFee({
          collegeId: this.collegeContext.selectedCollegeId(),
          studentId: dash.activeStudent.studentId,
          feeInvoiceId: this.selectedFee.sourceType === 'Invoice' ? this.selectedFee.id : null,
          studentFeeItemId: this.selectedFee.sourceType === 'FeeItem' ? this.selectedFee.id : null,
          amount: Number(this.payAmount),
          paymentMethodSummary: this.payMethod,
          remarks: this.payRemarks
        })
      );
      this.payDialogOpen = false;
      this.toast.success('Payment verified', `Receipt ${receipt.receiptNumber} issued.`);
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Payment failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openMessageDialog(): void {
    const firstFac = this.dashboard()?.availableFaculty[0];
    this.msgFacultyName = firstFac?.fullName ?? 'Class Advisor';
    this.msgSubject = '';
    this.msgBody = '';
    this.msgDialogOpen = true;
  }

  protected async submitMessage(): Promise<void> {
    const stu = this.dashboard()?.activeStudent;
    if (!stu || !this.msgSubject.trim() || !this.msgBody.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.sendFacultyMessage({
          collegeId: this.collegeContext.selectedCollegeId(),
          studentId: stu.studentId,
          facultyName: this.msgFacultyName,
          subject: this.msgSubject,
          messageBody: this.msgBody
        })
      );
      this.msgDialogOpen = false;
      this.toast.success('Message sent', 'Faculty advisor has been notified.');
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Unable to send message', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openReplyDialog(msg: ParentFacultyMessageDto): void {
    this.replyingMsg = msg;
    this.replyBody = '';
    this.replyDialogOpen = true;
  }

  protected async submitReply(): Promise<void> {
    if (!this.replyingMsg || !this.replyBody.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.replyFacultyMessage(this.replyingMsg.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          replyBody: this.replyBody,
          markResolved: true
        })
      );
      this.replyDialogOpen = false;
      this.toast.success('Reply saved', 'Parent thread updated.');
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Reply failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openMeetingDialog(): void {
    const firstFac = this.dashboard()?.availableFaculty[0];
    this.mtgFacultyName = firstFac?.fullName ?? 'Academic Mentor';
    this.mtgTopic = '';
    this.mtgNotes = '';
    this.mtgDialogOpen = true;
  }

  protected async submitMeetingRequest(): Promise<void> {
    const stu = this.dashboard()?.activeStudent;
    if (!stu || !this.mtgTopic.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.requestMeeting({
          collegeId: this.collegeContext.selectedCollegeId(),
          studentId: stu.studentId,
          facultyName: this.mtgFacultyName,
          topic: this.mtgTopic,
          notes: this.mtgNotes || null,
          preferredDateTimeUtc: new Date(Date.now() + 86400000).toISOString(),
          meetingMode: this.mtgMode
        })
      );
      this.mtgDialogOpen = false;
      this.toast.success('Meeting requested', 'Faculty confirmation pending.');
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Request failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openRespondMeetingDialog(mtg: ParentMeetingRequestDto): void {
    this.respondingMtg = mtg;
    this.respondMtgStatus = 'Confirmed';
    this.respondMtgDialogOpen = true;
  }

  protected async submitMeetingResponse(): Promise<void> {
    if (!this.respondingMtg) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.respondMeeting(this.respondingMtg.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          status: this.respondMtgStatus,
          meetingLocationOrLink: this.respondMtgLocation,
          responseNotes: this.respondMtgNotes
        })
      );
      this.respondMtgDialogOpen = false;
      this.toast.success('Meeting updated', 'Parent notification dispatched.');
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Update failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected openLinkDialog(): void {
    this.linkStudentId = this.dashboard()?.activeStudent?.studentId ?? '';
    this.linkDialogOpen = true;
  }

  protected async submitParentLink(): Promise<void> {
    if (!this.linkEmail.trim() || !this.linkName.trim() || !this.linkStudentId.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.linkParentStudent({
          collegeId: this.collegeContext.selectedCollegeId(),
          parentEmail: this.linkEmail,
          parentName: this.linkName,
          studentId: this.linkStudentId,
          relationship: this.linkRelationship,
          canViewAcademics: true,
          canPayFees: true,
          canRequestMeetings: true
        })
      );
      this.linkDialogOpen = false;
      this.toast.success('Parent linked', 'Guardian access enabled.');
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Link failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }
}
