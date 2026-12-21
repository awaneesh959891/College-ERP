import { Injectable, inject } from '@angular/core';
import { ConfirmationService } from 'primeng/api';

export interface ConfirmDialogOptions {
  header: string;
  message: string;
  icon?: string;
  acceptLabel?: string;
  rejectLabel?: string;
  severity?: 'primary' | 'danger' | 'warn';
}

@Injectable({ providedIn: 'root' })
export class ConfirmDialogService {
  private readonly confirmationService = inject(ConfirmationService);

  confirm(options: ConfirmDialogOptions): Promise<boolean> {
    return new Promise((resolve) => {
      const acceptButtonClass =
        options.severity === 'danger'
          ? 'p-button-danger'
          : options.severity === 'warn'
            ? 'p-button-warn'
            : 'p-button-primary';

      this.confirmationService.confirm({
        header: options.header,
        message: options.message,
        icon: options.icon ?? 'pi pi-exclamation-triangle',
        acceptLabel: options.acceptLabel ?? 'Confirm',
        rejectLabel: options.rejectLabel ?? 'Cancel',
        acceptButtonProps: {
          severity: options.severity === 'danger' ? 'danger' : options.severity === 'warn' ? 'warn' : 'primary'
        },
        rejectButtonProps: {
          severity: 'secondary',
          outlined: true
        },
        acceptButtonStyleClass: acceptButtonClass,
        accept: () => resolve(true),
        reject: () => resolve(false)
      });
    });
  }
}
