import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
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
import { NotificationCenterApiService } from '@core/notifications/notification-center-api.service';
import { NotificationCenterService } from '@core/notifications/notification-center.service';
import {
  NotificationAnalyticsDto,
  NotificationChannel,
  NotificationDeadLetterDto,
  NotificationDeliveryStatus,
  NotificationEventType,
  NotificationMessageDto,
  NotificationPriority,
  NotificationTemplateDto,
  ScheduledAutomationJobDto,
  TenantChannelConfigurationDto,
  UserNotificationPreferenceDto
} from '@core/notifications/notification-center.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-notification-center-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    TextareaModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    StatusBadgeComponent,
    BarChartComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Notification & Automation Engine"
        title="Notification Center, Channels, Templates & Dead-Letter Queue"
        subtitle="Real-time SignalR & SSE alerts across Email, SMS, In-App, Push, and authorized WhatsApp with idempotent outbox retries and scheduled automation."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="Mark All Read" icon="pi pi-check-circle" severity="secondary" [outlined]="true" size="small" (onClick)="markAllRead()" />
          @if (canManage()) {
            <p-button label="Process Queue" icon="pi pi-sync" severity="secondary" [outlined]="true" size="small" [loading]="submitting()" (onClick)="processQueue()" />
            <p-button label="Dispatch / Bulk" icon="pi pi-send" size="small" (onClick)="openDispatchDialog()" />
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && inbox().length === 0 && !analytics()) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        @if (analytics(); as an) {
          <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <app-metric-card label="Unread In-App" [value]="'' + an.unreadInAppCount" [hint]="an.collegeName" icon="pi pi-bell" />
            <app-metric-card label="Delivered Messages" [value]="an.deliveredCount + ' / ' + an.totalMessages" [hint]="an.queuedOrScheduledCount + ' queued/scheduled'" icon="pi pi-check" />
            <app-metric-card label="Retrying &amp; Dead-Letter" [value]="an.retryingCount + ' / ' + an.deadLetterCount" hint="Exponential backoff &amp; DLQ replay" icon="pi pi-exclamation-triangle" />
            <app-metric-card label="Automation Jobs" [value]="'' + an.activeAutomationJobsCount" hint="Active Worker &amp; Hangfire schedules" icon="pi pi-clock" />
          </div>

          @if (channelBars().length > 0) {
            <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
              <h2 class="text-sm font-semibold m-0">Delivery Throughput by Channel</h2>
              <app-bar-chart [data]="channelBars()" ariaLabel="Delivered notifications by channel" />
            </section>
          }
        }

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs">
          <p-tabs value="0">
            <p-tablist>
              <p-tab value="0">Inbox ({{ inbox().length }})</p-tab>
              <p-tab value="1">My Preferences</p-tab>
              @if (canReadStaff()) {
                <p-tab value="2">Templates &amp; Channels</p-tab>
                <p-tab value="3">History &amp; Dead Letters ({{ deadLetters().length }})</p-tab>
                <p-tab value="4">Automation Jobs ({{ automationJobs().length }})</p-tab>
              }
            </p-tablist>

            <p-tabpanels>
              <p-tabpanel value="0">
                <div class="space-y-3 pt-4">
                  @if (inbox().length === 0) {
                    <app-empty-state title="Inbox is empty" description="Real-time alerts from admissions, fee reminders, exams, results, library, and announcements appear here." />
                  } @else {
                    @for (msg of inbox(); track msg.id) {
                      <div
                        class="rounded-xl border p-4 transition-all flex flex-wrap items-start justify-between gap-3"
                        [class]="msg.readAtUtc ? 'border-[var(--border-subtle)]' : 'border-indigo-500/40 bg-indigo-500/5'"
                      >
                        <div class="space-y-1">
                          <div class="flex items-center gap-2">
                            <span class="font-semibold text-sm">{{ msg.subject }}</span>
                            <app-status-badge [label]="msg.eventType" tone="info" />
                            @if (!msg.readAtUtc) {
                              <app-status-badge label="Unread" tone="warning" />
                            }
                          </div>
                          <p class="text-xs text-[var(--text-secondary)] m-0">{{ msg.body }}</p>
                          <div class="text-[11px] text-[var(--text-muted)] font-mono-code">{{ (msg.deliveredAtUtc || msg.createdAtUtc) | date:'short' }}</div>
                        </div>
                        @if (!msg.readAtUtc) {
                          <p-button label="Mark Read" size="small" severity="secondary" [outlined]="true" (onClick)="markRead(msg)" />
                        }
                      </div>
                    }
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="1">
                <div class="space-y-4 pt-4">
                  <div class="overflow-x-auto">
                    <table class="w-full text-sm text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                          <th class="py-2 pr-4">Event Type</th>
                          <th class="py-2 pr-4 text-center">In-App</th>
                          <th class="py-2 pr-4 text-center">Email</th>
                          <th class="py-2 pr-4 text-center">SMS</th>
                          <th class="py-2 pr-4 text-center">Push</th>
                          <th class="py-2 pr-4 text-center">WhatsApp</th>
                          <th class="py-2 text-right">Save</th>
                        </tr>
                      </thead>
                      <tbody class="divide-y divide-[var(--border-subtle)]">
                        @for (p of preferences(); track p.eventType) {
                          <tr>
                            <td class="py-2.5 pr-4 font-medium">{{ p.eventType }}</td>
                            <td class="py-2.5 pr-4 text-center"><p-checkbox [(ngModel)]="p.enableInApp" [binary]="true" /></td>
                            <td class="py-2.5 pr-4 text-center"><p-checkbox [(ngModel)]="p.enableEmail" [binary]="true" /></td>
                            <td class="py-2.5 pr-4 text-center"><p-checkbox [(ngModel)]="p.enableSms" [binary]="true" /></td>
                            <td class="py-2.5 pr-4 text-center"><p-checkbox [(ngModel)]="p.enablePush" [binary]="true" /></td>
                            <td class="py-2.5 pr-4 text-center"><p-checkbox [(ngModel)]="p.enableWhatsApp" [binary]="true" /></td>
                            <td class="py-2.5 text-right">
                              <p-button label="Save" size="small" severity="secondary" [outlined]="true" (onClick)="savePreference(p)" />
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                </div>
              </p-tabpanel>

              @if (canReadStaff()) {
                <p-tabpanel value="2">
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                    <div class="space-y-3">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">Channel Gateways &amp; Authorization</h3>
                      </div>
                      @for (ch of channels(); track ch.channel) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex flex-wrap items-center justify-between gap-2 text-xs">
                          <div>
                            <div class="font-semibold text-sm">{{ ch.channel }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ ch.providerName }})</span></div>
                            <div class="text-[var(--text-muted)]">Max Retries {{ ch.maxRetries }} &bull; Base Backoff {{ ch.baseRetryDelaySeconds }}s &bull; Limit {{ ch.dailyRateLimit }}/day</div>
                          </div>
                          <div class="flex items-center gap-2">
                            <app-status-badge [label]="ch.isEnabled && ch.isAuthorized ? 'Authorized & Active' : 'Disabled / Unauthorized'" [tone]="ch.isEnabled && ch.isAuthorized ? 'success' : 'warning'" />
                            @if (canManage()) {
                              <p-button [label]="ch.isEnabled && ch.isAuthorized ? 'Disable' : 'Authorize'" size="small" severity="secondary" [outlined]="true" (onClick)="toggleChannel(ch)" />
                            }
                          </div>
                        </div>
                      }
                    </div>

                    <div class="space-y-3">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">Tenant Notification Templates</h3>
                        @if (canManage()) {
                          <p-button label="New Template" icon="pi pi-plus" size="small" (onClick)="openTemplateDialog()" />
                        }
                      </div>
                      @if (templates().length === 0) {
                        <app-empty-state title="No custom templates" [description]="'Create tenant-branded templates with {{placeholder}} variables for Email, SMS, Push, In-App, and WhatsApp.'" />
                      } @else {
                        <div class="space-y-2">
                          @for (t of templates(); track t.id) {
                            <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs space-y-1">
                              <div class="flex items-center justify-between">
                                <span class="font-semibold text-sm">{{ t.name }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ t.code }})</span></span>
                                <app-status-badge [label]="t.channel" tone="info" />
                              </div>
                              <div class="text-[var(--text-muted)]">{{ t.eventType }} &bull; Subject: {{ t.subjectTemplate }}</div>
                            </div>
                          }
                        </div>
                      }
                    </div>
                  </div>
                </p-tabpanel>

                <p-tabpanel value="3">
                  <div class="space-y-6 pt-4">
                    <div class="space-y-3">
                      <h3 class="text-sm font-semibold m-0">Dead-Letter Queue ({{ deadLetters().length }})</h3>
                      @if (deadLetters().length === 0) {
                        <app-empty-state title="Dead-letter queue is clean" description="Failed notifications that exhaust retry backoff move here for operator inspection and replay." />
                      } @else {
                        <div class="space-y-2">
                          @for (d of deadLetters(); track d.id) {
                            <div class="rounded-xl border border-rose-500/30 bg-rose-500/5 p-3 flex flex-wrap items-center justify-between gap-2 text-xs">
                              <div>
                                <div class="font-semibold text-sm">{{ d.channel }} &bull; {{ d.eventType }} <span class="font-mono-code text-xs">({{ d.idempotencyKey }})</span></div>
                                <div class="text-rose-600 dark:text-rose-400">{{ d.failureReason }} ({{ d.retryCount }} retries)</div>
                              </div>
                              @if (!d.requeuedAtUtc && canManage()) {
                                <p-button label="Replay Message" icon="pi pi-refresh" size="small" (onClick)="openReplayDialog(d)" />
                              } @else if (d.requeuedAtUtc) {
                                <app-status-badge label="Requeued" tone="success" />
                              }
                            </div>
                          }
                        </div>
                      }
                    </div>

                    <div class="space-y-3">
                      <h3 class="text-sm font-semibold m-0">Recent Delivery Audit History</h3>
                      @if (history().length === 0) {
                        <app-empty-state title="No delivery history" description="Dispatched and scheduled notification records appear here." />
                      } @else {
                        <div class="overflow-x-auto">
                          <table class="w-full text-sm text-left border-collapse">
                            <thead>
                              <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                                <th class="py-2 pr-4">Channel &amp; Event</th>
                                <th class="py-2 pr-4">Recipient</th>
                                <th class="py-2 pr-4">Subject</th>
                                <th class="py-2 pr-4">Status</th>
                                <th class="py-2 text-right">Retries</th>
                              </tr>
                            </thead>
                            <tbody class="divide-y divide-[var(--border-subtle)]">
                              @for (h of history(); track h.id) {
                                <tr>
                                  <td class="py-2.5 pr-4 text-xs">{{ h.channel }} &bull; {{ h.eventType }}</td>
                                  <td class="py-2.5 pr-4 text-xs font-mono-code">{{ h.recipientAddress }}</td>
                                  <td class="py-2.5 pr-4">{{ h.subject }}</td>
                                  <td class="py-2.5 pr-4"><app-status-badge [label]="h.status" [tone]="statusTone(h.status)" /></td>
                                  <td class="py-2.5 text-right font-mono-code text-xs">{{ h.retryCount }}/{{ h.maxRetries }}</td>
                                </tr>
                              }
                            </tbody>
                          </table>
                        </div>
                      }
                    </div>
                  </div>
                </p-tabpanel>

                <p-tabpanel value="4">
                  <div class="space-y-4 pt-4">
                    <div class="flex justify-end">
                      @if (canManage()) {
                        <p-button label="Schedule Automation Job" icon="pi pi-plus" size="small" (onClick)="openJobDialog()" />
                      }
                    </div>
                    @if (automationJobs().length === 0) {
                      <app-empty-state title="No scheduled automation jobs" description="Configure recurring reminder sweeps for fee dues, attendance shortages, library returns, or exam alerts." />
                    } @else {
                      <div class="space-y-2">
                        @for (job of automationJobs(); track job.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex flex-wrap items-center justify-between gap-3">
                            <div class="text-xs space-y-1">
                              <div class="font-semibold text-sm">{{ job.name }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ job.jobKey }})</span></div>
                              <div class="text-[var(--text-muted)]">{{ job.eventType }} &bull; {{ job.targetChannelsCsv }} &bull; Every {{ job.intervalMinutes }}m &bull; Runs: {{ job.executionCount }}</div>
                            </div>
                            <div class="flex items-center gap-2">
                              <app-status-badge [label]="job.status" [tone]="job.status === 'Scheduled' ? 'info' : 'success'" />
                              @if (canManage()) {
                                <p-button label="Run Now" icon="pi pi-play" size="small" severity="secondary" [outlined]="true" [loading]="submitting()" (onClick)="runJob(job)" />
                              }
                            </div>
                          </div>
                        }
                      </div>
                    }
                  </div>
                </p-tabpanel>
              }
            </p-tabpanels>
          </p-tabs>
        </section>
      }
    </div>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Dispatch Notification" [(visible)]="showDispatchDialog" [modal]="true" [style]="{ width: '32rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div><label for="dsEvent" class="block text-xs font-medium mb-1">Event Type</label><p-select inputId="dsEvent" class="w-full" [options]="eventTypes" optionLabel="label" optionValue="value" [(ngModel)]="dispatchForm.eventType" /></div>
          <div><label for="dsChannel" class="block text-xs font-medium mb-1">Channel</label><p-select inputId="dsChannel" class="w-full" [options]="channelOptions" optionLabel="label" optionValue="value" [(ngModel)]="dispatchForm.channel" /></div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="dsAddr" class="block text-xs font-medium mb-1">Recipient Address *</label><input id="dsAddr" pInputText class="w-full" [(ngModel)]="dispatchForm.recipientAddress" placeholder="user@college.edu or +1555..." /></div>
          <div><label for="dsName" class="block text-xs font-medium mb-1">Recipient Name</label><input id="dsName" pInputText class="w-full" [(ngModel)]="dispatchForm.recipientName" /></div>
        </div>
        <div><label for="dsSubj" class="block text-xs font-medium mb-1">Subject *</label><input id="dsSubj" pInputText class="w-full" [(ngModel)]="dispatchForm.subject" /></div>
        <div><label for="dsBody" class="block text-xs font-medium mb-1">Message Body *</label><textarea id="dsBody" pTextarea class="w-full" rows="3" [(ngModel)]="dispatchForm.body"></textarea></div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showDispatchDialog.set(false)" />
          <p-button label="Send Now" icon="pi pi-send" [loading]="submitting()" (onClick)="submitDispatch()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Create Notification Template" [(visible)]="showTemplateDialog" [modal]="true" [style]="{ width: '32rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div><label for="tplCode" class="block text-xs font-medium mb-1">Code *</label><input id="tplCode" pInputText class="w-full" [(ngModel)]="templateForm.code" placeholder="FEE-DUE-REMINDER" /></div>
          <div><label for="tplCh" class="block text-xs font-medium mb-1">Channel</label><p-select inputId="tplCh" class="w-full" [options]="channelOptions" optionLabel="label" optionValue="value" [(ngModel)]="templateForm.channel" /></div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="tplName" class="block text-xs font-medium mb-1">Template Name *</label><input id="tplName" pInputText class="w-full" [(ngModel)]="templateForm.name" /></div>
          <div><label for="tplEv" class="block text-xs font-medium mb-1">Event Type</label><p-select inputId="tplEv" class="w-full" [options]="eventTypes" optionLabel="label" optionValue="value" [(ngModel)]="templateForm.eventType" /></div>
        </div>
        <div><label for="tplSubj" class="block text-xs font-medium mb-1">Subject Template *</label><input id="tplSubj" pInputText class="w-full" [(ngModel)]="templateForm.subjectTemplate" /></div>
        <div><label for="tplBody" class="block text-xs font-medium mb-1">Body Template *</label><textarea id="tplBody" pTextarea class="w-full" rows="3" [(ngModel)]="templateForm.bodyTemplate"></textarea></div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showTemplateDialog.set(false)" />
          <p-button label="Save Template" icon="pi pi-check" [loading]="submitting()" (onClick)="submitTemplate()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Schedule Automation Job" [(visible)]="showJobDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div><label for="jobKey" class="block text-xs font-medium mb-1">Job Key *</label><input id="jobKey" pInputText class="w-full" [(ngModel)]="jobForm.jobKey" placeholder="FEE-REMIND-DAILY" /></div>
          <div><label for="jobEv" class="block text-xs font-medium mb-1">Event Type</label><p-select inputId="jobEv" class="w-full" [options]="eventTypes" optionLabel="label" optionValue="value" [(ngModel)]="jobForm.eventType" /></div>
        </div>
        <div><label for="jobName" class="block text-xs font-medium mb-1">Job Name *</label><input id="jobName" pInputText class="w-full" [(ngModel)]="jobForm.name" /></div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="jobCh" class="block text-xs font-medium mb-1">Channels CSV</label><input id="jobCh" pInputText class="w-full" [(ngModel)]="jobForm.targetChannelsCsv" /></div>
          <div><label for="jobMin" class="block text-xs font-medium mb-1">Interval (Minutes)</label><input id="jobMin" pInputText type="number" class="w-full" [(ngModel)]="jobForm.intervalMinutes" /></div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showJobDialog.set(false)" />
          <p-button label="Schedule Job" icon="pi pi-clock" [loading]="submitting()" (onClick)="submitJob()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Replay Dead-Letter Notification" [(visible)]="showReplayDialog" [modal]="true" [style]="{ width: '26rem' }">
      <div class="space-y-4 pt-2">
        <div><label for="dlAddr" class="block text-xs font-medium mb-1">Corrected Recipient Address (optional)</label><input id="dlAddr" pInputText class="w-full" [(ngModel)]="replayAddress" placeholder="Leave blank or fix bouncing address" /></div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showReplayDialog.set(false)" />
          <p-button label="Replay Now" icon="pi pi-refresh" [loading]="submitting()" (onClick)="submitReplay()" />
        </div>
      </div>
    </p-dialog>
  `
})
export class NotificationCenterPage implements OnInit {
  private readonly api = inject(NotificationCenterApiService);
  private readonly live = inject(NotificationCenterService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);

  protected readonly inbox = signal<NotificationMessageDto[]>([]);
  protected readonly preferences = signal<UserNotificationPreferenceDto[]>([]);
  protected readonly templates = signal<NotificationTemplateDto[]>([]);
  protected readonly channels = signal<TenantChannelConfigurationDto[]>([]);
  protected readonly history = signal<NotificationMessageDto[]>([]);
  protected readonly deadLetters = signal<NotificationDeadLetterDto[]>([]);
  protected readonly automationJobs = signal<ScheduledAutomationJobDto[]>([]);
  protected readonly analytics = signal<NotificationAnalyticsDto | null>(null);

  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly showDispatchDialog = signal(false);
  protected readonly showTemplateDialog = signal(false);
  protected readonly showJobDialog = signal(false);
  protected readonly showReplayDialog = signal(false);
  protected selectedDeadLetter: NotificationDeadLetterDto | null = null;
  protected replayAddress = '';

  protected readonly eventTypes: { label: string; value: NotificationEventType }[] = [
    { label: 'College Announcement', value: 'CollegeAnnouncement' },
    { label: 'Admission Update', value: 'AdmissionUpdate' },
    { label: 'Fee Reminder', value: 'FeeReminder' },
    { label: 'Attendance Alert', value: 'AttendanceAlert' },
    { label: 'Exam Announcement', value: 'ExamAnnouncement' },
    { label: 'Result Published', value: 'ResultPublished' },
    { label: 'Assignment Deadline', value: 'AssignmentDeadline' },
    { label: 'Leave Approval', value: 'LeaveApproval' },
    { label: 'Library Reminder', value: 'LibraryReminder' }
  ];

  protected readonly channelOptions: { label: string; value: NotificationChannel }[] = [
    { label: 'In-App (Live)', value: 'InApp' },
    { label: 'Email', value: 'Email' },
    { label: 'SMS', value: 'Sms' },
    { label: 'Push', value: 'Push' },
    { label: 'WhatsApp', value: 'WhatsApp' }
  ];

  protected dispatchForm = {
    eventType: 'CollegeAnnouncement' as NotificationEventType,
    channel: 'InApp' as NotificationChannel,
    recipientAddress: '',
    recipientName: '',
    subject: '',
    body: ''
  };
  protected templateForm = {
    code: '',
    name: '',
    eventType: 'FeeReminder' as NotificationEventType,
    channel: 'Email' as NotificationChannel,
    subjectTemplate: 'Reminder: {{studentName}}',
    bodyTemplate: 'Dear {{studentName}}, please review your due amount {{amount}}.'
  };
  protected jobForm = {
    jobKey: '',
    name: '',
    eventType: 'FeeReminder' as NotificationEventType,
    targetChannelsCsv: 'InApp,Email',
    intervalMinutes: 1440
  };

  protected readonly canReadStaff = () => this.auth.hasPermission('notifications.read');
  protected readonly canManage = () => this.auth.hasPermission('notifications.manage');

  protected readonly channelBars = computed<BarDatum[]>(() =>
    (this.analytics()?.byChannel ?? []).map((c) => ({
      label: c.channel,
      value: c.deliveredCount,
      subLabel: `${c.deadLetteredCount} DLQ`
    }))
  );

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const inboxP = firstValueFrom(this.api.getInbox(collegeId));
      const prefsP = firstValueFrom(this.api.getPreferences(collegeId));

      if (this.canReadStaff()) {
        const [inbox, prefs, tpls, chs, hist, dlq, jobs, an] = await Promise.all([
          inboxP,
          prefsP,
          firstValueFrom(this.api.getTemplates(collegeId)),
          firstValueFrom(this.api.getChannels(collegeId)),
          firstValueFrom(this.api.getHistory(collegeId)),
          firstValueFrom(this.api.getDeadLetters(collegeId)),
          firstValueFrom(this.api.getAutomationJobs(collegeId)),
          firstValueFrom(this.api.getAnalytics(collegeId))
        ]);
        this.inbox.set(inbox);
        this.preferences.set(prefs);
        this.templates.set(tpls);
        this.channels.set(chs);
        this.history.set(hist);
        this.deadLetters.set(dlq);
        this.automationJobs.set(jobs);
        this.analytics.set(an);
      } else {
        const [inbox, prefs] = await Promise.all([inboxP, prefsP]);
        this.inbox.set(inbox);
        this.preferences.set(prefs);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async markRead(msg: NotificationMessageDto): Promise<void> {
    await this.live.markAsRead(msg.id);
    await this.loadAll();
  }

  async markAllRead(): Promise<void> {
    await this.live.markAllAsRead();
    this.notify.success('All notifications marked read');
    await this.loadAll();
  }

  async savePreference(p: UserNotificationPreferenceDto): Promise<void> {
    try {
      await firstValueFrom(
        this.api.upsertPreference({
          collegeId: this.context.selectedCollegeId(),
          eventType: p.eventType,
          enableInApp: p.enableInApp,
          enableEmail: p.enableEmail,
          enableSms: p.enableSms,
          enablePush: p.enablePush,
          enableWhatsApp: p.enableWhatsApp
        })
      );
      this.notify.success(`Preferences saved for ${p.eventType}`);
    } catch (err) {
      this.notify.error('Save failed', parseApiError(err).detail);
    }
  }

  async toggleChannel(ch: TenantChannelConfigurationDto): Promise<void> {
    const enable = !(ch.isEnabled && ch.isAuthorized);
    try {
      await firstValueFrom(
        this.api.upsertChannel({
          collegeId: this.context.selectedCollegeId(),
          channel: ch.channel,
          isEnabled: enable,
          isAuthorized: enable,
          providerName: ch.providerName,
          senderIdentifier: ch.senderIdentifier ?? null,
          maxRetries: ch.maxRetries,
          baseRetryDelaySeconds: ch.baseRetryDelaySeconds,
          dailyRateLimit: ch.dailyRateLimit
        })
      );
      this.notify.success(`${ch.channel} ${enable ? 'authorized' : 'disabled'}`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Update failed', parseApiError(err).detail);
    }
  }

  openDispatchDialog(): void {
    this.dispatchForm = { eventType: 'CollegeAnnouncement', channel: 'InApp', recipientAddress: '', recipientName: '', subject: '', body: '' };
    this.showDispatchDialog.set(true);
  }

  async submitDispatch(): Promise<void> {
    if (!this.dispatchForm.recipientAddress.trim() || !this.dispatchForm.subject.trim() || !this.dispatchForm.body.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.dispatch({
          collegeId: this.context.selectedCollegeId(),
          eventType: this.dispatchForm.eventType,
          channel: this.dispatchForm.channel,
          priority: 'Normal' as NotificationPriority,
          recipientAddress: this.dispatchForm.recipientAddress.trim(),
          recipientName: this.dispatchForm.recipientName.trim() || this.dispatchForm.recipientAddress.trim(),
          subject: this.dispatchForm.subject.trim(),
          body: this.dispatchForm.body.trim(),
          dispatchImmediately: true
        })
      );
      this.showDispatchDialog.set(false);
      this.notify.success('Notification dispatched');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Dispatch failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openTemplateDialog(): void {
    this.showTemplateDialog.set(true);
  }

  async submitTemplate(): Promise<void> {
    if (!this.templateForm.code.trim() || !this.templateForm.name.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.upsertTemplate({
          collegeId: this.context.selectedCollegeId(),
          code: this.templateForm.code.trim(),
          name: this.templateForm.name.trim(),
          eventType: this.templateForm.eventType,
          channel: this.templateForm.channel,
          subjectTemplate: this.templateForm.subjectTemplate,
          bodyTemplate: this.templateForm.bodyTemplate,
          locale: 'en-IN'
        })
      );
      this.showTemplateDialog.set(false);
      this.notify.success('Template saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Save failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openJobDialog(): void {
    this.jobForm = { jobKey: '', name: '', eventType: 'FeeReminder', targetChannelsCsv: 'InApp,Email', intervalMinutes: 1440 };
    this.showJobDialog.set(true);
  }

  async submitJob(): Promise<void> {
    if (!this.jobForm.jobKey.trim() || !this.jobForm.name.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createAutomationJob({
          collegeId: this.context.selectedCollegeId(),
          jobKey: this.jobForm.jobKey.trim(),
          name: this.jobForm.name.trim(),
          eventType: this.jobForm.eventType,
          targetChannelsCsv: this.jobForm.targetChannelsCsv.trim() || 'InApp,Email',
          cronOrIntervalLabel: `Every ${this.jobForm.intervalMinutes}m`,
          intervalMinutes: Number(this.jobForm.intervalMinutes),
          isRecurring: true
        })
      );
      this.showJobDialog.set(false);
      this.notify.success('Automation job scheduled');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Schedule failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async runJob(job: ScheduledAutomationJobDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.runAutomationJobNow(job.id, this.context.selectedCollegeId()));
      this.notify.success('Automation job executed');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Run failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async processQueue(): Promise<void> {
    this.submitting.set(true);
    try {
      const res = await firstValueFrom(this.api.processQueue(this.context.selectedCollegeId()));
      this.notify.success('Queue processed', `${res.deliveredCount} delivered, ${res.retryingCount} retrying, ${res.deadLetteredCount} DLQ.`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Process failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openReplayDialog(d: NotificationDeadLetterDto): void {
    this.selectedDeadLetter = d;
    this.replayAddress = '';
    this.showReplayDialog.set(true);
  }

  async submitReplay(): Promise<void> {
    if (!this.selectedDeadLetter) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.replayDeadLetter(this.selectedDeadLetter.id, {
          collegeId: this.context.selectedCollegeId(),
          updatedRecipientAddress: this.replayAddress.trim() || null,
          dispatchImmediately: true
        })
      );
      this.showReplayDialog.set(false);
      this.notify.success('Dead-letter message replayed');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Replay failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected statusTone(s: NotificationDeliveryStatus): BadgeTone {
    switch (s) {
      case 'Delivered': return 'success';
      case 'Queued':
      case 'Scheduled':
      case 'Processing': return 'info';
      case 'Retrying': return 'warning';
      case 'Failed':
      case 'DeadLettered': return 'danger';
      case 'SuppressedByPreference': return 'neutral';
    }
  }
}
