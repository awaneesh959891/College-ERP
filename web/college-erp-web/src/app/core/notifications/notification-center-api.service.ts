import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { SKIP_ERROR_TOAST } from '@core/http/http-context.tokens';
import {
  BulkNotificationRequest,
  CreateAutomationJobRequest,
  CreateNotificationTemplateRequest,
  DispatchNotificationRequest,
  NotificationAnalyticsDto,
  NotificationChannel,
  NotificationDeadLetterDto,
  NotificationDeliveryStatus,
  NotificationMessageDto,
  NotificationTemplateDto,
  QueueProcessSummaryDto,
  ScheduledAutomationJobDto,
  TenantChannelConfigurationDto,
  UpsertChannelConfigRequest,
  UserNotificationPreferenceDto
} from './notification-center.models';

@Injectable({ providedIn: 'root' })
export class NotificationCenterApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/notifications`;

  private params(collegeId?: string | null): HttpParams {
    let p = new HttpParams();
    if (collegeId) p = p.set('collegeId', collegeId);
    return p;
  }

  getInbox(collegeId?: string | null, take = 50, silent = false): Observable<NotificationMessageDto[]> {
    return this.http.get<NotificationMessageDto[]>(`${this.baseUrl}/inbox`, {
      params: this.params(collegeId).set('take', take),
      context: silent ? new HttpContext().set(SKIP_ERROR_TOAST, true) : undefined
    });
  }

  getUnreadCount(collegeId?: string | null, silent = false): Observable<number> {
    return this.http.get<number>(`${this.baseUrl}/unread-count`, {
      params: this.params(collegeId),
      context: silent ? new HttpContext().set(SKIP_ERROR_TOAST, true) : undefined
    });
  }

  markAsRead(messageId: string, collegeId?: string | null): Observable<NotificationMessageDto> {
    return this.http.post<NotificationMessageDto>(
      `${this.baseUrl}/inbox/${messageId}/read`,
      {},
      { params: this.params(collegeId) }
    );
  }

  markAllAsRead(collegeId?: string | null): Observable<number> {
    return this.http.post<number>(`${this.baseUrl}/inbox/read-all`, {}, { params: this.params(collegeId) });
  }

  getPreferences(collegeId?: string | null): Observable<UserNotificationPreferenceDto[]> {
    return this.http.get<UserNotificationPreferenceDto[]>(`${this.baseUrl}/preferences`, {
      params: this.params(collegeId)
    });
  }

  upsertPreference(payload: {
    collegeId?: string | null;
    eventType: UserNotificationPreferenceDto['eventType'];
    enableInApp: boolean;
    enableEmail: boolean;
    enableSms: boolean;
    enablePush: boolean;
    enableWhatsApp: boolean;
  }): Observable<UserNotificationPreferenceDto> {
    return this.http.put<UserNotificationPreferenceDto>(`${this.baseUrl}/preferences`, payload);
  }

  getTemplates(collegeId?: string | null): Observable<NotificationTemplateDto[]> {
    return this.http.get<NotificationTemplateDto[]>(`${this.baseUrl}/templates`, {
      params: this.params(collegeId)
    });
  }

  upsertTemplate(payload: CreateNotificationTemplateRequest): Observable<NotificationTemplateDto> {
    return this.http.post<NotificationTemplateDto>(`${this.baseUrl}/templates`, payload);
  }

  getChannels(collegeId?: string | null): Observable<TenantChannelConfigurationDto[]> {
    return this.http.get<TenantChannelConfigurationDto[]>(`${this.baseUrl}/channels`, {
      params: this.params(collegeId)
    });
  }

  upsertChannel(payload: UpsertChannelConfigRequest): Observable<TenantChannelConfigurationDto> {
    return this.http.put<TenantChannelConfigurationDto>(`${this.baseUrl}/channels`, payload);
  }

  dispatch(payload: DispatchNotificationRequest): Observable<NotificationMessageDto> {
    return this.http.post<NotificationMessageDto>(`${this.baseUrl}/dispatch`, payload);
  }

  dispatchBulk(payload: BulkNotificationRequest): Observable<NotificationMessageDto[]> {
    return this.http.post<NotificationMessageDto[]>(`${this.baseUrl}/dispatch/bulk`, payload);
  }

  getHistory(
    collegeId?: string | null,
    channel?: NotificationChannel | null,
    status?: NotificationDeliveryStatus | null
  ): Observable<NotificationMessageDto[]> {
    let p = this.params(collegeId);
    if (channel) p = p.set('channel', channel);
    if (status) p = p.set('status', status);
    return this.http.get<NotificationMessageDto[]>(`${this.baseUrl}/history`, { params: p });
  }

  getDeadLetters(collegeId?: string | null): Observable<NotificationDeadLetterDto[]> {
    return this.http.get<NotificationDeadLetterDto[]>(`${this.baseUrl}/dead-letters`, {
      params: this.params(collegeId)
    });
  }

  replayDeadLetter(
    deadLetterId: string,
    payload: { collegeId?: string | null; updatedRecipientAddress?: string | null; dispatchImmediately?: boolean }
  ): Observable<NotificationMessageDto> {
    return this.http.post<NotificationMessageDto>(`${this.baseUrl}/dead-letters/${deadLetterId}/replay`, payload);
  }

  processQueue(collegeId?: string | null): Observable<QueueProcessSummaryDto> {
    return this.http.post<QueueProcessSummaryDto>(
      `${this.baseUrl}/process-queue`,
      {},
      { params: this.params(collegeId) }
    );
  }

  getAutomationJobs(collegeId?: string | null): Observable<ScheduledAutomationJobDto[]> {
    return this.http.get<ScheduledAutomationJobDto[]>(`${this.baseUrl}/automation-jobs`, {
      params: this.params(collegeId)
    });
  }

  createAutomationJob(payload: CreateAutomationJobRequest): Observable<ScheduledAutomationJobDto> {
    return this.http.post<ScheduledAutomationJobDto>(`${this.baseUrl}/automation-jobs`, payload);
  }

  runAutomationJobNow(jobId: string, collegeId?: string | null): Observable<ScheduledAutomationJobDto> {
    return this.http.post<ScheduledAutomationJobDto>(
      `${this.baseUrl}/automation-jobs/${jobId}/run`,
      {},
      { params: this.params(collegeId) }
    );
  }

  getAnalytics(collegeId?: string | null): Observable<NotificationAnalyticsDto> {
    return this.http.get<NotificationAnalyticsDto>(`${this.baseUrl}/analytics`, {
      params: this.params(collegeId)
    });
  }
}
