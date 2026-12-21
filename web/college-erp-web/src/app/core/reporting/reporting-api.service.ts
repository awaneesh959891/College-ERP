import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import {
  ReportCategory,
  ReportDataResultDto,
  ReportDownloadLogDto,
  ReportExecutionRecordDto,
  ReportExportFormat,
  ReportFilterRequest,
  ReportQueueProcessSummaryDto,
  ReportScheduleFrequency,
  RoleDashboardDto,
  ScheduledReportDto
} from './reporting.models';

@Injectable({ providedIn: 'root' })
export class ReportingApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/reporting`;

  getDashboard(collegeId?: string | null): Observable<RoleDashboardDto> {
    const params = this.buildParams({ collegeId });
    return this.http.get<RoleDashboardDto>(`${this.base}/dashboard`, { params });
  }

  queryReport(payload: ReportFilterRequest): Observable<ReportDataResultDto> {
    return this.http.post<ReportDataResultDto>(`${this.base}/query`, payload);
  }

  getRuns(collegeId?: string | null, category?: ReportCategory | null, take = 100): Observable<ReportExecutionRecordDto[]> {
    const params = this.buildParams({ collegeId, category, take: String(take) });
    return this.http.get<ReportExecutionRecordDto[]>(`${this.base}/runs`, { params });
  }

  generateRun(payload: {
    collegeId?: string | null;
    title?: string | null;
    category: ReportCategory;
    format: ReportExportFormat;
    runInBackground: boolean;
    fromDateUtc?: string | null;
    toDateUtc?: string | null;
    statusFilter?: string | null;
    searchText?: string | null;
    drillDownDimension?: string | null;
    drillDownValue?: string | null;
  }): Observable<ReportExecutionRecordDto> {
    return this.http.post<ReportExecutionRecordDto>(`${this.base}/runs`, payload);
  }

  downloadRun(runId: string, collegeId?: string | null): Observable<Blob> {
    const params = this.buildParams({ collegeId });
    return this.http.get(`${this.base}/runs/${runId}/download`, { params, responseType: 'blob' });
  }

  getDownloadLogs(collegeId?: string | null, runId?: string | null): Observable<ReportDownloadLogDto[]> {
    const params = this.buildParams({ collegeId, runId });
    return this.http.get<ReportDownloadLogDto[]>(`${this.base}/downloads`, { params });
  }

  processQueue(collegeId?: string | null): Observable<ReportQueueProcessSummaryDto> {
    const params = this.buildParams({ collegeId });
    return this.http.post<ReportQueueProcessSummaryDto>(`${this.base}/process-queue`, {}, { params });
  }

  getSchedules(collegeId?: string | null): Observable<ScheduledReportDto[]> {
    const params = this.buildParams({ collegeId });
    return this.http.get<ScheduledReportDto[]>(`${this.base}/schedules`, { params });
  }

  upsertSchedule(payload: {
    collegeId?: string | null;
    code: string;
    name: string;
    category: ReportCategory;
    format: ReportExportFormat;
    frequency: ReportScheduleFrequency;
    scheduleLabel?: string | null;
    recipientsCsv: string;
    isActive: boolean;
    nextRunAtUtc?: string | null;
    fromDateUtc?: string | null;
    toDateUtc?: string | null;
    statusFilter?: string | null;
    searchText?: string | null;
  }): Observable<ScheduledReportDto> {
    return this.http.post<ScheduledReportDto>(`${this.base}/schedules`, payload);
  }

  toggleSchedule(scheduleId: string, isActive: boolean, collegeId?: string | null): Observable<ScheduledReportDto> {
    const params = this.buildParams({ collegeId, isActive: String(isActive) });
    return this.http.post<ScheduledReportDto>(`${this.base}/schedules/${scheduleId}/toggle`, {}, { params });
  }

  runScheduleNow(scheduleId: string, collegeId?: string | null): Observable<ReportExecutionRecordDto> {
    const params = this.buildParams({ collegeId });
    return this.http.post<ReportExecutionRecordDto>(`${this.base}/schedules/${scheduleId}/run`, {}, { params });
  }

  private buildParams(entries: Record<string, string | null | undefined>): HttpParams {
    let params = new HttpParams();
    for (const [k, v] of Object.entries(entries)) {
      if (v !== null && v !== undefined && v !== '') {
        params = params.set(k, v);
      }
    }
    return params;
  }
}
