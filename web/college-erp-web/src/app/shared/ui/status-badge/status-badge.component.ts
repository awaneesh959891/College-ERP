import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type BadgeTone = 'success' | 'warning' | 'danger' | 'info' | 'neutral';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span
      class="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-semibold border shadow-xs transition-colors"
      [class]="badgeClasses()"
    >
      @if (dot()) {
        <span class="w-1.5 h-1.5 rounded-full bg-current shadow-xs"></span>
      }
      @if (icon()) {
        <i [class]="icon()" class="text-[11px]"></i>
      }
      <span>{{ label() }}</span>
    </span>
  `
})
export class StatusBadgeComponent {
  readonly label = input.required<string>();
  readonly tone = input<BadgeTone>('neutral');
  readonly dot = input<boolean>(true);
  readonly icon = input<string>();

  readonly badgeClasses = computed(() => {
    switch (this.tone()) {
      case 'success':
        return 'bg-[var(--status-success-bg)] text-[var(--status-success-text)] border-[var(--status-success-border)]';
      case 'warning':
        return 'bg-[var(--status-warning-bg)] text-[var(--status-warning-text)] border-[var(--status-warning-border)]';
      case 'danger':
        return 'bg-[var(--status-danger-bg)] text-[var(--status-danger-text)] border-[var(--status-danger-border)]';
      case 'info':
        return 'bg-[var(--status-info-bg)] text-[var(--status-info-text)] border-[var(--status-info-border)]';
      default:
        return 'bg-[var(--surface-muted)] text-[var(--text-secondary)] border-[var(--border-subtle)]';
    }
  });
}
