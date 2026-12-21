import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ThemeMode, ThemeService } from '@core/services/theme.service';
import { NotificationService } from '@core/services/notification.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';

@Component({
  selector: 'app-appearance-settings-page',
  standalone: true,
  imports: [FormsModule, ToggleSwitchModule, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <app-page-header
        eyebrow="Workspace Preferences"
        title="Appearance & Accessibility"
        subtitle="Customize color theme, navigation density, and motion preferences."
      />

      <section class="surface-card p-6 space-y-5">
        <div>
          <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">Color Theme</h2>
          <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
            Synchronized with CSS design tokens and PrimeNG theme layers.
          </p>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
          @for (option of themeOptions; track option.mode) {
            <button
              type="button"
              (click)="selectTheme(option.mode)"
              class="p-4 rounded-xl border text-left transition-all cursor-pointer bg-[var(--surface-card)]"
              [class.border-[var(--brand-500)]]="themeService.mode() === option.mode"
              [class.bg-[var(--surface-active)]]="themeService.mode() === option.mode"
              [class.border-[var(--border-subtle)]]="themeService.mode() !== option.mode"
            >
              <div class="flex items-center justify-between mb-2">
                <i [class]="option.icon" class="text-base text-[var(--text-brand)]"></i>
                @if (themeService.mode() === option.mode) {
                  <i class="pi pi-check-circle text-sm text-[var(--text-brand)]"></i>
                }
              </div>
              <div class="text-sm font-medium text-[var(--text-primary)]">{{ option.label }}</div>
              <div class="text-xs text-[var(--text-secondary)] mt-0.5">{{ option.description }}</div>
            </button>
          }
        </div>
      </section>

      <section class="surface-card p-6 space-y-5">
        <div class="flex items-center justify-between gap-4">
          <div>
            <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Reduced Motion</h3>
            <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
              Minimize UI transitions and animations across all pages and cards.
            </p>
          </div>
          <p-toggleswitch
            [ngModel]="themeService.reduceMotion()"
            (ngModelChange)="onToggleMotion($event)"
            ariaLabel="Toggle reduced motion"
          />
        </div>

        <div class="border-t border-[var(--border-subtle)] pt-5 flex items-center justify-between gap-4">
          <div>
            <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">
              Start with Collapsed Sidebar
            </h3>
            <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
              Default desktop navigation rail to compact icon-only mode on startup.
            </p>
          </div>
          <p-toggleswitch
            [ngModel]="themeService.defaultSidebarCollapsed()"
            (ngModelChange)="onToggleSidebar($event)"
            ariaLabel="Toggle default collapsed sidebar"
          />
        </div>
      </section>
    </div>
  `
})
export class AppearanceSettingsPageComponent {
  protected readonly themeService = inject(ThemeService);
  private readonly notifications = inject(NotificationService);

  protected readonly themeOptions: {
    mode: ThemeMode;
    label: string;
    description: string;
    icon: string;
  }[] = [
    {
      mode: 'light',
      label: 'Light Mode',
      description: 'Crisp high-clarity workspace for daylight environments',
      icon: 'pi pi-sun'
    },
    {
      mode: 'dark',
      label: 'Dark Mode',
      description: 'Low-glare slate palette tuned for extended sessions',
      icon: 'pi pi-moon'
    },
    {
      mode: 'system',
      label: 'System Default',
      description: 'Automatically follow operating system preference',
      icon: 'pi pi-desktop'
    }
  ];

  protected selectTheme(mode: ThemeMode): void {
    this.themeService.setMode(mode);
    this.notifications.success('Theme Updated', `Active theme mode set to ${mode}.`);
  }

  protected onToggleMotion(enabled: boolean): void {
    this.themeService.setReduceMotion(enabled);
  }

  protected onToggleSidebar(collapsed: boolean): void {
    this.themeService.setDefaultSidebarCollapsed(collapsed);
  }
}
