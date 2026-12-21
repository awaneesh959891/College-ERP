import { HttpInterceptorFn } from '@angular/common/http';
import { environment } from '@env/environment';

export const apiVersionInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith('/api') && !req.url.startsWith(environment.apiBaseUrl)) {
    return next(req);
  }

  const cloned = req.clone({
    setHeaders: {
      'X-Api-Version': environment.apiVersion,
      Accept: 'application/json, application/problem+json'
    }
  });

  return next(cloned);
};
