import { ChangeDetectionStrategy, Component, OnInit, inject, output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectModule } from 'primeng/select';
import { ButtonModule } from 'primeng/button';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { StatusBadgeComponent } from '../status-badge/status-badge.component';

@Component({
  selector: 'app-college-context-bar',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, SelectModule, ButtonModule, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="surface-card px-4 py-3 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between border border-[var(--border-subtle)]"
    >
      <div class="flex items-center gap-3">
        <span
          class="w-9 h-9 rounded-lg flex items-center justify-center bg-[var(--tint-indigo-bg)] text-[var(--tint-indigo-text)] border border-[var(--tint-indigo-border)]"
        >
          <i class="pi pi-building-columns text-base"></i>
        </span>
        <div>
          <div class="flex items-center gap-2">
            <span class="text-xs font-semibold uppercase tracking-wider text-[var(--text-muted)]">
              Active College Scope
            </span>
            <app-status-badge
              [label]="context.isPlatformScope() ? 'Platform Switcher' : 'Tenant Isolated'"
              [tone]="context.isPlatformScope() ? 'info' : 'success'"
            />
          </div>
          <p class="text-sm font-medium text-[var(--text-primary)] m-0">
            @if (context.isPlatformScope() && context.colleges().length === 0 && !context.loading()) {
              No college onboarded yet — create your first institution to unlock academic &amp; campus operations.
            } @else {
              {{ context.selectedCollegeName() ?? 'Select a college to manage its administration records' }}
            }
          </p>
        </div>
      </div>

      <div class="flex flex-wrap items-center gap-2">
        @if (context.isPlatformScope() && context.colleges().length > 0) {
          <label for="admin-college-switcher" class="sr-only">Active college</label>
          <p-select
            inputId="admin-college-switcher"
            [options]="context.colleges()"
            optionLabel="name"
            optionValue="id"
            [ngModel]="context.selectedCollegeId()"
            (ngModelChange)="onSelect($event)"
            [filter]="true"
            placeholder="Select active college"
            styleClass="w-64 text-sm"
          />
        }

        @if (context.selectedCollegeId()) {
          <a
            [routerLink]="
              context.isPlatformScope()
                ? ['/saas/colleges', context.selectedCollegeId()]
                : ['/college/workspace']
            "
            class="no-underline"
          >
            <p-button
              label="College Profile"
              icon="pi pi-external-link"
              severity="secondary"
              [outlined]="true"
              size="small"
             />
          </a>
        } @else if (context.isPlatformScope() && !context.loading()) {
          <a routerLink="/saas/onboarding" class="no-underline">
            <p-button label="Onboard First College" icon="pi pi-plus-circle" size="small" />
          </a>
        }
      </div>
    </div>
  `
})
export class CollegeContextBarComponent implements OnInit {
  protected readonly context = inject(AdminCollegeContextService);
  readonly collegeChanged = output<string | null>();

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => {
      this.collegeChanged.emit(this.context.selectedCollegeId());
    });
  }

  protected onSelect(collegeId: string | null): void {
    this.context.selectCollege(collegeId);
    this.collegeChanged.emit(collegeId);
  }
}
