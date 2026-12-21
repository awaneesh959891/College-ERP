import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { ThemeService } from '@core/services/theme.service';
import { parseApiError } from '@core/http/problem-details.util';
import { WebsiteApiService } from '@core/website/website-api.service';
import { PublicWebsiteDirectoryItemDto } from '@core/website/website.models';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';

@Component({
  selector: 'app-public-website-directory-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, ButtonModule, InputTextModule, EmptyStateComponent, ErrorStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="min-h-screen bg-[var(--surface-canvas)] text-[var(--text-primary)]">
      <header class="sticky top-0 z-30 border-b border-[var(--border-subtle)] bg-[var(--surface-card)]/95 backdrop-blur-md shadow-xs">
        <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between gap-4">
          <div class="flex items-center gap-3">
            <span
              class="w-10 h-10 rounded-xl flex items-center justify-center text-white font-bold text-sm shadow-sm"
              style="background: var(--gradient-brand);"
            >
              <i class="pi pi-graduation-cap text-sm"></i>
            </span>
            <div>
              <div class="text-sm font-bold tracking-tight">CollegeERP Public Campuses</div>
              <div class="text-[11px] text-[var(--text-muted)]">Official Published Institution Portals</div>
            </div>
          </div>
          <div class="flex items-center gap-2">
            <button
              type="button"
              (click)="themeService.toggleDarkMode()"
              class="w-9 h-9 rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] flex items-center justify-center hover:bg-[var(--surface-hover)] cursor-pointer transition-colors"
              [attr.aria-label]="themeService.isDark() ? 'Switch to light theme' : 'Switch to dark theme'"
            >
              <i [class]="themeService.isDark() ? 'pi pi-sun text-amber-400' : 'pi pi-moon text-[var(--text-brand)]'"></i>
            </button>
            <a routerLink="/verify-certificate" class="hidden sm:inline-block no-underline">
              <p-button label="Verify QR" icon="pi pi-qrcode" size="small" severity="secondary" [outlined]="true" />
            </a>
            <a routerLink="/admissions/portal" class="hidden sm:inline-block no-underline">
              <p-button label="Admissions" icon="pi pi-sparkles" size="small" severity="secondary" [outlined]="true" />
            </a>
            <a routerLink="/auth/login" class="no-underline">
              <p-button label="ERP Sign In" icon="pi pi-sign-in" size="small" />
            </a>
          </div>
        </div>
      </header>

      <main class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 sm:py-10 space-y-8 animate-page-enter">
        <!-- Editorial Executive Hero -->
        <section
          class="relative overflow-hidden rounded-3xl p-7 sm:p-11 text-white shadow-lg"
          style="background: var(--gradient-hero-banner);"
        >
          <div class="pointer-events-none absolute -top-20 -right-12 w-72 h-72 rounded-full bg-white/10 blur-3xl" aria-hidden="true"></div>
          <div class="pointer-events-none absolute -bottom-24 left-1/3 w-80 h-80 rounded-full bg-teal-300/15 blur-3xl" aria-hidden="true"></div>

          <div class="relative z-10 grid grid-cols-1 lg:grid-cols-12 gap-8 items-center">
            <div class="lg:col-span-8 space-y-4">
              <span class="inline-flex items-center gap-2 px-3 py-1 rounded-full text-xs font-semibold uppercase tracking-wider bg-white/15 border border-white/25">
                <i class="pi pi-globe text-[11px]"></i>
                Accredited University &amp; Campus Network
              </span>
              <h1 class="text-3xl sm:text-4xl lg:text-5xl font-bold tracking-tight m-0 leading-tight text-white">
                Discover Institutions, Programs &amp; Live Admissions
              </h1>
              <p class="text-sm sm:text-base text-teal-50/90 max-w-2xl m-0 leading-relaxed">
                Explore official campus websites synchronized directly from each institution’s ERP — featuring accredited departments, degree programs, faculty mentors, INR placement outcomes, and online admissions.
              </p>

              <div class="flex flex-col sm:flex-row gap-3 pt-2 max-w-2xl">
                <div class="relative flex-1">
                  <label for="directorySearch" class="sr-only">Search colleges by name, city, or accreditation</label>
                  <input
                    id="directorySearch"
                    pInputText
                    [(ngModel)]="query"
                    placeholder="Search college by name, city, NAAC grade..."
                    class="w-full bg-white text-slate-900 placeholder:text-slate-400 border-0 shadow-md"
                  />
                </div>
                <button
                  type="button"
                  (click)="onlyOpenAdmissions.set(!onlyOpenAdmissions())"
                  class="px-4 py-2.5 rounded-xl text-xs font-semibold border cursor-pointer transition-all shrink-0 flex items-center justify-center gap-2"
                  [class]="onlyOpenAdmissions() ? 'bg-white text-teal-800 border-white shadow-md' : 'bg-white/15 text-white border-white/30 hover:bg-white/25'"
                >
                  <i [class]="onlyOpenAdmissions() ? 'pi pi-check-circle' : 'pi pi-filter'" class="text-xs"></i>
                  <span>Open Admissions Only</span>
                </button>
              </div>
            </div>

            <div class="lg:col-span-4 grid grid-cols-2 gap-3">
              <div class="rounded-2xl bg-white/12 border border-white/20 backdrop-blur-sm p-4">
                <div class="text-2xl font-bold text-white">{{ colleges().length }}</div>
                <div class="text-xs text-teal-100 mt-0.5">Published Campuses</div>
              </div>
              <div class="rounded-2xl bg-white/12 border border-white/20 backdrop-blur-sm p-4">
                <div class="text-2xl font-bold text-white">{{ totalCourses() }}</div>
                <div class="text-xs text-teal-100 mt-0.5">Active Programs</div>
              </div>
              <div class="rounded-2xl bg-white/12 border border-white/20 backdrop-blur-sm p-4">
                <div class="text-2xl font-bold text-emerald-300">{{ totalOpenAdmissions() }}</div>
                <div class="text-xs text-teal-100 mt-0.5">Open Intake Cycles</div>
              </div>
              <div class="rounded-2xl bg-white/12 border border-white/20 backdrop-blur-sm p-4">
                <div class="text-2xl font-bold text-white">100%</div>
                <div class="text-xs text-teal-100 mt-0.5">Live ERP Synced</div>
              </div>
            </div>
          </div>
        </section>

        @if (loading()) {
          <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            @for (i of [1, 2, 3]; track i) {
              <div class="h-72 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] animate-pulse"></div>
            }
          </div>
        } @else if (error(); as err) {
          <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.traceId" (retry)="loadDirectory()" />
        } @else if (filteredColleges().length === 0) {
          <app-empty-state
            title="No published college websites found"
            description="Institutions appear here as soon as a College Administrator publishes their website in the Website CMS Studio."
          />
        } @else {
          <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 animate-stagger">
            @for (col of filteredColleges(); track col.collegeId) {
              <article class="surface-card surface-card-interactive relative overflow-hidden p-6 flex flex-col justify-between gap-5">
                <div
                  class="absolute inset-x-0 top-0 h-1.5"
                  [style.background]="'linear-gradient(90deg, ' + col.primaryColor + ', ' + col.secondaryColor + ')'"
                  aria-hidden="true"
                ></div>

                <div class="space-y-4 pt-1">
                  <div class="flex items-start justify-between gap-3">
                    <div
                      class="w-14 h-14 rounded-2xl flex items-center justify-center text-white font-bold text-base shrink-0 shadow-sm overflow-hidden"
                      [style.background]="'linear-gradient(135deg, ' + col.primaryColor + ', ' + col.secondaryColor + ')'"
                    >
                      @if (col.hasLogo) {
                        <img
                          [src]="api.getPublicLogoUrl(col.slug)"
                          [alt]="col.name + ' logo'"
                          class="w-full h-full object-cover"
                        />
                      } @else {
                        <span>{{ (col.shortName || col.name).slice(0, 2).toUpperCase() }}</span>
                      }
                    </div>
                    <div class="flex flex-col items-end gap-1">
                      @if (col.accreditationGrade) {
                        <span class="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[var(--tint-violet-bg)] text-[var(--tint-violet-text)] border border-[var(--tint-violet-border)]">
                          {{ col.accreditationGrade }}
                        </span>
                      }
                      @if (col.openAdmissionCyclesCount > 0) {
                        <span class="px-2 py-0.5 rounded-full text-[10px] font-semibold bg-[var(--status-success-bg)] text-[var(--status-success-text)] border border-[var(--status-success-border)]">
                          Admissions Open
                        </span>
                      }
                    </div>
                  </div>

                  <div>
                    <h2 class="text-lg font-bold tracking-tight m-0">{{ col.name }}</h2>
                    <p class="text-xs text-[var(--text-muted)] mt-1 mb-0 flex items-center gap-1.5">
                      <i class="pi pi-map-marker text-[11px]"></i>
                      <span>{{ formatLocation(col) }}</span>
                      @if (col.establishedYear) {
                        <span>• Est. {{ col.establishedYear }}</span>
                      }
                    </p>
                  </div>

                  <p class="text-sm text-[var(--text-secondary)] m-0 line-clamp-2 leading-relaxed">{{ col.tagline }}</p>

                  <div class="grid grid-cols-3 gap-2 pt-3 border-t border-[var(--border-subtle)] text-center text-xs">
                    <div class="rounded-xl bg-[var(--surface-subtle)] p-2">
                      <div class="font-bold text-sm text-[var(--text-primary)]">{{ col.departmentCount }}</div>
                      <div class="text-[11px] text-[var(--text-muted)]">Depts</div>
                    </div>
                    <div class="rounded-xl bg-[var(--surface-subtle)] p-2">
                      <div class="font-bold text-sm text-[var(--text-primary)]">{{ col.courseCount }}</div>
                      <div class="text-[11px] text-[var(--text-muted)]">Courses</div>
                    </div>
                    <div class="rounded-xl bg-[var(--surface-subtle)] p-2">
                      <div class="font-bold text-sm text-[var(--status-success-text)]">{{ col.openAdmissionCyclesCount }}</div>
                      <div class="text-[11px] text-[var(--text-muted)]">Cycles</div>
                    </div>
                  </div>
                </div>

                <div class="flex flex-wrap items-center gap-2 pt-1">
                  <a [routerLink]="['/site', col.slug]" class="flex-1 no-underline">
                    <p-button label="Explore Campus" icon="pi pi-arrow-right" iconPos="right" size="small" styleClass="w-full" />
                  </a>
                  <a [routerLink]="['/admissions/portal', col.slug]" class="no-underline">
                    <p-button label="Apply" icon="pi pi-send" size="small" severity="secondary" [outlined]="true" />
                  </a>
                </div>
              </article>
            }
          </div>
        }
      </main>
    </div>
  `
})
export class PublicWebsiteDirectoryPage implements OnInit {
  protected readonly api = inject(WebsiteApiService);
  protected readonly themeService = inject(ThemeService);

  protected readonly loading = signal(true);
  protected readonly error = signal<{ title: string; detail: string; traceId?: string } | null>(null);
  protected readonly colleges = signal<PublicWebsiteDirectoryItemDto[]>([]);
  protected readonly onlyOpenAdmissions = signal(false);
  protected query = '';

  protected readonly totalCourses = computed(() =>
    this.colleges().reduce((sum, c) => sum + c.courseCount, 0)
  );

  protected readonly totalOpenAdmissions = computed(() =>
    this.colleges().reduce((sum, c) => sum + c.openAdmissionCyclesCount, 0)
  );

  protected readonly filteredColleges = computed(() => {
    const q = this.query.trim().toLowerCase();
    const openOnly = this.onlyOpenAdmissions();
    return this.colleges().filter((c) => {
      if (openOnly && c.openAdmissionCyclesCount <= 0) return false;
      if (!q) return true;
      return (
        c.name.toLowerCase().includes(q) ||
        (c.city ?? '').toLowerCase().includes(q) ||
        (c.tagline ?? '').toLowerCase().includes(q) ||
        (c.accreditationGrade ?? '').toLowerCase().includes(q)
      );
    });
  });

  ngOnInit(): void {
    void this.loadDirectory();
  }

  protected formatLocation(col: PublicWebsiteDirectoryItemDto): string {
    return [col.city, col.state, col.country].filter(Boolean).join(', ') || 'Campus';
  }

  protected async loadDirectory(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.colleges.set(await firstValueFrom(this.api.getPublicDirectory()));
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }
}
