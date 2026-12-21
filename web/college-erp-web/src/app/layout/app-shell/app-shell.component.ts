import {
  ChangeDetectionStrategy,
  Component,
  HostListener,
  OnInit,
  computed,
  effect,
  inject,
  signal,
  untracked
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { AuthService } from '@core/auth/auth.service';
import { NotificationCenterService } from '@core/notifications/notification-center.service';
import { SAAS_FEATURES, SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import { BreadcrumbService } from '@core/services/breadcrumb.service';
import { SystemApiService } from '@core/services/system-api.service';
import { TenantContextService } from '@core/services/tenant-context.service';
import { ThemeService } from '@core/services/theme.service';
import { LoadingBarComponent } from '@shared/ui/loading-bar/loading-bar.component';
import { CommandSearchComponent } from '@shared/ui/command-search/command-search.component';

type NavHue = 'indigo' | 'violet' | 'cyan' | 'emerald' | 'amber' | 'rose';

interface NavLink {
  label: string;
  route: string;
  icon: string;
  badge?: string;
  requiresAuth?: boolean;
  platformAdminOnly?: boolean;
  permission?: string;
  anyPermissions?: string[];
  feature?: string;
  anyFeatures?: string[];
}

interface NavGroup {
  title: string;
  hue: NavHue;
  items: NavLink[];
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    ButtonModule,
    TooltipModule,
    ToastModule,
    ConfirmDialogModule,
    LoadingBarComponent,
    CommandSearchComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [
    `
      .sidebar-shell {
        width: var(--sidebar-width);
        transition: width var(--duration-normal) var(--ease-standard);
      }

      .sidebar-shell.collapsed {
        width: var(--sidebar-collapsed-width);
      }

      .topbar-glass {
        height: var(--topbar-height);
        background: var(--surface-topbar);
        box-shadow: 0 1px 2px rgba(15, 41, 66, 0.04);
      }

      .nav-item-link {
        color: var(--erp-rail-text);
      }

      .nav-item-link:hover {
        background: var(--erp-rail-hover);
        color: var(--erp-rail-text-active);
      }

      .nav-item-link.nav-active {
        background: var(--erp-rail-active);
        color: var(--erp-rail-text-active);
        font-weight: 600;
        box-shadow: inset 3px 0 0 #14b8a6;
      }

      .nav-item-link.nav-active .nav-icon-badge {
        background: #14b8a6;
        color: #ffffff;
      }
    `
  ],
  template: `
    <app-loading-bar />
    <p-toast position="top-right" />
    <p-confirmdialog />
    <app-command-search [(visible)]="searchOpen" />

    <div class="min-h-screen flex bg-[var(--surface-canvas)] text-[var(--text-primary)]">
      @if (mobileMenuOpen()) {
        <div
          class="fixed inset-0 z-40 bg-black/50 backdrop-blur-xs lg:hidden transition-opacity"
          (click)="mobileMenuOpen.set(false)"
          aria-hidden="true"
        ></div>
      }

      <aside
        class="sidebar-shell fixed lg:sticky top-0 left-0 z-50 h-screen flex flex-col border-r shrink-0 transition-transform duration-200 lg:translate-x-0"
        style="background: var(--erp-rail-bg); border-color: var(--erp-rail-border);"
        [class.collapsed]="sidebarCollapsed()"
        [class.-translate-x-full]="!mobileMenuOpen()"
        [class.translate-x-0]="mobileMenuOpen()"
        aria-label="Primary navigation"
      >
        <div
          class="h-[var(--topbar-height)] flex items-center justify-between px-3.5 border-b shrink-0 relative overflow-hidden"
          style="border-color: var(--erp-rail-border);"
        >
          <a
            routerLink="/overview"
            class="flex items-center gap-2.5 no-underline text-white min-w-0"
            (click)="mobileMenuOpen.set(false)"
          >
            <span
              class="w-8 h-8 rounded-lg flex items-center justify-center text-white shrink-0 shadow-xs"
              style="background: var(--gradient-brand);"
            >
              <i class="pi pi-graduation-cap text-sm"></i>
            </span>
            @if (!sidebarCollapsed()) {
              <div class="min-w-0 leading-tight">
                <div class="text-sm font-bold tracking-tight truncate text-white">CollegeERP</div>
                <div class="text-[10px] font-semibold uppercase tracking-wider text-teal-300 truncate">Enterprise ERP</div>
              </div>
            }
          </a>

          <button
            type="button"
            class="lg:hidden w-8 h-8 rounded-md flex items-center justify-center text-slate-300 hover:bg-white/10 border-0 bg-transparent cursor-pointer"
            (click)="mobileMenuOpen.set(false)"
            aria-label="Close navigation menu"
          >
            <i class="pi pi-times text-sm"></i>
          </button>
        </div>

        <nav class="flex-1 overflow-y-auto px-2.5 py-3 space-y-4">
          @for (group of visibleNavGroups(); track group.title) {
            <div>
              @if (!sidebarCollapsed()) {
                <div class="px-2 mb-1.5 flex items-center gap-1.5">
                  <span
                    class="w-1.5 h-1.5 rounded-full shrink-0"
                    [style.background]="groupDotGradient(group.hue)"
                    aria-hidden="true"
                  ></span>
                  <span class="text-[10px] font-bold uppercase tracking-wider" style="color: var(--erp-rail-muted);">
                    {{ group.title }}
                  </span>
                </div>
              }
              <ul class="list-none m-0 p-0 space-y-0.5">
                @for (item of group.items; track item.route) {
                  <li>
                    <a
                      [routerLink]="item.route"
                      routerLinkActive="nav-active"
                      [pTooltip]="sidebarCollapsed() ? item.label : ''"
                      tooltipPosition="right"
                      (click)="mobileMenuOpen.set(false)"
                      class="nav-item-link flex items-center gap-2.5 px-2 py-1.5 rounded-lg text-[12.5px] no-underline transition-colors"
                      [class.justify-center]="sidebarCollapsed()"
                    >
                      <span
                        class="nav-icon-badge w-6 h-6 rounded-md flex items-center justify-center shrink-0 bg-white/10 transition-colors"
                        aria-hidden="true"
                      >
                        <i [class]="item.icon" class="text-[11px]"></i>
                      </span>
                      @if (!sidebarCollapsed()) {
                        <span class="truncate flex-1">{{ item.label }}</span>
                        @if (item.badge) {
                          <span
                            class="text-[10px] font-semibold px-1.5 py-0.5 rounded bg-teal-500/20 text-teal-200"
                          >
                            {{ item.badge }}
                          </span>
                        }
                      }
                    </a>
                  </li>
                }
              </ul>
            </div>
          }
        </nav>

        <div class="p-2.5 border-t shrink-0" style="border-color: var(--erp-rail-border);">
          <button
            type="button"
            (click)="toggleSidebarCollapse()"
            class="hidden lg:flex w-full items-center gap-2.5 px-2.5 py-2 rounded-lg text-xs font-medium text-slate-300 hover:bg-white/10 hover:text-white border-0 bg-transparent cursor-pointer transition-colors"
            [class.justify-center]="sidebarCollapsed()"
            [attr.aria-label]="sidebarCollapsed() ? 'Expand sidebar' : 'Collapse sidebar'"
          >
            <i
              [class]="sidebarCollapsed() ? 'pi pi-angle-double-right' : 'pi pi-angle-double-left'"
              class="text-xs"
            ></i>
            @if (!sidebarCollapsed()) {
              <span>Collapse rail</span>
            }
          </button>
        </div>
      </aside>

      <div class="flex-1 min-w-0 flex flex-col">
        <header
          class="topbar-glass sticky top-0 z-30 border-b border-[var(--border-subtle)] px-4 sm:px-6 flex items-center justify-between gap-3"
        >
          <div class="flex items-center gap-3 min-w-0">
            <button
              type="button"
              class="lg:hidden w-9 h-9 rounded-lg flex items-center justify-center text-[var(--text-secondary)] hover:bg-[var(--surface-hover)] border border-[var(--border-subtle)] bg-[var(--surface-card)] cursor-pointer"
              (click)="mobileMenuOpen.set(true)"
              aria-label="Open navigation menu"
            >
              <i class="pi pi-bars text-sm"></i>
            </button>

            <nav aria-label="Breadcrumb" class="flex items-center gap-1.5 text-xs sm:text-sm min-w-0">
              <a
                routerLink="/overview"
                class="text-[var(--text-muted)] hover:text-[var(--text-primary)] no-underline hidden sm:inline-flex items-center font-semibold"
              >
                ERP
              </a>
              @for (crumb of breadcrumbs.items(); track crumb.url; let last = $last) {
                <i class="pi pi-angle-right text-xs text-[var(--text-muted)] hidden sm:inline"></i>
                @if (last) {
                  <span class="font-semibold text-[var(--text-primary)] truncate">
                    {{ crumb.label }}
                  </span>
                } @else {
                  <a
                    [routerLink]="crumb.url"
                    class="text-[var(--text-secondary)] hover:text-[var(--text-primary)] no-underline truncate"
                  >
                    {{ crumb.label }}
                  </a>
                }
              }
            </nav>
          </div>

          <div class="flex items-center gap-2 shrink-0">
            @if (auth.isPlatformAdmin() && tenantContext.colleges().length > 0) {
              <div
                class="hidden md:flex items-center gap-1.5 pl-2.5 pr-2 py-1 rounded-xl border border-[var(--tint-violet-border)] bg-[var(--tint-violet-bg)] text-xs"
                title="Active college scope for Platform Admin operations"
              >
                <i class="pi pi-building text-[11px] text-[var(--tint-violet-text)]" aria-hidden="true"></i>
                <label for="globalCollegeSwitcher" class="sr-only">Active College</label>
                <select
                  id="globalCollegeSwitcher"
                  [ngModel]="tenantContext.activeCollegeId() ?? ''"
                  (ngModelChange)="onSelectActiveCollege($event)"
                  class="bg-transparent border-0 text-xs font-semibold text-[var(--tint-violet-text)] focus:outline-none cursor-pointer max-w-[190px] truncate"
                >
                  @for (college of tenantContext.colleges(); track college.id) {
                    <option [value]="college.id" class="bg-[var(--surface-card)] text-[var(--text-primary)]">
                      {{ college.shortName || college.name }} ({{ college.status }})
                    </option>
                  }
                </select>
              </div>
            } @else if (auth.user()?.tenantId) {
              <span
                class="hidden md:inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-semibold bg-[var(--tint-indigo-bg)] text-[var(--tint-indigo-text)] border border-[var(--tint-indigo-border)]"
                title="Active institution role"
              >
                <i class="pi pi-building text-[11px]" aria-hidden="true"></i>
                <span>{{ auth.user()!.roles[0] || auth.user()!.jobTitle || 'College Tenant' }}</span>
              </span>
            }

            @if (entitlements.planName(); as activePlan) {
              <span
                class="hidden lg:inline-flex items-center gap-1.5 px-2.5 py-1 rounded-md text-[11px] font-semibold border border-[var(--tint-emerald-border)] bg-[var(--tint-emerald-bg)] text-[var(--tint-emerald-text)]"
                [title]="'Active Subscription Plan: ' + activePlan"
              >
                <i class="pi pi-verified text-[10px]" aria-hidden="true"></i>
                <span>{{ activePlan }}</span>
              </span>
            }

            <button
              type="button"
              (click)="searchOpen.set(true)"
              class="flex items-center gap-2 px-3 py-1.5 rounded-lg text-xs text-[var(--text-secondary)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] border border-[var(--border-subtle)] cursor-pointer transition-colors"
              aria-label="Open global search"
            >
              <i class="pi pi-search text-xs"></i>
              <span class="hidden md:inline">Search...</span>
              <kbd
                class="hidden sm:inline text-[10px] font-mono-code px-1.5 py-0.5 rounded bg-[var(--surface-muted)] text-[var(--text-muted)] border border-[var(--border-subtle)]"
              >
                Ctrl K
              </kbd>
            </button>

            @if (auth.isPlatformAdmin()) {
              <a
                routerLink="/overview"
                class="hidden sm:inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-semibold no-underline border transition-colors"
                [class]="apiPillClasses()"
                title="Backend API live status"
              >
                <span class="w-1.5 h-1.5 rounded-full bg-current animate-pulse-soft"></span>
                <span>{{ apiStatusText() }}</span>
              </a>
            }

            @if (auth.isAuthenticated() && auth.hasPermission('notifications.self')) {
              <div class="relative">
                <button
                  type="button"
                  (click)="toggleBellMenu()"
                  class="relative w-9 h-9 rounded-xl flex items-center justify-center text-[var(--text-secondary)] hover:bg-[var(--surface-hover)] border border-[var(--border-subtle)] bg-[var(--surface-card)] cursor-pointer transition-colors"
                  aria-label="Open notifications"
                  pTooltip="Notifications & live alerts"
                  tooltipPosition="bottom"
                >
                  <i
                    class="pi pi-bell text-sm"
                    [class.text-[var(--brand-primary)]]="notificationCenter.unreadCount() > 0"
                  ></i>
                  @if (notificationCenter.unreadCount() > 0) {
                    <span
                      class="absolute -top-1 -right-1 min-w-[1.125rem] h-[1.125rem] px-1 rounded-full bg-[var(--brand-primary)] text-white text-[10px] font-bold flex items-center justify-center shadow-sm animate-pulse-soft"
                    >
                      {{ notificationCenter.unreadCount() > 99 ? '99+' : notificationCenter.unreadCount() }}
                    </span>
                  }
                </button>

                @if (bellOpen()) {
                  <button
                    type="button"
                    aria-label="Close notifications"
                    class="fixed inset-0 z-40 bg-transparent border-0 cursor-default"
                    (click)="bellOpen.set(false)"
                  ></button>
                  <div
                    class="absolute right-0 mt-2 w-80 sm:w-96 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] shadow-xl z-50 overflow-hidden transition-all"
                    role="dialog"
                    aria-label="Recent notifications"
                  >
                    <div class="px-4 py-3 border-b border-[var(--border-subtle)] flex items-center justify-between">
                      <div class="flex items-center gap-2">
                        <span class="text-sm font-semibold text-[var(--text-primary)]">Notifications</span>
                        <span
                          class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-semibold border"
                          [class]="
                            notificationCenter.connected()
                              ? 'border-[var(--status-success-border)] bg-[var(--status-success-bg)] text-[var(--status-success-text)]'
                              : 'border-[var(--border-subtle)] text-[var(--text-muted)]'
                          "
                        >
                          <span class="w-1.5 h-1.5 rounded-full bg-current"></span>
                          {{ notificationCenter.connected() ? 'Live' : 'Synced' }}
                        </span>
                      </div>
                      @if (notificationCenter.unreadCount() > 0) {
                        <button
                          type="button"
                          (click)="markAllNotificationsRead()"
                          class="text-xs font-medium text-[var(--brand-primary)] hover:underline bg-transparent border-0 cursor-pointer"
                        >
                          Mark all read
                        </button>
                      }
                    </div>

                    <div class="max-h-80 overflow-y-auto divide-y divide-[var(--border-subtle)]">
                      @for (item of notificationCenter.recentInbox(); track item.id) {
                        <button
                          type="button"
                          (click)="openNotificationItem(item.id, item.actionUrl ?? null)"
                          class="w-full text-left px-4 py-3 hover:bg-[var(--surface-hover)] transition-colors flex items-start gap-2.5 bg-transparent border-0 cursor-pointer"
                          [class.bg-[var(--surface-subtle)]]="!item.readAtUtc"
                        >
                          <span
                            class="mt-1.5 w-2 h-2 rounded-full shrink-0"
                            [class]="item.readAtUtc ? 'bg-transparent' : 'bg-[var(--brand-primary)]'"
                          ></span>
                          <div class="min-w-0 flex-1">
                            <p class="text-xs font-semibold text-[var(--text-primary)] m-0 truncate">{{ item.subject }}</p>
                            <p class="text-xs text-[var(--text-secondary)] m-0 mt-0.5 line-clamp-2">{{ item.body }}</p>
                            <span class="text-[11px] text-[var(--text-muted)] mt-1 inline-block">
                              {{ item.eventType }} · {{ item.createdAtUtc | date: 'short' }}
                            </span>
                          </div>
                        </button>
                      } @empty {
                        <div class="px-4 py-8 text-center text-xs text-[var(--text-muted)]">
                          No in-app notifications yet.
                        </div>
                      }
                    </div>

                    <div class="px-4 py-2.5 border-t border-[var(--border-subtle)] bg-[var(--surface-subtle)] flex items-center justify-between">
                      <a
                        routerLink="/notifications/center"
                        (click)="bellOpen.set(false)"
                        class="text-xs font-semibold text-[var(--brand-primary)] hover:underline no-underline"
                      >
                        Open Notification Center
                      </a>
                      <span class="text-[11px] text-[var(--text-muted)]">
                        {{ notificationCenter.unreadCount() }} unread
                      </span>
                    </div>
                  </div>
                }
              </div>
            }

            <button
              type="button"
              (click)="themeService.toggleDarkMode()"
              class="w-9 h-9 rounded-xl flex items-center justify-center text-[var(--text-secondary)] hover:bg-[var(--surface-hover)] border border-[var(--border-subtle)] bg-[var(--surface-card)] cursor-pointer transition-colors"
              [attr.aria-label]="themeService.isDark() ? 'Switch to light mode' : 'Switch to dark mode'"
              [pTooltip]="themeService.isDark() ? 'Light mode' : 'Dark mode'"
              tooltipPosition="bottom"
            >
              <i [class]="themeService.isDark() ? 'pi pi-sun text-amber-400' : 'pi pi-moon text-indigo-500'" class="text-sm"></i>
            </button>

            <div class="relative">
              <button
                type="button"
                (click)="toggleProfileMenu()"
                class="flex items-center gap-2.5 pl-1.5 pr-3 py-1 rounded-xl bg-[var(--surface-card)] hover:bg-[var(--surface-hover)] border border-[var(--border-subtle)] cursor-pointer transition-colors"
                [attr.aria-expanded]="profileMenuOpen()"
                aria-haspopup="menu"
                aria-label="Open profile and account menu"
              >
                <span
                  class="w-8 h-8 rounded-lg flex items-center justify-center text-xs font-bold text-white shadow-xs shrink-0"
                  style="background: var(--gradient-brand);"
                >
                  {{ userInitials() }}
                </span>
                <div class="hidden md:flex flex-col items-start text-left leading-tight min-w-0">
                  <span class="text-xs font-semibold text-[var(--text-primary)] truncate max-w-[140px]">
                    {{ userDisplayLabel() }}
                  </span>
                  @if (auth.user(); as u) {
                    <span class="text-[10px] font-medium text-[var(--text-muted)] truncate max-w-[140px]">
                      {{ u.roles[0] || u.jobTitle || 'ERP Member' }}
                    </span>
                  }
                </div>
                <i
                  class="pi pi-chevron-down text-[10px] text-[var(--text-muted)] transition-transform duration-150"
                  [class.rotate-180]="profileMenuOpen()"
                ></i>
              </button>

              @if (profileMenuOpen()) {
                <button
                  type="button"
                  aria-label="Close profile menu"
                  class="fixed inset-0 z-[70] bg-transparent border-0 cursor-default"
                  (click)="profileMenuOpen.set(false)"
                ></button>
                <div
                  class="absolute right-0 mt-2 w-72 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] shadow-xl z-[80] overflow-hidden animate-fade-in"
                  role="menu"
                  aria-label="Account menu"
                >
                  @if (auth.user(); as currentUser) {
                    <div class="p-4 border-b border-[var(--border-subtle)] bg-[var(--surface-subtle)] flex items-center gap-3">
                      <span
                        class="w-10 h-10 rounded-xl flex items-center justify-center text-sm font-bold text-white shadow-sm shrink-0"
                        style="background: var(--gradient-brand);"
                      >
                        {{ userInitials() }}
                      </span>
                      <div class="min-w-0 flex-1">
                        <div class="text-sm font-bold text-[var(--text-primary)] truncate">{{ currentUser.displayName }}</div>
                        <div class="text-xs text-[var(--text-muted)] truncate">{{ currentUser.email }}</div>
                        <span class="inline-flex items-center gap-1 mt-1 px-2 py-0.5 rounded-full text-[10px] font-semibold bg-[var(--tint-violet-bg)] text-[var(--tint-violet-text)] border border-[var(--tint-violet-border)]">
                          {{ currentUser.roles[0] || 'Authenticated User' }}
                        </span>
                      </div>
                    </div>

                    <div class="p-1.5 space-y-0.5">
                      <button
                        type="button"
                        role="menuitem"
                        (click)="navigateFromProfile('/profile')"
                        class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left transition-colors"
                      >
                        <i class="pi pi-user text-xs text-[var(--text-brand)]"></i>
                        <span>User Profile</span>
                      </button>
                      <button
                        type="button"
                        role="menuitem"
                        (click)="navigateFromProfile('/settings/security')"
                        class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left transition-colors"
                      >
                        <i class="pi pi-shield text-xs text-[var(--text-brand)]"></i>
                        <span>Security &amp; MFA Settings</span>
                      </button>
                      @if (auth.hasPermission('tenant.profile.read')) {
                        <button
                          type="button"
                          role="menuitem"
                          (click)="navigateFromProfile('/college/workspace')"
                          class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left transition-colors"
                        >
                          <i class="pi pi-building text-xs text-[var(--text-brand)]"></i>
                          <span>College Workspace</span>
                        </button>
                      }
                      <button
                        type="button"
                        role="menuitem"
                        (click)="navigateFromProfile('/settings/appearance')"
                        class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left transition-colors"
                      >
                        <i class="pi pi-sliders-h text-xs text-[var(--text-secondary)]"></i>
                        <span>Appearance Settings</span>
                      </button>
                      <button
                        type="button"
                        role="menuitem"
                        (click)="themeService.toggleDarkMode()"
                        class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left transition-colors"
                      >
                        <i [class]="themeService.isDark() ? 'pi pi-sun text-amber-400' : 'pi pi-moon text-[var(--text-brand)]'" class="text-xs"></i>
                        <span>{{ themeService.isDark() ? 'Switch to Light Mode' : 'Switch to Dark Mode' }}</span>
                      </button>
                      @if (auth.isPlatformAdmin()) {
                        <button
                          type="button"
                          role="menuitem"
                          (click)="openApiReference()"
                          class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left transition-colors"
                        >
                          <i class="pi pi-external-link text-xs text-[var(--text-secondary)]"></i>
                          <span>OpenAPI Docs (Scalar)</span>
                        </button>
                      }
                    </div>

                    <div class="p-1.5 border-t border-[var(--border-subtle)] bg-[var(--surface-subtle)]">
                      <button
                        type="button"
                        role="menuitem"
                        (click)="signOut()"
                        class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-semibold text-rose-600 dark:text-rose-400 hover:bg-rose-500/10 border-0 bg-transparent cursor-pointer text-left transition-colors"
                      >
                        <i class="pi pi-sign-out text-xs"></i>
                        <span>Sign Out</span>
                      </button>
                    </div>
                  } @else {
                    <div class="p-2 space-y-1">
                      <button
                        type="button"
                        role="menuitem"
                        (click)="navigateFromProfile('/auth/login')"
                        class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-semibold text-[var(--text-brand)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left"
                      >
                        <i class="pi pi-sign-in text-xs"></i>
                        <span>Sign In to CollegeERP</span>
                      </button>
                      <button
                        type="button"
                        role="menuitem"
                        (click)="navigateFromProfile('/site')"
                        class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left"
                      >
                        <i class="pi pi-globe text-xs"></i>
                        <span>Public College Websites</span>
                      </button>
                      <button
                        type="button"
                        role="menuitem"
                        (click)="themeService.toggleDarkMode()"
                        class="w-full flex items-center gap-2.5 px-3 py-2 rounded-xl text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] border-0 bg-transparent cursor-pointer text-left"
                      >
                        <i [class]="themeService.isDark() ? 'pi pi-sun text-amber-400' : 'pi pi-moon'" class="text-xs"></i>
                        <span>{{ themeService.isDark() ? 'Switch to Light Mode' : 'Switch to Dark Mode' }}</span>
                      </button>
                    </div>
                  }
                </div>
              }
            </div>
          </div>
        </header>

        <main class="flex-1 w-full max-w-[var(--content-max-width)] mx-auto px-4 sm:px-6 py-4">
          <div class="animate-page-enter">
            <router-outlet />
          </div>
        </main>
      </div>
    </div>
  `
})
export class AppShellComponent implements OnInit {
  private readonly router = inject(Router);
  private readonly systemApi = inject(SystemApiService);
  protected readonly auth = inject(AuthService);
  protected readonly tenantContext = inject(TenantContextService);
  protected readonly entitlements = inject(SubscriptionEntitlementService);
  protected readonly notificationCenter = inject(NotificationCenterService);
  protected readonly breadcrumbs = inject(BreadcrumbService);
  protected readonly themeService = inject(ThemeService);

  protected readonly sidebarCollapsed = signal(this.themeService.defaultSidebarCollapsed());
  protected readonly mobileMenuOpen = signal(false);
  protected readonly searchOpen = signal(false);
  protected readonly bellOpen = signal(false);
  protected readonly profileMenuOpen = signal(false);
  protected readonly apiHealthState = signal<'checking' | 'connected' | 'degraded' | 'offline'>('checking');

  constructor() {
    effect(() => {
      const user = this.auth.user();
      const isPlatformAdmin = this.auth.isPlatformAdmin();
      const activeCollegeId = this.tenantContext.activeCollegeId();
      untracked(() => {
        if (!user) {
          this.tenantContext.clear();
          this.entitlements.clear();
          return;
        }
        if (isPlatformAdmin) {
          void this.tenantContext.loadCollegesForPlatformAdmin();
        } else {
          this.tenantContext.clear();
        }
        void this.entitlements.load(isPlatformAdmin ? activeCollegeId : null, true);
      });
    });
  }

  private readonly navGroups: NavGroup[] = [
    {
      title: 'Workspace Home',
      hue: 'indigo',
      items: [
        { label: 'ERP Command Center', route: '/overview', icon: 'pi pi-th-large' },
        { label: 'UI Design System', route: '/design-system', icon: 'pi pi-palette', requiresAuth: true, platformAdminOnly: true }
      ]
    },
    {
      title: 'SaaS Platform',
      hue: 'violet',
      items: [
        { label: 'SaaS Dashboard', route: '/saas/dashboard', icon: 'pi pi-chart-bar', requiresAuth: true, permission: 'colleges.read' },
        { label: 'College Directory', route: '/saas/colleges', icon: 'pi pi-building', requiresAuth: true, permission: 'colleges.read' },
        { label: 'Onboard College', route: '/saas/onboarding', icon: 'pi pi-plus-circle', requiresAuth: true, permission: 'colleges.create' },
        { label: 'Subscriptions', route: '/saas/subscriptions', icon: 'pi pi-credit-card', requiresAuth: true, permission: 'subscriptions.read' },
        { label: 'Feature Gates', route: '/saas/features', icon: 'pi pi-sliders-v', requiresAuth: true, permission: 'subscriptions.read' },
        { label: 'Platform Operations', route: '/saas/operations', icon: 'pi pi-shield', requiresAuth: true, anyPermissions: ['saas.platform.manage', 'saas.support.manage'] }
      ]
    },
    {
      title: 'My College',
      hue: 'cyan',
      items: [
        { label: 'College Workspace', route: '/college/workspace', icon: 'pi pi-graduation-cap', requiresAuth: true, permission: 'tenant.profile.read' },
        { label: 'Billing, Domains & API', route: '/saas/commercial', icon: 'pi pi-key', requiresAuth: true, anyPermissions: ['saas.billing.manage', 'saas.developer.manage'] }
      ]
    },
    {
      title: 'College Administration',
      hue: 'indigo',
      items: [
        { label: 'Admin Control Center', route: '/admin/overview', icon: 'pi pi-th-large', requiresAuth: true, permission: 'admin.structure.read' },
        { label: 'Academic Structure', route: '/admin/structure', icon: 'pi pi-sitemap', requiresAuth: true, permission: 'admin.structure.read' },
        { label: 'Subjects & Sections', route: '/admin/curriculum', icon: 'pi pi-book', requiresAuth: true, permission: 'admin.structure.read' },
        { label: 'Campuses & Facilities', route: '/admin/facilities', icon: 'pi pi-building', requiresAuth: true, permission: 'admin.facilities.read' },
        { label: 'Academic Calendar', route: '/admin/calendar', icon: 'pi pi-calendar', requiresAuth: true, permission: 'admin.calendar.read' },
        { label: 'Notices & Governance', route: '/admin/governance', icon: 'pi pi-megaphone', requiresAuth: true, permission: 'admin.communications.read' }
      ]
    },
    {
      title: 'Admissions',
      hue: 'emerald',
      items: [
        { label: 'Admissions Analytics', route: '/admissions/dashboard', icon: 'pi pi-chart-line', requiresAuth: true, permission: 'admissions.read' },
        { label: 'Cycles, Forms & Quotas', route: '/admissions/cycles', icon: 'pi pi-sliders-v', requiresAuth: true, permission: 'admissions.read' },
        { label: 'Applications & Enrollment', route: '/admissions/applications', icon: 'pi pi-id-card', requiresAuth: true, permission: 'admissions.read' },
        { label: 'Exams, Merit & Seats', route: '/admissions/selection', icon: 'pi pi-check-square', requiresAuth: true, permission: 'admissions.read' },
        { label: 'Public Admission Portal', route: '/admissions/portal', icon: 'pi pi-globe' },
        { label: 'Applicant Tracker', route: '/admissions/track', icon: 'pi pi-search' }
      ]
    },
    {
      title: 'Student Information',
      hue: 'cyan',
      items: [
        { label: 'Student Directory', route: '/students/directory', icon: 'pi pi-users', requiresAuth: true, permission: 'students.read' },
        { label: 'Lifecycle & Services', route: '/students/operations', icon: 'pi pi-verified', requiresAuth: true, permission: 'students.read' },
        { label: 'Student Portal', route: '/students/portal', icon: 'pi pi-home', requiresAuth: true, permission: 'students.portal' }
      ]
    },
    {
      title: 'Faculty Management',
      hue: 'violet',
      items: [
        { label: 'Faculty Directory', route: '/faculty/directory', icon: 'pi pi-briefcase', requiresAuth: true, permission: 'faculty.read' },
        { label: 'Workload, Leaves & Reports', route: '/faculty/operations', icon: 'pi pi-chart-bar', requiresAuth: true, permission: 'faculty.read' },
        { label: 'Faculty Portal', route: '/faculty/portal', icon: 'pi pi-desktop', requiresAuth: true, permission: 'faculty.portal' }
      ]
    },
    {
      title: 'Timetable & Attendance',
      hue: 'amber',
      items: [
        { label: 'Timetable Studio', route: '/timetable-attendance/timetables', icon: 'pi pi-calendar', requiresAuth: true, permission: 'timetable.read' },
        { label: 'Attendance Operations', route: '/timetable-attendance/attendance', icon: 'pi pi-check-square', requiresAuth: true, permission: 'attendance.read' },
        { label: 'Attendance Analytics', route: '/timetable-attendance/analytics', icon: 'pi pi-chart-pie', requiresAuth: true, permission: 'attendance.read' },
        { label: 'My Schedule & QR', route: '/timetable-attendance/my-schedule', icon: 'pi pi-qrcode', requiresAuth: true, permission: 'attendance.self' }
      ]
    },
    {
      title: 'Examinations & Results',
      hue: 'rose',
      items: [
        { label: 'Exam Dashboard', route: '/exams/dashboard', icon: 'pi pi-chart-line', requiresAuth: true, permission: 'exams.read' },
        { label: 'Exam Setup & Halls', route: '/exams/setup', icon: 'pi pi-cog', requiresAuth: true, permission: 'exams.read' },
        { label: 'Marks & Publishing', route: '/exams/marks-results', icon: 'pi pi-verified', requiresAuth: true, permission: 'exams.read' },
        { label: 'Grade Cards & Transcript', route: '/exams/grade-cards', icon: 'pi pi-file-pdf', requiresAuth: true, permission: 'exams.self' }
      ]
    },
    {
      title: 'Finance & Accounts',
      hue: 'emerald',
      items: [
        { label: 'Finance Dashboard', route: '/finance/dashboard', icon: 'pi pi-chart-bar', requiresAuth: true, permission: 'finance.read' },
        { label: 'Fee Setup & Taxes', route: '/finance/configuration', icon: 'pi pi-sliders-h', requiresAuth: true, permission: 'finance.read' },
        { label: 'Invoices & Payments', route: '/finance/operations', icon: 'pi pi-credit-card', requiresAuth: true, anyPermissions: ['finance.read', 'finance.self'] },
        { label: 'Ledger & Exports', route: '/finance/ledger', icon: 'pi pi-book', requiresAuth: true, permission: 'finance.read' }
      ]
    },
    {
      title: 'Learning (LMS)',
      hue: 'violet',
      items: [
        { label: 'Course Catalog', route: '/lms/catalog', icon: 'pi pi-graduation-cap', requiresAuth: true, anyPermissions: ['lms.read', 'lms.learn'] },
        { label: 'Instructor Studio', route: '/lms/authoring', icon: 'pi pi-pencil', requiresAuth: true, permission: 'lms.manage' },
        { label: 'Learning Analytics', route: '/lms/analytics', icon: 'pi pi-chart-line', requiresAuth: true, permission: 'lms.read' }
      ]
    },
    {
      title: 'Campus Operations',
      hue: 'amber',
      items: [
        { label: 'Library', route: '/campus/library', icon: 'pi pi-book', requiresAuth: true, anyPermissions: ['campus.library.read', 'campus.self'], feature: SAAS_FEATURES.LIBRARY_MANAGEMENT },
        { label: 'Hostel', route: '/campus/hostel', icon: 'pi pi-home', requiresAuth: true, anyPermissions: ['campus.hostel.read', 'campus.self'], feature: SAAS_FEATURES.HOSTEL_MANAGEMENT },
        { label: 'Transport', route: '/campus/transport', icon: 'pi pi-car', requiresAuth: true, anyPermissions: ['campus.transport.read', 'campus.self'], feature: SAAS_FEATURES.TRANSPORT_MANAGEMENT }
      ]
    },
    {
      title: 'HR & Placement',
      hue: 'indigo',
      items: [
        { label: 'HR & Workforce', route: '/hr/employees', icon: 'pi pi-briefcase', requiresAuth: true, anyPermissions: ['hr.read', 'hr.self'] },
        { label: 'Payroll & Statutory', route: '/hr/payroll', icon: 'pi pi-wallet', requiresAuth: true, anyPermissions: ['hr.read', 'hr.self'] },
        { label: 'Placement Cell', route: '/placement/hub', icon: 'pi pi-building', requiresAuth: true, anyPermissions: ['placement.read', 'placement.self'], feature: SAAS_FEATURES.PLACEMENT_PORTAL }
      ]
    },
    {
      title: 'Parent & Student Services',
      hue: 'emerald',
      items: [
        {
          label: 'Parent Portal',
          route: '/services/parent-portal',
          icon: 'pi pi-users',
          requiresAuth: true,
          anyPermissions: ['parent.portal', 'parent.manage'],
          feature: SAAS_FEATURES.PARENT_PORTAL
        },
        {
          label: 'Student Services',
          route: '/services/student-services',
          icon: 'pi pi-file-check',
          requiresAuth: true,
          anyPermissions: ['services.self', 'services.read']
        },
        {
          label: 'QR Certificate Verify',
          route: '/verify-certificate',
          icon: 'pi pi-qrcode'
        }
      ]
    },
    {
      title: 'Analytics & Reporting',
      hue: 'cyan',
      items: [
        {
          label: 'Reporting & Analytics',
          route: '/reporting/analytics',
          icon: 'pi pi-chart-bar',
          requiresAuth: true,
          permission: 'reporting.read',
          feature: SAAS_FEATURES.ADVANCED_ANALYTICS
        }
      ]
    },
    {
      title: 'Website & CMS',
      hue: 'cyan',
      items: [
        {
          label: 'Website CMS Studio',
          route: '/website/cms',
          icon: 'pi pi-sliders-h',
          requiresAuth: true,
          permission: 'website.read'
        },
        {
          label: 'Public College Websites',
          route: '/site',
          icon: 'pi pi-globe'
        }
      ]
    },
    {
      title: 'Notifications & Automation',
      hue: 'amber',
      items: [
        {
          label: 'Notification Center',
          route: '/notifications/center',
          icon: 'pi pi-bell',
          requiresAuth: true,
          anyPermissions: ['notifications.self', 'notifications.read']
        }
      ]
    },
    {
      title: 'Identity & Access',
      hue: 'rose',
      items: [
        { label: 'Users & Audits', route: '/iam/users', icon: 'pi pi-users', requiresAuth: true, permission: 'users.read' },
        { label: 'Role Management', route: '/iam/roles', icon: 'pi pi-id-card', requiresAuth: true, permission: 'roles.read' },
        { label: 'Permission Matrix', route: '/iam/permissions', icon: 'pi pi-table', requiresAuth: true, permission: 'roles.read' }
      ]
    },
    {
      title: 'Account & Workspace',
      hue: 'indigo',
      items: [
        { label: 'User Profile', route: '/profile', icon: 'pi pi-user', requiresAuth: true },
        { label: 'Security & MFA', route: '/settings/security', icon: 'pi pi-shield', requiresAuth: true },
        { label: 'Appearance', route: '/settings/appearance', icon: 'pi pi-sliders-h' }
      ]
    }
  ];

  protected readonly visibleNavGroups = computed(() =>
    this.navGroups
      .map((group) => ({
        title: group.title,
        hue: group.hue,
        items: group.items.filter((item) => {
          if (item.requiresAuth && !this.auth.isAuthenticated()) {
            return false;
          }
          if (item.platformAdminOnly && !this.auth.isPlatformAdmin()) {
            return false;
          }
          if (item.permission && !this.auth.hasPermission(item.permission)) {
            return false;
          }
          if (item.anyPermissions && !item.anyPermissions.some((p) => this.auth.hasPermission(p))) {
            return false;
          }
          if (item.feature && !this.entitlements.hasFeature(item.feature)) {
            return false;
          }
          if (item.anyFeatures && !this.entitlements.hasAnyFeature(item.anyFeatures)) {
            return false;
          }
          return true;
        })
      }))
      .filter((group) => group.items.length > 0)
  );

  protected readonly userInitials = computed(() => {
    const user = this.auth.user();
    if (!user) return 'CE';
    return `${user.firstName.charAt(0)}${user.lastName.charAt(0)}`.toUpperCase();
  });

  protected readonly userDisplayLabel = computed(() => {
    const user = this.auth.user();
    return user ? user.displayName : 'Sign In';
  });

  protected readonly apiStatusText = computed(() => {
    switch (this.apiHealthState()) {
      case 'connected':
        return 'API Connected';
      case 'degraded':
        return 'API Degraded';
      case 'offline':
        return 'API Offline';
      default:
        return 'Checking API';
    }
  });

  protected readonly apiPillClasses = computed(() => {
    switch (this.apiHealthState()) {
      case 'connected':
        return 'bg-[var(--status-success-bg)] text-[var(--status-success-text)] border-[var(--status-success-border)]';
      case 'degraded':
        return 'bg-[var(--status-warning-bg)] text-[var(--status-warning-text)] border-[var(--status-warning-border)]';
      case 'offline':
        return 'bg-[var(--status-danger-bg)] text-[var(--status-danger-text)] border-[var(--status-danger-border)]';
      default:
        return 'bg-[var(--surface-muted)] text-[var(--text-secondary)] border-[var(--border-subtle)]';
    }
  });

  ngOnInit(): void {
    this.probeBackendConnectivity();
    if (this.auth.isAuthenticated() && this.auth.hasPermission('notifications.self')) {
      void this.notificationCenter.startLiveFeed();
    }
  }

  @HostListener('window:keydown.escape')
  onEscape(): void {
    if (this.bellOpen()) {
      this.bellOpen.set(false);
    }
    if (this.profileMenuOpen()) {
      this.profileMenuOpen.set(false);
    }
    if (this.mobileMenuOpen()) {
      this.mobileMenuOpen.set(false);
    }
  }

  protected toggleProfileMenu(): void {
    this.bellOpen.set(false);
    this.profileMenuOpen.update((v) => !v);
  }

  protected navigateFromProfile(url: string): void {
    this.profileMenuOpen.set(false);
    void this.router.navigateByUrl(url);
  }

  protected openApiReference(): void {
    this.profileMenuOpen.set(false);
    if (typeof window !== 'undefined') {
      window.open('/scalar/v1', '_blank', 'noopener,noreferrer');
    }
  }

  protected signOut(): void {
    this.profileMenuOpen.set(false);
    void this.auth.logout(true);
  }

  protected onSelectActiveCollege(collegeId: string): void {
    if (collegeId) {
      void this.tenantContext.selectCollege(collegeId, true);
    }
  }

  protected iconBadgeClasses(hue: NavHue): string {
    switch (hue) {
      case 'violet':
        return 'bg-[var(--tint-violet-bg)] text-[var(--tint-violet-text)] border-[var(--tint-violet-border)]';
      case 'cyan':
        return 'bg-[var(--tint-cyan-bg)] text-[var(--tint-cyan-text)] border-[var(--tint-cyan-border)]';
      case 'emerald':
        return 'bg-[var(--tint-emerald-bg)] text-[var(--tint-emerald-text)] border-[var(--tint-emerald-border)]';
      case 'amber':
        return 'bg-[var(--tint-amber-bg)] text-[var(--tint-amber-text)] border-[var(--tint-amber-border)]';
      case 'rose':
        return 'bg-[var(--tint-rose-bg)] text-[var(--tint-rose-text)] border-[var(--tint-rose-border)]';
      default:
        return 'bg-[var(--tint-indigo-bg)] text-[var(--tint-indigo-text)] border-[var(--tint-indigo-border)]';
    }
  }

  protected groupDotGradient(hue: NavHue): string {
    switch (hue) {
      case 'violet':
        return 'var(--gradient-violet)';
      case 'cyan':
        return 'var(--gradient-cyan)';
      case 'emerald':
        return 'var(--gradient-emerald)';
      case 'amber':
        return 'var(--gradient-amber)';
      case 'rose':
        return 'var(--gradient-rose)';
      default:
        return 'var(--gradient-indigo)';
    }
  }

  protected toggleBellMenu(): void {
    this.profileMenuOpen.set(false);
    const next = !this.bellOpen();
    this.bellOpen.set(next);
    if (next) {
      void this.notificationCenter.refresh();
    }
  }

  protected async markAllNotificationsRead(): Promise<void> {
    await this.notificationCenter.markAllAsRead();
  }

  protected async openNotificationItem(messageId: string, actionUrl: string | null): Promise<void> {
    this.bellOpen.set(false);
    try {
      await this.notificationCenter.markAsRead(messageId);
    } catch {
      // ignore if already read
    }
    if (actionUrl) {
      void this.router.navigateByUrl(actionUrl);
    } else {
      void this.router.navigateByUrl('/notifications/center');
    }
  }

  protected toggleSidebarCollapse(): void {
    this.sidebarCollapsed.update((collapsed) => !collapsed);
  }

  private probeBackendConnectivity(): void {
    this.systemApi.getStatus(true).subscribe({
      next: (status) => {
        this.apiHealthState.set(status.overallStatus === 'Healthy' ? 'connected' : 'degraded');
      },
      error: () => {
        this.apiHealthState.set('offline');
      }
    });
  }
}
