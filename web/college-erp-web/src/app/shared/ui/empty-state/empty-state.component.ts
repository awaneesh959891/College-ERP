import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ButtonModule } from 'primeng/button';

@Component({
  selector: 'app-empty-state',
  standalone: true,
  imports: [ButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="flex flex-col items-center justify-center text-center px-6 py-12 rounded-xl border border-dashed border-[var(--border-default)] bg-[var(--surface-card)]"
      role="status"
    >
      <div
        class="w-12 h-12 rounded-xl flex items-center justify-center bg-[var(--surface-muted)] text-[var(--text-secondary)] mb-4"
        aria-hidden="true"
      >
        <i [class]="icon()" class="text-xl"></i>
      </div>
      <h3 class="text-base font-semibold text-[var(--text-primary)] m-0">
        {{ title() }}
      </h3>
      <p class="text-sm text-[var(--text-secondary)] mt-1.5 mb-0 max-w-md">
        {{ description() }}
      </p>
      @if (actionLabel()) {
        <div class="mt-5">
          <p-button
            [label]="actionLabel()!"
            [icon]="actionIcon()"
            size="small"
            severity="secondary"
            [outlined]="true"
            (onClick)="action.emit()"
          />
        </div>
      }
    </div>
  `
})
export class EmptyStateComponent {
  readonly icon = input<string>('pi pi-inbox');
  readonly title = input.required<string>();
  readonly description = input.required<string>();
  readonly actionLabel = input<string>();
  readonly actionIcon = input<string>('pi pi-refresh');

  readonly action = output<void>();
}
