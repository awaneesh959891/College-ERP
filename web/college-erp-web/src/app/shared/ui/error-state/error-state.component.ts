import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ButtonModule } from 'primeng/button';

@Component({
  selector: 'app-error-state',
  standalone: true,
  imports: [ButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="flex flex-col items-center justify-center text-center px-6 py-10 rounded-xl border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)]"
      role="alert"
    >
      <div
        class="w-12 h-12 rounded-xl flex items-center justify-center bg-[var(--surface-card)] text-[var(--status-danger-text)] border border-[var(--status-danger-border)] mb-4"
        aria-hidden="true"
      >
        <i class="pi pi-exclamation-triangle text-xl"></i>
      </div>
      <h3 class="text-base font-semibold text-[var(--text-primary)] m-0">
        {{ title() }}
      </h3>
      <p class="text-sm text-[var(--text-secondary)] mt-1.5 mb-0 max-w-lg">
        {{ detail() }}
      </p>
      @if (correlationId()) {
        <p class="text-xs font-mono-code text-[var(--text-muted)] mt-2 mb-0">
          Correlation ID: {{ correlationId() }}
        </p>
      }
      @if (retryable()) {
        <div class="mt-5">
          <p-button
            [label]="retryLabel()"
            icon="pi pi-refresh"
            size="small"
            severity="danger"
            [outlined]="true"
            (onClick)="retry.emit()"
          />
        </div>
      }
    </div>
  `
})
export class ErrorStateComponent {
  readonly title = input<string>('Unable to Load Data');
  readonly detail = input<string>('An error occurred while communicating with the server.');
  readonly correlationId = input<string>();
  readonly retryable = input<boolean>(true);
  readonly retryLabel = input<string>('Retry Request');

  readonly retry = output<void>();
}
