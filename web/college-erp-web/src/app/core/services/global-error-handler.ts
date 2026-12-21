import { ErrorHandler, Injectable, inject } from '@angular/core';
import { NotificationService } from './notification.service';

@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  private readonly notifications = inject(NotificationService);

  handleError(error: unknown): void {
    const message = error instanceof Error ? error.message : 'An unexpected client error occurred.';
    console.error('[CollegeERP GlobalErrorHandler]', error);
    this.notifications.error('Unexpected Application Error', message);
  }
}
