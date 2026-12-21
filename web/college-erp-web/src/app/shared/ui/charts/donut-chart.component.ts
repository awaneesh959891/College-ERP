import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ChartSlice } from '@core/saas/saas.models';

interface ComputedSegment {
  label: string;
  count: number;
  percentage: number;
  color: string;
  dashArray: string;
  dashOffset: number;
}

@Component({
  selector: 'app-donut-chart',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [
    `
      .donut-segment {
        transition: stroke-dasharray 500ms var(--ease-standard), stroke-dashoffset 500ms var(--ease-standard);
      }

      @media (prefers-reduced-motion: reduce) {
        .donut-segment {
          transition: none;
        }
      }
    `
  ],
  template: `
    <div class="flex flex-col sm:flex-row items-center gap-6">
      <div class="relative w-44 h-44 shrink-0 flex items-center justify-center">
        <svg viewBox="0 0 120 120" class="w-full h-full -rotate-90" role="img" [attr.aria-label]="ariaLabel()">
          <circle
            cx="60"
            cy="60"
            r="46"
            fill="none"
            stroke="var(--border-subtle)"
            stroke-width="14"
          />
          @for (seg of segments(); track seg.label) {
            <circle
              cx="60"
              cy="60"
              r="46"
              fill="none"
              [attr.stroke]="seg.color"
              stroke-width="14"
              stroke-linecap="butt"
              [attr.stroke-dasharray]="seg.dashArray"
              [attr.stroke-dashoffset]="seg.dashOffset"
              class="donut-segment"
            />
          }
        </svg>
        <div class="absolute inset-0 flex flex-col items-center justify-center text-center pointer-events-none">
          <div class="text-2xl font-semibold tracking-tight text-[var(--text-primary)]">{{ total() }}</div>
          <div class="text-[11px] uppercase tracking-wider text-[var(--text-muted)]">{{ centerLabel() }}</div>
        </div>
      </div>

      <div class="flex-1 w-full space-y-2.5">
        @for (seg of segments(); track seg.label) {
          <div class="flex items-center justify-between text-xs gap-3">
            <div class="flex items-center gap-2 min-w-0">
              <span class="w-2.5 h-2.5 rounded-full shrink-0" [style.background]="seg.color"></span>
              <span class="text-[var(--text-secondary)] truncate">{{ seg.label }}</span>
            </div>
            <div class="flex items-center gap-2 font-mono-code text-[var(--text-primary)] shrink-0">
              <span class="font-semibold">{{ seg.count }}</span>
              <span class="text-[var(--text-muted)]">({{ seg.percentage }}%)</span>
            </div>
          </div>
        }
      </div>
    </div>
  `
})
export class DonutChartComponent {
  readonly slices = input.required<ChartSlice[]>();
  readonly centerLabel = input('Colleges');
  readonly ariaLabel = input('Distribution donut chart');

  private readonly circumference = 2 * Math.PI * 46;

  protected readonly total = computed(() =>
    this.slices().reduce((sum, item) => sum + Math.max(0, item.count), 0)
  );

  protected readonly segments = computed<ComputedSegment[]>(() => {
    const items = this.slices();
    const total = this.total();
    let offset = 0;

    return items.map((item) => {
      const value = Math.max(0, item.count);
      const fraction = total > 0 ? value / total : 0;
      const length = fraction * this.circumference;
      const segment: ComputedSegment = {
        label: item.label,
        count: value,
        percentage: total > 0 ? Math.round(fraction * 100) : 0,
        color: item.colorToken,
        dashArray: `${length} ${Math.max(0, this.circumference - length)}`,
        dashOffset: -offset
      };
      offset += length;
      return segment;
    });
  });
}
