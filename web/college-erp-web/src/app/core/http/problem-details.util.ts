import { HttpErrorResponse } from '@angular/common/http';
import { ApiError, ProblemDetails } from '@core/models/api-error.model';

function isApiError(value: unknown): value is ApiError {
  if (!value || typeof value !== 'object') {
    return false;
  }
  const candidate = value as Partial<ApiError>;
  return (
    typeof candidate.status === 'number' &&
    typeof candidate.title === 'string' &&
    typeof candidate.detail === 'string'
  );
}

function formatValidationDetail(
  fallbackDetail: string,
  errors?: Record<string, string[]>
): string {
  if (!errors || typeof errors !== 'object') {
    return fallbackDetail;
  }

  const parts: string[] = [];
  for (const [field, messages] of Object.entries(errors)) {
    const first = Array.isArray(messages) ? messages.find((m) => typeof m === 'string' && m.trim().length > 0) : undefined;
    if (first) {
      parts.push(`${field}: ${first.trim()}`);
      if (parts.length >= 3) {
        break;
      }
    }
  }

  return parts.length > 0 ? parts.join(' | ') : fallbackDetail;
}

export function parseApiError(error: unknown): ApiError {
  if (isApiError(error)) {
    return {
      ...error,
      validationErrors: error.validationErrors ?? {}
    };
  }

  if (error instanceof HttpErrorResponse) {
    const body = error.error;
    if (body && typeof body === 'object') {
      const pd = body as ProblemDetails;
      const baseDetail = pd.detail ?? error.message ?? 'An unexpected network or server error occurred.';
      return {
        status: pd.status ?? error.status ?? 0,
        title: pd.title ?? error.statusText ?? 'Request Error',
        detail: formatValidationDetail(baseDetail, pd.errors),
        errorCode: pd.errorCode,
        correlationId: pd.correlationId ?? error.headers.get('X-Correlation-Id') ?? undefined,
        traceId: pd.traceId,
        validationErrors: pd.errors ?? {}
      };
    }

    if (error.status === 0) {
      return {
        status: 0,
        title: 'API Unreachable',
        detail: 'Unable to reach the backend API service. Ensure CollegeERP.Api is running.',
        errorCode: 'network_unreachable',
        validationErrors: {}
      };
    }

    return {
      status: error.status,
      title: error.statusText || `HTTP ${error.status}`,
      detail: typeof body === 'string' && body.trim() ? body : error.message,
      correlationId: error.headers.get('X-Correlation-Id') ?? undefined,
      validationErrors: {}
    };
  }

  return {
    status: 500,
    title: 'Unexpected Error',
    detail: error instanceof Error ? error.message : 'An unknown error occurred.',
    validationErrors: {}
  };
}
