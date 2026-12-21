import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type SkeletonPreset = 'card' | 'kpi-grid' | 'table' | 'form';

@Component({
  selector: 'app-skeleton-loader',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="w-full" aria-busy="true" aria-label="Loading content">
      @switch (preset()) {
        @case ('kpi-grid') {
          <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
            @for (item of [1, 2, 3, 4]; track item) {
              <div class="surface-card p-5 space-y-3">
                <div class="flex justify-between items-center">
                  <div class="h-3 w-24 skeleton-shimmer"></div>
                  <div class="h-8 w-8 rounded-lg skeleton-shimmer"></div>
                </div>
                <div class="h-7 w-28 skeleton-shimmer"></div>
                <div class="h-3 w-36 skeleton-shimmer"></div>
              </div>
            }
          </div>
        }
        @case ('table') {
          <div class="surface-card p-5 space-y-3">
            <div class="flex justify-between items-center pb-2">
              <div class="h-4 w-40 skeleton-shimmer"></div>
              <div class="h-8 w-48 skeleton-shimmer"></div>
            </div>
            @for (row of rowsArray(); track row) {
              <div class="grid grid-cols-4 gap-4 py-2 border-t border-[var(--border-subtle)]">
                <div class="h-4 skeleton-shimmer"></div>
                <div class="h-4 skeleton-shimmer"></div>
                <div class="h-4 skeleton-shimmer"></div>
                <div class="h-4 w-20 skeleton-shimmer"></div>
              </div>
            }
          </div>
        }
        @case ('form') {
          <div class="surface-card p-6 space-y-4">
            <div class="h-5 w-44 skeleton-shimmer"></div>
            <div class="space-y-2">
              <div class="h-3 w-24 skeleton-shimmer"></div>
              <div class="h-10 w-full skeleton-shimmer"></div>
            </div>
            <div class="space-y-2">
              <div class="h-3 w-28 skeleton-shimmer"></div>
              <div class="h-10 w-full skeleton-shimmer"></div>
            </div>
            <div class="h-9 w-32 skeleton-shimmer"></div>
          </div>
        }
        @default {
          <div class="surface-card p-5 space-y-3">
            <div class="h-4 w-1/3 skeleton-shimmer"></div>
            <div class="h-3 w-full skeleton-shimmer"></div>
            <div class="h-3 w-4/5 skeleton-shimmer"></div>
          </div>
        }
      }
    </div>
  `
})
export class SkeletonLoaderComponent {
  readonly preset = input<SkeletonPreset>('card');
  readonly rows = input<number>(4);

  protected rowsArray(): number[] {
    return Array.from({ length: Math.max(1, this.rows()) }, (_, idx) => idx);
  }
}
