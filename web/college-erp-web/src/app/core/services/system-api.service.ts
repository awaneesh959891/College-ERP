import { HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST, SKIP_LOADING } from '@core/http/http-context.tokens';
import { PagedRequest, PagedResponse } from '@core/models/pagination.model';
import {
  AuditLog,
  SystemHealth,
  SystemStatus,
  ValidationProbeRequest,
  ValidationProbeResponse
} from '@core/models/system-status.model';
import { ApiClientService } from './api-client.service';

@Injectable({ providedIn: 'root' })
export class SystemApiService {
  private readonly api = inject(ApiClientService);

  getStatus(silent = false): Observable<SystemStatus> {
    const context = silent
      ? new HttpContext().set(SKIP_LOADING, true).set(SKIP_ERROR_TOAST, true)
      : new HttpContext().set(SKIP_ERROR_TOAST, true);

    return this.api.get<SystemStatus>('/system/status', { context });
  }

  getHealth(): Observable<SystemHealth> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.get<SystemHealth>('/system/health', { context });
  }

  getAuditLogs(request: PagedRequest): Observable<PagedResponse<AuditLog>> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.getPaged<AuditLog>('/system/audit-logs', request, { context });
  }

  validateProbe(payload: ValidationProbeRequest): Observable<ValidationProbeResponse> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<ValidationProbeResponse, ValidationProbeRequest>(
      '/system/validate-probe',
      payload,
      { context }
    );
  }
}
