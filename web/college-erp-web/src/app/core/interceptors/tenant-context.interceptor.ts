import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from '@core/auth/auth.service';
import { TenantContextService } from '@core/services/tenant-context.service';

export const TARGET_COLLEGE_HEADER = 'X-Target-College-Id';

export const tenantContextInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.includes('/api/') || req.headers.has(TARGET_COLLEGE_HEADER)) {
    return next(req);
  }

  const auth = inject(AuthService);
  const tenantContext = inject(TenantContextService);

  if (!auth.isPlatformAdmin()) {
    return next(req);
  }

  const targetCollegeId = tenantContext.activeCollegeId();
  if (!targetCollegeId) {
    return next(req);
  }

  return next(
    req.clone({
      setHeaders: {
        [TARGET_COLLEGE_HEADER]: targetCollegeId
      }
    })
  );
};
