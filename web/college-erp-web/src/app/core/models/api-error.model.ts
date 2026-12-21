export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  errorCode?: string;
  correlationId?: string;
  traceId?: string;
  timestamp?: string;
  errors?: Record<string, string[]>;
}

export interface ApiError {
  status: number;
  title: string;
  detail: string;
  errorCode?: string;
  correlationId?: string;
  traceId?: string;
  validationErrors: Record<string, string[]>;
}
