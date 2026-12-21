import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CommonModule } from '@angular/common';

export interface BarDatum {
  label: string;
  value: number;
  subLabel?: string;
}

@Component({
  selector: 'app-bar-chart',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [
    `
      .bar-fill {
        transition: width 450ms var(--ease-standard);
      }

      @media (prefers-reduced-motion: reduce) {
        .bar-fill {
          transition: none;
        }
      }
    `
  ],
  template: `
    <div class="space-y-3" role="list" [attr.aria-label]="ariaLabel()">
      @for (row of computedRows(); track row.label) {
        <div role="listitem" class="space-y-1.5">
          <div class="flex items-center justify-between text-xs gap-2">
            <span class="font-medium text-[var(--text-primary)] truncate">{{ row.label }}</span>
            <div class="flex items-center gap-2 font-mono-code shrink-0">
              <span class="font-semibold text-[var(--text-primary)]">{{ row.value }}</span>
              @if (row.subLabel) {
                <span class="text-[var(--text-muted)]">· {{ row.subLabel }}</span>
              }
            </div>
          </div>
          <div class="h-2.5 w-full rounded-full bg-[var(--surface-muted)] overflow-hidden">
            <div
              class="bar-fill h-full rounded-full"
              [style.width.%]="row.percent"
              style="background: var(--gradient-brand);"
            ></div>
          </div>
        </div>
      }
      @if (computedRows().length === 0) {
        <p class="text-xs text-[var(--text-muted)] m-0">No telemetry points recorded yet.</p>
      }
    </div>
  `
})
export class BarChartComponent {
  readonly data = input.required<BarDatum[]>();
  readonly ariaLabel = input('Bar chart');

  protected readonly computedRows = computed(() => {
    const items = this.data();
    const max = Math.max(1, ...items.map((x) => x.value));
    return items.map((x) => ({
      ...x,
      percent: x.value <= 0 ? 0 : Math.max(6, Math.round((x.value / max) * 100))
    }));
  });
}
