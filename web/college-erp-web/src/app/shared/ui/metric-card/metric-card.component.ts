import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { BadgeTone, StatusBadgeComponent } from '../status-badge/status-badge.component';

export type MetricAccent = 'indigo' | 'violet' | 'cyan' | 'emerald' | 'amber' | 'rose';

@Component({
  selector: 'app-metric-card',
  standalone: true,
  imports: [StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article
      class="surface-card surface-card-interactive relative overflow-hidden p-4 h-full flex flex-col justify-between animate-card-enter"
    >
      <div
        class="absolute inset-x-0 top-0 h-[2px] opacity-90"
        [style.background]="accentGradient()"
        aria-hidden="true"
      ></div>

      @if (loading()) {
        <div class="space-y-2.5 pt-0.5" aria-busy="true" aria-label="Loading metric">
          <div class="flex items-center justify-between">
            <div class="h-3 w-24 skeleton-shimmer"></div>
            <div class="h-8 w-8 rounded-lg skeleton-shimmer"></div>
          </div>
          <div class="h-6 w-28 skeleton-shimmer"></div>
          <div class="h-3 w-36 skeleton-shimmer"></div>
        </div>
      } @else {
        <div class="flex items-start justify-between gap-2.5">
          <span class="text-[11px] font-bold uppercase tracking-wider text-[var(--text-muted)]">
            {{ label() }}
          </span>
          @if (icon()) {
            <span
              class="w-8 h-8 rounded-lg flex items-center justify-center text-white shrink-0 shadow-xs"
              [style.background]="accentGradient()"
              aria-hidden="true"
            >
              <i [class]="icon()" class="text-xs"></i>
            </span>
          }
        </div>

        <div class="mt-2.5 flex items-baseline justify-between gap-2 flex-wrap">
          <div class="text-xl sm:text-2xl font-bold tracking-tight tabular-nums text-[var(--text-primary)]">
            {{ value() }}
          </div>
          @if (badgeLabel()) {
            <app-status-badge [label]="badgeLabel()!" [tone]="badgeTone()" />
          }
        </div>

        @if (hint()) {
          <p class="mt-2 mb-0 text-xs text-[var(--text-secondary)]">
            {{ hint() }}
          </p>
        }
      }
    </article>
  `
})
export class MetricCardComponent {
  readonly label = input.required<string>();
  readonly value = input<string>('—');
  readonly hint = input<string>();
  readonly icon = input<string>();
  readonly badgeLabel = input<string>();
  readonly badgeTone = input<BadgeTone>('neutral');
  readonly accent = input<MetricAccent>();
  readonly loading = input<boolean>(false);

  protected readonly resolvedAccent = computed<MetricAccent>(() => {
    const explicit = this.accent();
    if (explicit) return explicit;
    switch (this.badgeTone()) {
      case 'success':
        return 'emerald';
      case 'warning':
        return 'amber';
      case 'danger':
        return 'rose';
      case 'info':
        return 'cyan';
      default:
        return 'indigo';
    }
  });

  protected readonly accentGradient = computed(() => {
    switch (this.resolvedAccent()) {
      case 'emerald':
        return 'var(--gradient-emerald)';
      case 'amber':
        return 'var(--gradient-amber)';
      case 'rose':
        return 'var(--gradient-rose)';
      case 'cyan':
        return 'var(--gradient-cyan)';
      case 'violet':
        return 'var(--gradient-violet)';
      default:
        return 'var(--gradient-indigo)';
    }
  });
}
