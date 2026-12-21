import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-usage-meter',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-1.5">
      <div class="flex items-center justify-between text-xs gap-2">
        <span class="font-medium text-[var(--text-secondary)]">{{ label() }}</span>
        <span class="font-mono-code font-medium text-[var(--text-primary)]">
          {{ used() }} / {{ limit() }} {{ unit() }}
          <span class="text-[var(--text-muted)]">({{ percent() }}%)</span>
        </span>
      </div>
      <div class="h-2 w-full rounded-full bg-[var(--surface-muted)] overflow-hidden">
        <div
          class="h-full rounded-full transition-all duration-300"
          [style.width.%]="percent()"
          [style.background]="barColor()"
        ></div>
      </div>
    </div>
  `
})
export class UsageMeterComponent {
  readonly label = input.required<string>();
  readonly used = input.required<number>();
  readonly limit = input.required<number>();
  readonly unit = input('');

  protected readonly percent = computed(() => {
    const l = Math.max(1, this.limit());
    return Math.min(100, Math.round((this.used() / l) * 100));
  });

  protected readonly barColor = computed(() => {
    const p = this.percent();
    if (p >= 90) return 'var(--status-danger-text)';
    if (p >= 75) return 'var(--status-warning-text)';
    return 'var(--text-brand)';
  });
}
