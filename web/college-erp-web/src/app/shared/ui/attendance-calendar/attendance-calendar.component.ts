import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ButtonModule } from 'primeng/button';
import { AttendanceCalendarDay } from '@core/timetable-attendance/timetable-attendance.models';

@Component({
  selector: 'app-attendance-calendar',
  standalone: true,
  imports: [CommonModule, ButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">{{ title() }}</h3>
          <p class="text-xs text-[var(--text-muted)] m-0 mt-0.5">{{ monthLabel() }}</p>
        </div>
        <div class="flex items-center gap-1.5">
          <p-button icon="pi pi-chevron-left" severity="secondary" [text]="true" size="small" ariaLabel="Previous month" (onClick)="shiftMonth(-1)" />
          <p-button label="Today" severity="secondary" [outlined]="true" size="small" (onClick)="resetToday()" />
          <p-button icon="pi pi-chevron-right" severity="secondary" [text]="true" size="small" ariaLabel="Next month" (onClick)="shiftMonth(1)" />
        </div>
      </div>

      <div class="grid grid-cols-7 gap-1.5 text-center text-[11px] font-semibold uppercase tracking-wide text-[var(--text-muted)]">
        <div>Sun</div>
        <div>Mon</div>
        <div>Tue</div>
        <div>Wed</div>
        <div>Thu</div>
        <div>Fri</div>
        <div>Sat</div>
      </div>

      <div class="grid grid-cols-7 gap-1.5">
        @for (cell of calendarCells(); track cell.key) {
          @if (!cell.inMonth) {
            <div class="h-14 rounded-xl bg-[var(--surface-muted)]/35 opacity-40"></div>
          } @else {
            <button
              type="button"
              (click)="selectedDay.set(cell.stat ?? null)"
              class="h-14 rounded-xl border p-1.5 flex flex-col items-start justify-between text-left transition-all duration-150 cursor-pointer hover:scale-[1.02]"
              [ngClass]="cellToneClass(cell.stat)"
            >
              <span class="text-[11px] font-semibold leading-none">{{ cell.dayNumber }}</span>
              @if (cell.stat) {
                <span class="text-[10px] font-mono font-semibold leading-none">
                  {{ cell.stat.attendancePercentage }}%
                </span>
              } @else {
                <span class="text-[10px] opacity-40 leading-none">—</span>
              }
            </button>
          }
        }
      </div>

      <div class="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-[var(--border-subtle)] text-xs">
        <div class="flex items-center gap-3">
          <span class="inline-flex items-center gap-1.5"><span class="w-2.5 h-2.5 rounded-full bg-emerald-500"></span> ≥ 85%</span>
          <span class="inline-flex items-center gap-1.5"><span class="w-2.5 h-2.5 rounded-full bg-amber-500"></span> 75–84%</span>
          <span class="inline-flex items-center gap-1.5"><span class="w-2.5 h-2.5 rounded-full bg-rose-500"></span> &lt; 75%</span>
        </div>
        @if (selectedDay(); as sel) {
          <div class="font-medium text-[var(--text-primary)]">
            {{ sel.date }} · Present {{ sel.presentCount }}, Late {{ sel.lateCount }}, Absent {{ sel.absentCount }} ({{ sel.attendancePercentage }}%)
          </div>
        }
      </div>
    </div>
  `
})
export class AttendanceCalendarComponent {
  readonly days = input<AttendanceCalendarDay[]>([]);
  readonly title = input<string>('Attendance Calendar Heatmap');

  protected readonly cursorDate = signal(new Date());
  protected readonly selectedDay = signal<AttendanceCalendarDay | null>(null);

  protected readonly monthLabel = computed(() =>
    this.cursorDate().toLocaleDateString('en-IN', { month: 'long', year: 'numeric' })
  );

  protected readonly calendarCells = computed(() => {
    const map = new Map(this.days().map((d) => [d.date, d]));
    const cur = this.cursorDate();
    const year = cur.getFullYear();
    const month = cur.getMonth();
    const first = new Date(year, month, 1);
    const startOffset = first.getDay();
    const totalDays = new Date(year, month + 1, 0).getDate();

    const cells: { key: string; inMonth: boolean; dayNumber: number; stat?: AttendanceCalendarDay }[] = [];
    for (let i = 0; i < startOffset; i++) {
      cells.push({ key: `pad-${i}`, inMonth: false, dayNumber: 0 });
    }
    for (let day = 1; day <= totalDays; day++) {
      const iso = `${year}-${String(month + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
      cells.push({ key: iso, inMonth: true, dayNumber: day, stat: map.get(iso) });
    }
    return cells;
  });

  protected shiftMonth(delta: number): void {
    const cur = this.cursorDate();
    this.cursorDate.set(new Date(cur.getFullYear(), cur.getMonth() + delta, 1));
  }

  protected resetToday(): void {
    this.cursorDate.set(new Date());
  }

  protected cellToneClass(stat?: AttendanceCalendarDay): string {
    if (!stat) {
      return 'border-[var(--border-subtle)] bg-[var(--surface-muted)]/30 text-[var(--text-secondary)]';
    }
    if (stat.attendancePercentage >= 85) {
      return 'border-emerald-500/30 bg-emerald-500/12 text-emerald-700 dark:text-emerald-300';
    }
    if (stat.attendancePercentage >= 75) {
      return 'border-amber-500/35 bg-amber-500/15 text-amber-700 dark:text-amber-300';
    }
    return 'border-rose-500/35 bg-rose-500/15 text-rose-700 dark:text-rose-300';
  }
}
