import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { SKIP_ERROR_TOAST } from '@core/http/http-context.tokens';
import { parseApiError } from '@core/http/problem-details.util';
import { NotificationService } from '@core/services/notification.service';

let lastRateLimitToastAt = 0;

export const httpErrorInterceptor: HttpInterceptorFn = (req, next) => {
  const notifications = inject(NotificationService);

  return next(req).pipe(
    catchError((error: unknown) => {
      const apiError = parseApiError(error);
      const isHttp429 = error instanceof HttpErrorResponse && error.status === 429;

      if (!req.context.get(SKIP_ERROR_TOAST)) {
        if (isHttp429 || apiError.status === 429) {
          const now = Date.now();
          if (now - lastRateLimitToastAt > 5000) {
            lastRateLimitToastAt = now;
            notifications.warn(apiError.title, apiError.detail);
          }
        } else {
          notifications.error(apiError.title, apiError.detail);
        }
      }

      return throwError(() => apiError);
    })
  );
};
