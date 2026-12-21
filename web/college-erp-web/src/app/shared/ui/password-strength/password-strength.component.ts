import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

@Component({
  selector: 'app-password-strength',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="p-3 rounded-lg bg-[var(--surface-muted)] border border-[var(--border-subtle)] space-y-2">
      <div class="flex items-center justify-between text-xs">
        <span class="font-medium text-[var(--text-secondary)]">Password policy requirements</span>
        <span class="font-semibold" [class]="strengthTextClass()">{{ strengthLabel() }}</span>
      </div>
      <div class="h-1.5 w-full rounded-full bg-[var(--border-subtle)] overflow-hidden">
        <div
          class="h-full transition-all duration-200 rounded-full"
          [style.width.%]="(passedCount() / checks().length) * 100"
          [class]="barClass()"
        ></div>
      </div>
      <ul class="list-none m-0 p-0 grid grid-cols-1 sm:grid-cols-2 gap-1 text-xs">
        @for (item of checks(); track item.label) {
          <li
            class="flex items-center gap-1.5"
            [class.text-[var(--status-success-text)]]="item.ok"
            [class.text-[var(--text-muted)]]="!item.ok"
          >
            <i [class]="item.ok ? 'pi pi-check-circle' : 'pi pi-circle'" class="text-[11px]"></i>
            <span>{{ item.label }}</span>
          </li>
        }
      </ul>
    </div>
  `
})
export class PasswordStrengthComponent {
  readonly password = input<string>('');

  protected readonly checks = computed(() => {
    const val = this.password() ?? '';
    return [
      { label: 'At least 12 characters', ok: val.length >= 12 },
      { label: 'Uppercase letter (A-Z)', ok: /[A-Z]/.test(val) },
      { label: 'Lowercase letter (a-z)', ok: /[a-z]/.test(val) },
      { label: 'Number (0-9)', ok: /[0-9]/.test(val) },
      { label: 'Special character', ok: /[^a-zA-Z0-9]/.test(val) }
    ];
  });

  protected readonly passedCount = computed(() => this.checks().filter((c) => c.ok).length);

  protected readonly strengthLabel = computed(() => {
    const count = this.passedCount();
    if (count <= 2) return 'Weak';
    if (count <= 4) return 'Fair';
    return 'Strong';
  });

  protected readonly strengthTextClass = computed(() => {
    const count = this.passedCount();
    if (count <= 2) return 'text-[var(--status-danger-text)]';
    if (count <= 4) return 'text-[var(--status-warning-text)]';
    return 'text-[var(--status-success-text)]';
  });

  protected readonly barClass = computed(() => {
    const count = this.passedCount();
    if (count <= 2) return 'bg-red-500';
    if (count <= 4) return 'bg-amber-500';
    return 'bg-emerald-500';
  });
}
