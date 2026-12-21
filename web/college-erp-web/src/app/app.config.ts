import {
  ApplicationConfig,
  ErrorHandler,
  inject,
  provideAppInitializer,
  provideZonelessChangeDetection
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { AuthService } from '@core/auth/auth.service';
import { csrfAndCredentialsInterceptor } from '@core/auth/csrf.interceptor';
import { CollegeErpPreset } from '@core/theme/college-erp.preset';
import { correlationIdInterceptor } from '@core/interceptors/correlation-id.interceptor';
import { apiVersionInterceptor } from '@core/interceptors/api-version.interceptor';
import { tenantContextInterceptor } from '@core/interceptors/tenant-context.interceptor';
import { loadingInterceptor } from '@core/interceptors/loading.interceptor';
import { httpErrorInterceptor } from '@core/interceptors/http-error.interceptor';
import { GlobalErrorHandler } from '@core/services/global-error-handler';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZonelessChangeDetection(),
    provideRouter(routes, withComponentInputBinding()),
    provideAnimationsAsync(),
    provideHttpClient(
      withInterceptors([
        csrfAndCredentialsInterceptor,
        correlationIdInterceptor,
        apiVersionInterceptor,
        tenantContextInterceptor,
        loadingInterceptor,
        httpErrorInterceptor
      ])
    ),
    provideAppInitializer(() => inject(AuthService).initialize()),
    providePrimeNG({
      ripple: true,
      theme: {
        preset: CollegeErpPreset,
        options: {
          darkModeSelector: '.app-dark',
          cssLayer: {
            name: 'primeng',
            order: 'tailwind-base, primeng, tailwind-utilities'
          }
        }
      }
    }),
    MessageService,
    ConfirmationService,
    { provide: ErrorHandler, useClass: GlobalErrorHandler }
  ]
};
