import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { ThemeService } from '@core/services/theme.service';
import { LoadingBarComponent } from '@shared/ui/loading-bar/loading-bar.component';

@Component({
  selector: 'app-auth-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, ToastModule, TooltipModule, LoadingBarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .erp-gateway-backdrop {
      background:
        radial-gradient(circle at 50% 18%, rgba(255, 255, 255, 0.14) 0%, transparent 48%),
        linear-gradient(150deg, #0d3d37 0%, #166a59 48%, #0e2a45 100%);
    }

    :host-context(.app-dark) .erp-gateway-backdrop {
      background:
        radial-gradient(circle at 50% 18%, rgba(20, 184, 166, 0.12) 0%, transparent 48%),
        linear-gradient(150deg, #061416 0%, #0a2926 48%, #071320 100%);
    }

    .erp-grid-overlay {
      background-image:
        linear-gradient(to right, rgba(255, 255, 255, 0.045) 1px, transparent 1px),
        linear-gradient(to bottom, rgba(255, 255, 255, 0.045) 1px, transparent 1px);
      background-size: 36px 36px;
    }
  `,
  template: `
    <app-loading-bar />
    <p-toast position="top-right" />

    <div class="erp-gateway-backdrop min-h-screen flex flex-col justify-between text-white relative overflow-x-hidden">
      <div class="pointer-events-none absolute inset-0 erp-grid-overlay" aria-hidden="true"></div>

      <!-- Slim Dark Translucent ERP Top Strip -->
      <header class="relative z-20 h-11 bg-[#101922]/85 backdrop-blur-md border-b border-white/10">
        <div class="max-w-7xl mx-auto h-full px-4 sm:px-6 flex items-center justify-between gap-4 text-xs">
          <nav aria-label="ERP Gateway links" class="flex items-center gap-4 sm:gap-6 overflow-x-auto whitespace-nowrap">
            <a routerLink="/auth/login" class="inline-flex items-center gap-1.5 font-semibold text-white hover:text-teal-300 no-underline">
              <i class="pi pi-th-large text-[11px] text-teal-300" aria-hidden="true"></i>
              <span>Home</span>
            </a>
            <a routerLink="/site" class="text-white/80 hover:text-white no-underline font-medium">
              College Portals
            </a>
            <a routerLink="/admissions/portal" class="text-white/80 hover:text-white no-underline font-medium">
              Admissions
            </a>
            <a routerLink="/admissions/track" class="hidden sm:inline text-white/80 hover:text-white no-underline font-medium">
              Track Application
            </a>
            <a routerLink="/verify-hall-ticket" class="hidden md:inline text-white/80 hover:text-white no-underline font-medium">
              Hall Ticket Verify
            </a>
            <a routerLink="/verify-certificate" class="hidden md:inline text-white/80 hover:text-white no-underline font-medium">
              Certificate Verify
            </a>
          </nav>

          <div class="flex items-center gap-2 shrink-0">
            <span class="hidden sm:inline-flex items-center gap-1.5 text-[11px] text-teal-200/90 font-medium pr-1">
              <span class="w-1.5 h-1.5 rounded-full bg-emerald-400"></span>
              CollegeERP SaaS
            </span>
            <button
              type="button"
              (click)="themeService.toggleDarkMode()"
              class="w-7 h-7 rounded-md flex items-center justify-center text-white/85 hover:text-white hover:bg-white/10 border border-white/15 bg-transparent cursor-pointer transition-colors"
              [attr.aria-label]="themeService.isDark() ? 'Switch to light mode' : 'Switch to dark mode'"
              [pTooltip]="themeService.isDark() ? 'Light mode' : 'Dark mode'"
            >
              <i [class]="themeService.isDark() ? 'pi pi-sun text-amber-300' : 'pi pi-moon text-teal-200'" class="text-xs"></i>
            </button>
          </div>
        </div>
      </header>

      <!-- Main Gateway / Auth Content -->
      <main class="relative z-10 flex-1 flex items-center justify-center px-4 sm:px-6 py-6 sm:py-8">
        <div
          class="w-full animate-page-enter"
          [class.max-w-6xl]="layoutMode() === 'wide'"
          [class.max-w-4xl]="layoutMode() === 'medium'"
          [class.max-w-md]="layoutMode() === 'compact'"
        >
          <router-outlet />
        </div>
      </main>

      <!-- Bottom Utility Pills & Version Bar (Modeled on Enterprise ERP Launcher) -->
      <footer class="relative z-10 pb-3 pt-1 px-4 sm:px-6">
        <div class="max-w-7xl mx-auto flex flex-wrap items-center justify-between gap-3">
          <a
            routerLink="/site"
            class="inline-flex items-center gap-2.5 pl-3 pr-2 py-1.5 rounded-full bg-white text-slate-800 hover:bg-slate-100 text-xs font-semibold no-underline shadow-md transition-transform hover:-translate-y-0.5"
          >
            <span>Campus Websites</span>
            <span class="w-6 h-6 rounded-full bg-emerald-600 text-white flex items-center justify-center">
              <i class="pi pi-globe text-[11px]" aria-hidden="true"></i>
            </span>
          </a>

          <div class="text-center text-[11px] text-white/75 order-last sm:order-none w-full sm:w-auto">
            Secured with ASP.NET Core Identity, HttpOnly Cookies &amp; CSRF Protection
          </div>

          <a
            routerLink="/admissions/portal"
            class="inline-flex items-center gap-2.5 pl-2 pr-3.5 py-1.5 rounded-full bg-white text-slate-800 hover:bg-slate-100 text-xs font-semibold no-underline shadow-md transition-transform hover:-translate-y-0.5"
          >
            <span class="w-6 h-6 rounded-full bg-amber-500 text-white flex items-center justify-center">
              <i class="pi pi-file-edit text-[11px]" aria-hidden="true"></i>
            </span>
            <span>Admission Enquiry</span>
          </a>
        </div>
      </footer>
    </div>
  `
})
export class AuthLayoutComponent implements OnInit, OnDestroy {
  private readonly router = inject(Router);
  protected readonly themeService = inject(ThemeService);

  protected readonly layoutMode = signal<'wide' | 'medium' | 'compact'>('wide');
  private sub: Subscription | null = null;

  ngOnInit(): void {
    this.updateLayoutMode(this.router.url);
    this.sub = this.router.events
      .pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe((e) => this.updateLayoutMode(e.urlAfterRedirects));
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  private updateLayoutMode(url: string): void {
    const clean = url.split('?')[0];
    if (clean.endsWith('/login') || clean === '/auth' || clean === '/auth/') {
      this.layoutMode.set('wide');
      return;
    }
    if (clean.includes('/register-college')) {
      this.layoutMode.set('medium');
      return;
    }
    this.layoutMode.set('compact');
  }
}
