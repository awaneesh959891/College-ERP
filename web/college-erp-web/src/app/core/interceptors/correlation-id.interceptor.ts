import { HttpInterceptorFn } from '@angular/common/http';

function generateCorrelationId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID().replaceAll('-', '');
  }

  return `${Date.now().toString(16)}${Math.random().toString(16).slice(2, 10)}`;
}

export const correlationIdInterceptor: HttpInterceptorFn = (req, next) => {
  if (req.headers.has('X-Correlation-Id')) {
    return next(req);
  }

  const cloned = req.clone({
    setHeaders: {
      'X-Correlation-Id': generateCorrelationId()
    }
  });

  return next(cloned);
};
