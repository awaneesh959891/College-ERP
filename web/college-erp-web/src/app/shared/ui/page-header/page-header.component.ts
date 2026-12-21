import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

@Component({
  selector: 'app-page-header',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header
      class="surface-card relative overflow-hidden px-4 py-3.5 sm:px-5 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between border-l-[3px] border-l-[var(--brand-primary)]"
    >
      <div class="flex items-start gap-3 min-w-0">
        @if (icon()) {
          <span
            class="w-9 h-9 rounded-lg flex items-center justify-center shrink-0 border border-[var(--border-subtle)] bg-[var(--surface-subtle)] text-[var(--text-brand)] mt-0.5"
            aria-hidden="true"
          >
            <i [class]="icon()" class="text-sm"></i>
          </span>
        }
        <div class="min-w-0">
          @if (eyebrow()) {
            <div class="text-[10px] font-bold uppercase tracking-wider text-[var(--text-brand)] mb-0.5">
              {{ eyebrow() }}
            </div>
          }
          <h1 class="text-xl font-bold tracking-tight text-[var(--text-primary)] m-0 leading-snug">
            {{ title() }}
          </h1>
          @if (resolvedSubtitle()) {
            <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0 max-w-3xl">
              {{ resolvedSubtitle() }}
            </p>
          }
        </div>
      </div>

      <div class="flex flex-wrap items-center gap-2 shrink-0">
        <ng-content />
      </div>
    </header>
  `
})
export class PageHeaderComponent {
  readonly eyebrow = input<string>();
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
  readonly description = input<string>();
  readonly icon = input<string>();

  protected readonly resolvedSubtitle = computed(() => this.subtitle() ?? this.description());
}
