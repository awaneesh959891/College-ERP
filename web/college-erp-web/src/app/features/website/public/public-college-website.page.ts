import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  OnDestroy,
  OnInit,
  computed,
  inject,
  signal
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { parseApiError } from '@core/http/problem-details.util';
import { NotificationService } from '@core/services/notification.service';
import { ThemeService } from '@core/services/theme.service';
import { WebsiteApiService } from '@core/website/website-api.service';
import {
  WEBSITE_SYSTEM_ALBUMS,
  isSystemPortalAlbum,
  parsePortalMeta
} from '@core/website/website-portal-meta.util';
import {
  PublicAnnouncementDto,
  PublicCollegeWebsiteDto,
  WebsiteContentItemDto,
  WebsiteMediaItemDto,
  WebsiteNavigationItemDto,
  WebsitePageDto
} from '@core/website/website.models';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { InrCurrencyPipe } from '@shared/pipes/inr-currency.pipe';

interface HeaderMenuNode {
  key: string;
  label: string;
  isDropdown: boolean;
  item?: WebsiteNavigationItemDto;
  children: WebsiteNavigationItemDto[];
}

interface HeroSlideView {
  id: string;
  title: string;
  subtitle: string;
  badge: string;
  imageUrl: string | null;
}

interface SocialBadgeItem {
  key: string;
  label: string;
  icon: string;
  color: string;
  url: string;
}

@Component({
  selector: 'app-public-college-website-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    TextareaModule,
    ToastModule,
    EmptyStateComponent,
    ErrorStateComponent,
    InrCurrencyPipe
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:keydown.escape)': 'closeMenus()',
    '(document:click)': 'onDocumentClick($event)'
  },
  styles: `
    .portal-shell {
      --site-navy: #002147;
      --site-crimson: #b50000;
      --site-gold: #eab308;
    }

    .floating-social-pill {
      transition: transform 220ms cubic-bezier(0.22, 1, 0.36, 1), width 220ms cubic-bezier(0.22, 1, 0.36, 1);
    }

    .floating-social-pill .social-label {
      max-width: 0;
      opacity: 0;
      overflow: hidden;
      white-space: nowrap;
      transition: max-width 220ms ease, opacity 180ms ease, margin-left 220ms ease;
    }

    .floating-social-pill:hover .social-label,
    .floating-social-pill:focus-visible .social-label {
      max-width: 7.5rem;
      opacity: 1;
      margin-left: 0.5rem;
    }

    .dept-card {
      transition: transform 200ms ease, box-shadow 200ms ease;
    }

    .dept-card:hover {
      transform: translateY(-3px);
    }

    @media (prefers-reduced-motion: reduce) {
      .floating-social-pill,
      .floating-social-pill .social-label,
      .dept-card,
      .hero-slide-media {
        transition: none !important;
        transform: none !important;
      }
    }
  `,
  template: `
    <p-toast position="top-right" />
    @if (loading()) {
      <div class="min-h-screen bg-[var(--surface-ground)] p-6 sm:p-10">
        <div class="max-w-7xl mx-auto space-y-6">
          <div class="h-12 rounded-xl bg-[var(--surface-card)] border border-[var(--border-subtle)] animate-pulse"></div>
          <div class="h-24 rounded-2xl bg-[var(--surface-card)] border border-[var(--border-subtle)] animate-pulse"></div>
          <div class="h-96 rounded-3xl bg-[var(--surface-card)] border border-[var(--border-subtle)] animate-pulse"></div>
          <div class="grid grid-cols-1 md:grid-cols-3 gap-6">
            @for (i of [1, 2, 3]; track i) {
              <div class="h-44 rounded-2xl bg-[var(--surface-card)] border border-[var(--border-subtle)] animate-pulse"></div>
            }
          </div>
        </div>
      </div>
    } @else if (error(); as err) {
      <div class="min-h-screen bg-[var(--surface-ground)] flex items-center justify-center p-6">
        <div class="max-w-xl w-full space-y-4">
          <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.traceId" (retry)="loadWebsite()" />
          <div class="text-center">
            <a routerLink="/site" class="no-underline">
              <p-button label="Back to College Directory" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" size="small" />
            </a>
          </div>
        </div>
      </div>
    } @else if (site(); as data) {
      <div
        class="portal-shell min-h-screen bg-[var(--surface-ground)] text-[var(--text-primary)] relative overflow-x-hidden"
        [style.--site-primary]="data.config.primaryColor || '#002147'"
        [style.--site-secondary]="data.config.secondaryColor || '#b50000'"
        [style.--site-accent]="data.config.accentColor || '#eab308'"
      >
        <!-- 1. TOP INSTITUTIONAL UTILITY BAR -->
        <div
          class="text-white text-[11px] sm:text-xs border-b border-white/15"
          [style.background]="data.config.primaryColor || '#002147'"
        >
          <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-2 flex flex-wrap items-center justify-between gap-2">
            <div class="flex flex-wrap items-center gap-x-4 gap-y-1 text-white/90">
              @if (data.college.phoneNumber) {
                <a [href]="'tel:' + data.college.phoneNumber" class="inline-flex items-center gap-1.5 text-white/95 hover:text-amber-300 no-underline">
                  <i class="pi pi-phone text-[11px] text-amber-300"></i>
                  <span>{{ data.college.phoneNumber }}</span>
                </a>
              }
              @if (data.college.email) {
                <a [href]="'mailto:' + data.college.email" class="inline-flex items-center gap-1.5 text-white/95 hover:text-amber-300 no-underline">
                  <i class="pi pi-envelope text-[11px] text-amber-300"></i>
                  <span>{{ data.college.email }}</span>
                </a>
              }
              <span class="hidden sm:inline-flex items-center gap-1.5 px-2 py-0.5 rounded bg-white/10 text-white/90 font-medium">
                <i class="pi pi-calendar text-[10px]"></i>
                Academic Session {{ data.college.currentAcademicYear }}
              </span>
            </div>

            <div class="flex flex-wrap items-center gap-2 sm:gap-3">
              <a routerLink="/admissions/track" class="text-white/90 hover:text-amber-300 no-underline font-medium">
                Track Application
              </a>
              <span class="text-white/30 hidden sm:inline">|</span>
              <a routerLink="/verify-hall-ticket" class="hidden sm:inline text-white/90 hover:text-amber-300 no-underline font-medium">
                Verify Hall Ticket
              </a>
              <span class="text-white/30 hidden md:inline">|</span>
              <a routerLink="/verify-certificate" class="hidden md:inline text-white/90 hover:text-amber-300 no-underline font-medium">
                Verify Certificate
              </a>
              @if (portalMeta().feedbackPortalUrl) {
                <span class="text-white/30 hidden md:inline">|</span>
                <a
                  [href]="portalMeta().feedbackPortalUrl"
                  target="_blank"
                  rel="noopener noreferrer"
                  class="text-amber-300 hover:text-amber-200 no-underline font-semibold"
                >
                  {{ portalMeta().feedbackPortalLabel || 'Feedback Portal' }}
                </a>
              }
              <a
                routerLink="/auth/login"
                class="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-md font-semibold text-white no-underline shadow-xs transition hover:brightness-110"
                [style.background]="data.config.secondaryColor || '#b50000'"
              >
                <i class="pi pi-sign-in text-[10px]"></i>
                <span>ERP Login</span>
              </a>
              <button
                type="button"
                (click)="themeService.toggleDarkMode()"
                class="w-7 h-7 rounded-md bg-white/10 hover:bg-white/20 text-white flex items-center justify-center border-0 cursor-pointer transition"
                [attr.aria-label]="themeService.isDark() ? 'Switch to light theme' : 'Switch to dark theme'"
              >
                <i [class]="themeService.isDark() ? 'pi pi-sun text-amber-300 text-xs' : 'pi pi-moon text-xs'"></i>
              </button>
            </div>
          </div>
        </div>

        <!-- 2. INSTITUTIONAL MASTHEAD HEADER -->
        <div class="bg-[var(--surface-card)] border-b border-[var(--border-subtle)]">
          <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-3.5 flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4">
            <!-- Left: Crest Logo + Institution Name & Affiliations -->
            <a [routerLink]="['/site', data.college.slug]" class="flex items-center gap-3.5 no-underline text-inherit min-w-0">
              <div
                class="w-14 h-14 sm:w-16 sm:h-16 rounded-2xl flex items-center justify-center text-white font-bold text-lg shrink-0 overflow-hidden border border-[var(--border-subtle)] shadow-sm"
                [style.background]="'linear-gradient(135deg, ' + (data.config.primaryColor || '#002147') + ', ' + (data.config.secondaryColor || '#b50000') + ')'"
              >
                @if (data.college.hasLogo) {
                  <img [src]="api.getPublicLogoUrl(data.college.slug)" [alt]="data.college.name + ' crest'" class="w-full h-full object-contain bg-white p-1" />
                } @else {
                  <span>{{ (data.college.shortName || data.college.name).slice(0, 2).toUpperCase() }}</span>
                }
              </div>
              <div class="min-w-0 space-y-1">
                <div class="text-lg sm:text-xl font-extrabold tracking-tight leading-tight text-[var(--text-primary)] truncate">
                  {{ data.config.siteTitle }}
                </div>
                <div class="text-xs text-[var(--text-secondary)] truncate">{{ data.config.tagline }}</div>
                <div class="flex flex-wrap items-center gap-1.5 pt-0.5">
                  @if (data.college.accreditationGrade) {
                    <span
                      class="px-2 py-0.5 rounded text-[10px] font-bold text-white uppercase tracking-wide"
                      [style.background]="data.config.primaryColor || '#002147'"
                    >
                      {{ data.college.accreditationGrade }}
                    </span>
                  }
                  @if (data.college.affiliationNumber) {
                    <span class="px-2 py-0.5 rounded bg-[var(--surface-subtle)] border border-[var(--border-subtle)] text-[10px] font-semibold text-[var(--text-secondary)]">
                      Affiliated: {{ data.college.affiliationNumber }}
                    </span>
                  }
                  @if (data.college.establishedYear) {
                    <span class="px-2 py-0.5 rounded bg-[var(--surface-subtle)] border border-[var(--border-subtle)] text-[10px] font-medium text-[var(--text-muted)]">
                      Est. {{ data.college.establishedYear }}
                    </span>
                  }
                  @for (badge of portalMeta().affiliationBadges; track badge) {
                    <span class="px-2 py-0.5 rounded bg-amber-500/15 border border-amber-500/30 text-[10px] font-semibold text-amber-800 dark:text-amber-300">
                      {{ badge }}
                    </span>
                  }
                </div>
              </div>
            </a>

            <!-- Right: Admissions Highlight Strip, Quick Pills & Accreditation Logos -->
            <div class="flex flex-col sm:flex-row lg:flex-col lg:items-end justify-between gap-2.5">
              @if (data.config.showAdmissionsBanner && (portalMeta().registrationAlertText || data.config.admissionsBannerText)) {
                <div class="flex flex-wrap items-center gap-2">
                  <span
                    class="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold text-white shadow-xs"
                    [style.background]="data.config.secondaryColor || '#b50000'"
                  >
                    <i class="pi pi-megaphone text-[11px]"></i>
                    <span>{{ portalMeta().registrationAlertText || data.config.admissionsBannerText }}</span>
                  </span>
                  <a [routerLink]="['/admissions/portal', data.college.slug]" class="no-underline">
                    <span
                      class="inline-flex items-center gap-1 px-3 py-1 rounded-full text-xs font-bold border transition hover:brightness-95"
                      [style.border-color]="data.config.primaryColor || '#002147'"
                      [style.color]="data.config.primaryColor || '#002147'"
                    >
                      Admission Open <i class="pi pi-arrow-right text-[10px]"></i>
                    </span>
                  </a>
                </div>
              }

              <div class="flex flex-wrap items-center gap-2">
                @for (pill of portalMeta().quickPills; track pill.label + pill.url) {
                  <button
                    type="button"
                    (click)="navigateTarget(pill.url)"
                    class="px-2.5 py-1 rounded-lg text-[11px] font-semibold border-0 cursor-pointer transition hover:brightness-110"
                    [style.background]="
                      pill.accent === 'navy'
                        ? (data.config.primaryColor || '#002147')
                        : pill.accent === 'gold'
                          ? (data.config.accentColor || '#d97706')
                          : (data.config.secondaryColor || '#b50000')
                    "
                    [style.color]="'#ffffff'"
                  >
                    {{ pill.label }}
                  </button>
                }

                @for (acc of accreditationMedia(); track acc.id) {
                  <img
                    [src]="resolveMediaSrc(data.college.slug, acc)"
                    [alt]="acc.altText || acc.title"
                    [title]="acc.title"
                    class="h-10 w-auto max-w-[4.5rem] object-contain rounded border border-[var(--border-subtle)] bg-white p-1"
                  />
                }
              </div>
            </div>
          </div>
        </div>

        <!-- 3. STICKY INSTITUTIONAL MEGA-MENU NAVBAR -->
        <header
          class="sticky top-0 z-40 shadow-md border-b-2"
          [style.background]="data.config.primaryColor || '#002147'"
          [style.border-bottom-color]="data.config.accentColor || '#eab308'"
        >
          <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-13 flex items-center justify-between gap-3">
            <!-- Desktop Mega-Menu Navigation -->
            <nav aria-label="Primary website navigation" class="hidden lg:flex items-center gap-0.5 flex-wrap">
              @for (node of headerMenuGroups(); track node.key) {
                @if (!node.isDropdown && node.item; as single) {
                  @if (single.isExternal) {
                    <a
                      [href]="single.urlOrSlug"
                      [target]="single.openInNewTab ? '_blank' : '_self'"
                      rel="noopener noreferrer"
                      class="px-3 py-2 rounded-md text-xs font-semibold text-white/95 hover:text-white hover:bg-white/15 no-underline transition whitespace-nowrap"
                    >
                      {{ node.label }}
                    </a>
                  } @else {
                    <button
                      type="button"
                      (click)="handleNavClick(single)"
                      class="px-3 py-2 rounded-md text-xs font-semibold text-white/95 hover:text-white hover:bg-white/15 bg-transparent border-0 cursor-pointer transition whitespace-nowrap"
                    >
                      {{ node.label }}
                    </button>
                  }
                } @else {
                  <div class="relative mega-menu-root">
                    <button
                      type="button"
                      (click)="$event.stopPropagation(); toggleDropdown(node.key)"
                      [attr.aria-expanded]="openDropdownGroup() === node.key"
                      class="inline-flex items-center gap-1.5 px-3 py-2 rounded-md text-xs font-semibold text-white/95 hover:text-white hover:bg-white/15 bg-transparent border-0 cursor-pointer transition whitespace-nowrap"
                      [class.bg-white/20]="openDropdownGroup() === node.key"
                    >
                      <span>{{ node.label }}</span>
                      <i class="pi pi-chevron-down text-[10px]"></i>
                    </button>

                    @if (openDropdownGroup() === node.key) {
                      <div
                        class="absolute left-0 top-full mt-1.5 min-w-[14rem] rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] text-[var(--text-primary)] shadow-xl p-1.5 z-50"
                        role="menu"
                      >
                        <div class="px-2.5 py-1 text-[10px] font-bold uppercase tracking-wider text-[var(--text-muted)] border-b border-[var(--border-subtle)] mb-1">
                          {{ node.label }}
                        </div>
                        @for (child of node.children; track child.id) {
                          @if (child.isExternal) {
                            <a
                              [href]="child.urlOrSlug"
                              [target]="child.openInNewTab ? '_blank' : '_self'"
                              rel="noopener noreferrer"
                              role="menuitem"
                              (click)="closeMenus()"
                              class="flex items-center justify-between gap-2 px-2.5 py-2 rounded-lg text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] no-underline"
                            >
                              <span>{{ child.label }}</span>
                              <i class="pi pi-external-link text-[10px] text-[var(--text-muted)]"></i>
                            </a>
                          } @else {
                            <button
                              type="button"
                              role="menuitem"
                              (click)="handleNavClick(child); closeMenus()"
                              class="w-full text-left flex items-center justify-between gap-2 px-2.5 py-2 rounded-lg text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] bg-transparent border-0 cursor-pointer"
                            >
                              <span>{{ child.label }}</span>
                              <i class="pi pi-angle-right text-[11px] text-[var(--text-muted)]"></i>
                            </button>
                          }
                        }
                      </div>
                    }
                  </div>
                }
              }
            </nav>

            <!-- Mobile Title inside bar -->
            <div class="lg:hidden text-xs font-bold text-white truncate">
              {{ data.college.shortName || data.config.siteTitle }} Menu
            </div>

            <!-- Right Actions inside Sticky Bar -->
            <div class="flex items-center gap-2 shrink-0">
              <a routerLink="/site" class="hidden sm:inline-flex items-center gap-1 px-2.5 py-1.5 rounded-md text-xs font-medium text-white/90 hover:text-white hover:bg-white/15 no-underline transition">
                <i class="pi pi-globe text-[11px]"></i>
                <span>All Campuses</span>
              </a>
              <a
                [routerLink]="['/admissions/portal', data.college.slug]"
                class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-md text-xs font-bold text-white no-underline shadow-xs transition hover:brightness-110"
                [style.background]="data.config.secondaryColor || '#b50000'"
              >
                <i class="pi pi-graduation-cap text-xs"></i>
                <span>Apply Online</span>
              </a>
              <button
                type="button"
                (click)="mobileNavOpen.set(!mobileNavOpen())"
                class="lg:hidden w-8 h-8 rounded-md bg-white/15 hover:bg-white/25 text-white flex items-center justify-center border-0 cursor-pointer"
                aria-label="Toggle navigation menu"
                [attr.aria-expanded]="mobileNavOpen()"
              >
                <i [class]="mobileNavOpen() ? 'pi pi-times text-xs' : 'pi pi-bars text-xs'"></i>
              </button>
            </div>
          </div>

          <!-- Mobile Drawer -->
          @if (mobileNavOpen()) {
            <div class="lg:hidden bg-[var(--surface-card)] text-[var(--text-primary)] border-t border-[var(--border-subtle)] px-4 py-3 space-y-2 max-h-[75vh] overflow-y-auto">
              @for (node of headerMenuGroups(); track node.key) {
                @if (!node.isDropdown && node.item; as single) {
                  @if (single.isExternal) {
                    <a
                      [href]="single.urlOrSlug"
                      [target]="single.openInNewTab ? '_blank' : '_self'"
                      rel="noopener noreferrer"
                      (click)="mobileNavOpen.set(false)"
                      class="block px-3 py-2 rounded-lg text-sm font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] no-underline"
                    >
                      {{ node.label }}
                    </a>
                  } @else {
                    <button
                      type="button"
                      (click)="handleNavClick(single); mobileNavOpen.set(false)"
                      class="w-full text-left px-3 py-2 rounded-lg text-sm font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] bg-transparent border-0 cursor-pointer"
                    >
                      {{ node.label }}
                    </button>
                  }
                } @else {
                  <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-subtle)] p-2 space-y-1">
                    <div class="px-2 py-1 text-xs font-bold uppercase tracking-wider text-[var(--text-muted)]">
                      {{ node.label }}
                    </div>
                    @for (child of node.children; track child.id) {
                      @if (child.isExternal) {
                        <a
                          [href]="child.urlOrSlug"
                          [target]="child.openInNewTab ? '_blank' : '_self'"
                          rel="noopener noreferrer"
                          (click)="mobileNavOpen.set(false)"
                          class="block px-2.5 py-1.5 rounded-lg text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] no-underline"
                        >
                          {{ child.label }}
                        </a>
                      } @else {
                        <button
                          type="button"
                          (click)="handleNavClick(child); mobileNavOpen.set(false)"
                          class="w-full text-left px-2.5 py-1.5 rounded-lg text-xs font-medium text-[var(--text-primary)] hover:bg-[var(--surface-hover)] bg-transparent border-0 cursor-pointer"
                        >
                          {{ child.label }}
                        </button>
                      }
                    }
                  </div>
                }
              }
            </div>
          }
        </header>

        <!-- 4. FLOATING LEFT SOCIAL MEDIA BAR -->
        @if (activeSocialLinks().length > 0) {
          <aside aria-label="College social links" class="hidden md:flex fixed left-0 top-1/2 -translate-y-1/2 z-30 flex-col gap-1">
            @for (soc of activeSocialLinks(); track soc.key) {
              <a
                [href]="soc.url"
                target="_blank"
                rel="noopener noreferrer"
                [attr.aria-label]="soc.label"
                class="floating-social-pill inline-flex items-center px-3 py-2.5 text-white text-xs font-semibold no-underline rounded-r-lg shadow-md"
                [style.background]="soc.color"
              >
                <i [class]="soc.icon + ' text-sm'"></i>
                <span class="social-label">{{ soc.label }}</span>
              </a>
            }
          </aside>
        }

        <!-- SUBPAGE VIEW OR FULL HOME PORTAL -->
        @if (activeSubpage(); as pg) {
          <main class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 page-enter">
            <section class="rounded-3xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 sm:p-10 space-y-6 shadow-sm">
              <div class="flex flex-wrap items-center justify-between gap-3">
                <a [routerLink]="['/site', data.college.slug]" class="no-underline">
                  <p-button label="Back to College Home" icon="pi pi-arrow-left" size="small" severity="secondary" [outlined]="true" />
                </a>
                @if (pg.publishedAtUtc) {
                  <span class="text-xs text-[var(--text-muted)]">Updated {{ pg.publishedAtUtc | date: 'mediumDate' }}</span>
                }
              </div>
              @if (pg.heroImageUrl) {
                <img [src]="pg.heroImageUrl" [alt]="pg.title" class="w-full max-h-96 object-cover rounded-2xl border border-[var(--border-subtle)]" />
              }
              <div class="space-y-3">
                <h1 class="text-2xl sm:text-4xl font-bold tracking-tight m-0">{{ pg.title }}</h1>
                <p class="text-base text-[var(--text-secondary)] m-0">{{ pg.summary }}</p>
              </div>
              <div class="pt-4 border-t border-[var(--border-subtle)] whitespace-pre-line text-sm sm:text-base leading-relaxed text-[var(--text-primary)]">
                {{ pg.bodyMarkdown }}
              </div>
            </section>
          </main>
        } @else {
          <!-- 5. FULL-WIDTH HERO BANNER CAROUSEL -->
          <section
            id="top"
            class="relative overflow-hidden text-white"
            (mouseenter)="sliderPaused.set(true)"
            (mouseleave)="sliderPaused.set(false)"
            [style.background]="'linear-gradient(125deg, ' + (data.config.primaryColor || '#002147') + ' 0%, #102a4d 55%, ' + (data.config.secondaryColor || '#b50000') + ' 100%)'"
          >
            @if (currentHeroSlide(); as slide) {
              @if (slide.imageUrl) {
                <img
                  [src]="slide.imageUrl"
                  [alt]="slide.title"
                  class="hero-slide-media absolute inset-0 w-full h-full object-cover opacity-55 transition-opacity duration-500"
                />
              }
              <div class="absolute inset-0 bg-gradient-to-r from-[#001733]/90 via-[#002147]/70 to-[#002147]/40"></div>

              <div class="relative max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-14 sm:py-20 lg:py-24">
                <div class="max-w-3xl space-y-5">
                  <div class="inline-flex items-center gap-2 px-3.5 py-1 rounded-full text-xs font-semibold bg-white/15 backdrop-blur-sm border border-white/25">
                    <span class="w-2 h-2 rounded-full" [style.background]="data.config.accentColor || '#eab308'"></span>
                    <span>{{ slide.badge }}</span>
                    @if (data.college.accreditationGrade) {
                      <span class="text-amber-300 font-bold">&bull; {{ data.college.accreditationGrade }}</span>
                    }
                  </div>

                  <h1 class="text-3xl sm:text-5xl font-extrabold tracking-tight leading-tight m-0 text-white">
                    {{ slide.title }}
                  </h1>
                  <p class="text-base sm:text-lg text-white/90 leading-relaxed m-0 max-w-2xl">
                    {{ slide.subtitle }}
                  </p>

                  <div class="flex flex-wrap items-center gap-3 pt-2">
                    <button
                      type="button"
                      (click)="navigateTarget(data.config.heroCtaUrl || ('/admissions/portal/' + data.college.slug))"
                      class="inline-flex items-center gap-2 px-5 py-3 rounded-xl text-sm font-bold text-white border-0 cursor-pointer shadow-lg transition hover:brightness-110"
                      [style.background]="data.config.secondaryColor || '#b50000'"
                    >
                      <i class="pi pi-send text-xs"></i>
                      <span>{{ data.config.heroCtaText || 'Apply for Admission' }}</span>
                    </button>
                    <button
                      type="button"
                      (click)="navigateTarget(data.config.secondaryCtaUrl || '#courses')"
                      class="inline-flex items-center gap-2 px-5 py-3 rounded-xl text-sm font-semibold text-white bg-white/15 hover:bg-white/25 border border-white/30 cursor-pointer transition"
                    >
                      <i class="pi pi-compass text-xs"></i>
                      <span>{{ data.config.secondaryCtaText || 'Explore Courses' }}</span>
                    </button>
                    <a
                      routerLink="/admissions/track"
                      class="inline-flex items-center gap-2 px-4 py-3 rounded-xl text-xs font-semibold text-amber-200 hover:text-amber-100 bg-black/25 border border-white/20 no-underline transition"
                    >
                      <i class="pi pi-search text-xs"></i>
                      <span>Track Application</span>
                    </a>
                  </div>
                </div>

                @if (heroSlides().length > 1) {
                  <div class="mt-8 flex items-center justify-between gap-4">
                    <div class="flex items-center gap-2">
                      @for (s of heroSlides(); track s.id; let idx = $index) {
                        <button
                          type="button"
                          (click)="goToSlide(idx)"
                          [attr.aria-label]="'Show hero slide ' + (idx + 1)"
                          class="h-2.5 rounded-full border-0 cursor-pointer transition-all"
                          [class]="heroSlideIndex() === idx ? 'w-8 bg-amber-400' : 'w-2.5 bg-white/45 hover:bg-white/75'"
                        ></button>
                      }
                    </div>
                    <div class="flex items-center gap-2">
                      <button
                        type="button"
                        (click)="prevSlide()"
                        aria-label="Previous hero slide"
                        class="w-9 h-9 rounded-full bg-white/15 hover:bg-white/30 text-white border border-white/25 flex items-center justify-center cursor-pointer"
                      >
                        <i class="pi pi-chevron-left text-xs"></i>
                      </button>
                      <button
                        type="button"
                        (click)="nextSlide()"
                        aria-label="Next hero slide"
                        class="w-9 h-9 rounded-full bg-white/15 hover:bg-white/30 text-white border border-white/25 flex items-center justify-center cursor-pointer"
                      >
                        <i class="pi pi-chevron-right text-xs"></i>
                      </button>
                    </div>
                  </div>
                }
              </div>
            }
          </section>

          <!-- INSTITUTIONAL STATS STRIP -->
          <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 -mt-7 relative z-10">
            <div class="grid grid-cols-2 lg:grid-cols-4 gap-3 sm:gap-4">
              <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 shadow-md flex items-center gap-3.5">
                <div class="w-11 h-11 rounded-xl flex items-center justify-center text-white shrink-0" [style.background]="data.config.primaryColor || '#002147'">
                  <i class="pi pi-building text-base"></i>
                </div>
                <div>
                  <div class="text-2xl font-extrabold" [style.color]="data.config.primaryColor || '#002147'">{{ data.departments.length }}</div>
                  <div class="text-xs text-[var(--text-muted)]">Academic Departments</div>
                </div>
              </div>
              <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 shadow-md flex items-center gap-3.5">
                <div class="w-11 h-11 rounded-xl flex items-center justify-center text-white shrink-0" [style.background]="data.config.secondaryColor || '#b50000'">
                  <i class="pi pi-book text-base"></i>
                </div>
                <div>
                  <div class="text-2xl font-extrabold" [style.color]="data.config.secondaryColor || '#b50000'">{{ data.courses.length }}</div>
                  <div class="text-xs text-[var(--text-muted)]">Accredited Courses</div>
                </div>
              </div>
              <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 shadow-md flex items-center gap-3.5">
                <div class="w-11 h-11 rounded-xl flex items-center justify-center text-white shrink-0" [style.background]="data.config.accentColor || '#d97706'">
                  <i class="pi pi-users text-base"></i>
                </div>
                <div>
                  <div class="text-2xl font-extrabold">{{ data.faculty.length }}</div>
                  <div class="text-xs text-[var(--text-muted)]">Faculty Mentors</div>
                </div>
              </div>
              <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 shadow-md flex items-center gap-3.5">
                <div class="w-11 h-11 rounded-xl flex items-center justify-center text-white shrink-0 bg-emerald-600">
                  <i class="pi pi-briefcase text-base"></i>
                </div>
                <div>
                  <div class="text-2xl font-extrabold text-emerald-600 dark:text-emerald-400">{{ data.placementHighlights.approvedCompaniesCount }}</div>
                  <div class="text-xs text-[var(--text-muted)]">Hiring Partners</div>
                </div>
              </div>
            </div>
          </div>

          <main class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-10 space-y-16 page-enter">
            <!-- 6. LIVE NOTICE BOARD + NEWS, EVENTS & CAMPUS POSTS -->
            <section id="news" class="scroll-mt-20 grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
              <!-- Notice Board Column -->
              <div id="notices" class="lg:col-span-4 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] overflow-hidden shadow-sm">
                <div
                  class="px-5 py-3.5 text-white flex items-center justify-between border-b-4"
                  [style.background]="data.config.primaryColor || '#002147'"
                  [style.border-bottom-color]="data.config.accentColor || '#eab308'"
                >
                  <div class="flex items-center gap-2 font-bold text-sm">
                    <i class="pi pi-bell text-amber-300"></i>
                    <span>Official Notice Board</span>
                  </div>
                  <span class="text-[11px] px-2 py-0.5 rounded bg-white/15 font-semibold">{{ data.announcements.length }}</span>
                </div>

                @if (data.announcements.length === 0) {
                  <div class="p-6 text-center text-xs text-[var(--text-muted)]">
                    No active circulars or notices published yet.
                  </div>
                } @else {
                  <div class="divide-y divide-[var(--border-subtle)] max-h-[29rem] overflow-y-auto">
                    @for (ann of data.announcements; track ann.id) {
                      <button
                        type="button"
                        (click)="selectedNotice.set(ann)"
                        class="w-full text-left p-4 hover:bg-[var(--surface-hover)] bg-transparent border-0 cursor-pointer transition flex gap-3 items-start"
                      >
                        <div
                          class="w-12 shrink-0 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-subtle)] py-1.5 text-center"
                        >
                          <div class="text-xs font-extrabold" [style.color]="data.config.secondaryColor || '#b50000'">
                            {{ ann.publishedAtUtc ? (ann.publishedAtUtc | date: 'dd') : 'NEW' }}
                          </div>
                          <div class="text-[10px] uppercase text-[var(--text-muted)] font-semibold">
                            {{ ann.publishedAtUtc ? (ann.publishedAtUtc | date: 'MMM') : 'Notice' }}
                          </div>
                        </div>
                        <div class="min-w-0 flex-1 space-y-1">
                          <div class="flex items-center gap-1.5 flex-wrap">
                            @if (ann.isPinned) {
                              <span class="px-1.5 py-0.5 rounded text-[9px] font-bold uppercase text-white" [style.background]="data.config.secondaryColor || '#b50000'">
                                Pinned
                              </span>
                            }
                            @if (isRecentDate(ann.publishedAtUtc)) {
                              <span class="px-1.5 py-0.5 rounded text-[9px] font-bold uppercase bg-amber-500/20 text-amber-800 dark:text-amber-300">
                                New
                              </span>
                            }
                            <span class="text-[10px] font-semibold text-[var(--text-muted)]">{{ ann.category }}</span>
                          </div>
                          <div class="text-xs font-bold text-[var(--text-primary)] line-clamp-2">{{ ann.title }}</div>
                          <div class="text-[11px] text-[var(--text-secondary)] line-clamp-2">{{ ann.summary }}</div>
                        </div>
                      </button>
                    }
                  </div>
                }
              </div>

              <!-- News, Events & Campus Posts Column -->
              <div class="lg:col-span-8 space-y-4">
                <div class="flex flex-wrap items-end justify-between gap-3">
                  <div>
                    <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.secondaryColor || '#b50000'">
                      Campus Pulse & Posts
                    </div>
                    <h2 class="text-2xl font-extrabold m-0 mt-0.5">Latest News, Events & Highlights</h2>
                  </div>
                  <div class="flex flex-wrap items-center gap-1.5" role="tablist" aria-label="Filter campus posts">
                    @for (f of postFilters; track f.value) {
                      <button
                        type="button"
                        role="tab"
                        [attr.aria-selected]="selectedPostFilter() === f.value"
                        (click)="selectedPostFilter.set(f.value)"
                        class="px-3 py-1.5 rounded-lg text-xs font-semibold border cursor-pointer transition"
                        [style.background]="selectedPostFilter() === f.value ? (data.config.primaryColor || '#002147') : ''"
                        [style.border-color]="selectedPostFilter() === f.value ? (data.config.primaryColor || '#002147') : ''"
                        [class]="selectedPostFilter() === f.value ? 'text-white' : 'border-[var(--border-subtle)] bg-[var(--surface-card)] text-[var(--text-secondary)]'"
                      >
                        {{ f.label }}
                      </button>
                    }
                  </div>
                </div>

                @if (filteredPosts().length === 0) {
                  <app-empty-state title="No published stories or events" description="News articles, campus events, and featured posts published via Website CMS appear here." />
                } @else {
                  <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                    @for (post of filteredPosts(); track post.id) {
                      <article class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] overflow-hidden shadow-xs flex flex-col justify-between">
                        @if (post.coverImageUrl) {
                          <div class="relative h-44 bg-[var(--surface-subtle)] overflow-hidden">
                            <img [src]="post.coverImageUrl" [alt]="post.title" class="w-full h-full object-cover" />
                            <span
                              class="absolute top-3 left-3 px-2.5 py-0.5 rounded-full text-[10px] font-bold text-white shadow-xs"
                              [style.background]="post.contentType === 'Event' ? (data.config.secondaryColor || '#b50000') : (data.config.primaryColor || '#002147')"
                            >
                              {{ post.contentType }}
                            </span>
                          </div>
                        }
                        <div class="p-5 flex-1 flex flex-col justify-between gap-3">
                          <div class="space-y-2">
                            <div class="flex items-center justify-between gap-2 text-[11px] text-[var(--text-muted)]">
                              <span class="font-semibold" [style.color]="data.config.primaryColor || '#002147'">
                                {{ post.categoryTag || post.contentType }}
                              </span>
                              <span>
                                {{ (post.eventStartUtc || post.publishedAtUtc) | date: 'mediumDate' }}
                              </span>
                            </div>
                            <h3 class="text-base font-bold m-0 leading-snug">{{ post.title }}</h3>
                            <p class="text-xs text-[var(--text-secondary)] m-0 line-clamp-3">{{ post.summary }}</p>
                            @if (post.eventLocation) {
                              <div class="text-[11px] text-[var(--text-muted)] flex items-center gap-1 pt-1">
                                <i class="pi pi-map-marker text-[10px]"></i>
                                <span>{{ post.eventLocation }}</span>
                              </div>
                            }
                          </div>
                          <div class="pt-2 border-t border-[var(--border-subtle)] flex items-center justify-between">
                            @if (post.isFeatured) {
                              <span class="text-[10px] font-bold uppercase text-amber-600 dark:text-amber-400">
                                <i class="pi pi-star-fill text-[9px] mr-1"></i>Featured
                              </span>
                            } @else {
                              <span></span>
                            }
                            <button
                              type="button"
                              (click)="selectedArticle.set(post)"
                              class="inline-flex items-center gap-1 text-xs font-bold bg-transparent border-0 p-0 cursor-pointer"
                              [style.color]="data.config.secondaryColor || '#b50000'"
                            >
                              <span>Read More</span>
                              <i class="pi pi-arrow-right text-[10px]"></i>
                            </button>
                          </div>
                        </div>
                      </article>
                    }
                  </div>
                }
              </div>
            </section>

            <!-- 7. INSTITUTIONAL DEPARTMENTS SHOWCASE GRID -->
            <section id="departments" class="space-y-6 scroll-mt-20">
              <div class="flex flex-wrap items-end justify-between gap-3">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.secondaryColor || '#b50000'">
                    Schools & Faculties
                  </div>
                  <h2 class="text-2xl sm:text-3xl font-extrabold m-0 mt-0.5">Departments & Academic Units</h2>
                </div>
                <span class="text-xs text-[var(--text-muted)]">Synced live from College Administration</span>
              </div>

              @if (data.departments.length === 0) {
                <app-empty-state title="Departments not listed yet" description="Active academic departments configured in ERP Administration appear here automatically." />
              } @else {
                <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
                  @for (dept of data.departments; track dept.id) {
                    <div
                      class="dept-card rounded-2xl border-2 bg-[var(--surface-card)] overflow-hidden flex flex-col justify-between shadow-xs"
                      [style.border-color]="data.config.secondaryColor || '#b50000'"
                    >
                      <div class="p-5 space-y-3">
                        <div class="flex items-start justify-between gap-3">
                          <div>
                            <span
                              class="inline-block px-2 py-0.5 rounded text-[10px] font-bold uppercase text-white"
                              [style.background]="data.config.primaryColor || '#002147'"
                            >
                              {{ dept.code }}
                            </span>
                            <h3 class="text-base font-extrabold m-0 mt-2">{{ dept.name }}</h3>
                          </div>
                          <div
                            class="w-10 h-10 rounded-xl flex items-center justify-center shrink-0 bg-[var(--surface-subtle)] border border-[var(--border-subtle)]"
                            [style.color]="data.config.secondaryColor || '#b50000'"
                          >
                            <i class="pi pi-sitemap text-base"></i>
                          </div>
                        </div>
                        <p class="text-xs text-[var(--text-secondary)] m-0 leading-relaxed">
                          {{ dept.description || 'Dedicated academic department delivering accredited curricula, labs, and research mentorship.' }}
                        </p>
                        <div class="flex items-center justify-between text-[11px] text-[var(--text-muted)] pt-1">
                          <span>{{ dept.headOfDepartmentName ? 'HOD: ' + dept.headOfDepartmentName : 'Faculty Mentors: ' + dept.facultyCount }}</span>
                          @if (dept.email) { <span class="truncate max-w-[11rem]">{{ dept.email }}</span> }
                        </div>
                      </div>

                      <button
                        type="button"
                        (click)="selectedDepartmentFilter.set(dept.name); scrollToSection('courses')"
                        class="w-full px-5 py-2.5 text-white text-xs font-bold flex items-center justify-between border-0 cursor-pointer transition hover:brightness-110"
                        [style.background]="data.config.secondaryColor || '#b50000'"
                      >
                        <span>{{ dept.courseCount }} Accredited Courses</span>
                        <span class="inline-flex items-center gap-1">Explore Programs <i class="pi pi-arrow-right text-[10px]"></i></span>
                      </button>
                    </div>
                  }
                </div>
              }
            </section>

            <!-- 8. COURSES & INTAKE DIRECTORY -->
            <section id="courses" class="space-y-4 scroll-mt-20">
              <div class="flex flex-wrap items-end justify-between gap-3">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.primaryColor || '#002147'">
                    Programs & Intake
                  </div>
                  <h2 class="text-2xl font-extrabold m-0 mt-0.5">Courses Offered</h2>
                </div>
                <div class="flex flex-wrap items-center gap-2">
                  <input pInputText aria-label="Search courses" [(ngModel)]="courseSearch" placeholder="Search courses..." class="w-52" />
                  @if (selectedDepartmentFilter()) {
                    <p-button label="All Departments" icon="pi pi-times" size="small" severity="secondary" [outlined]="true" (onClick)="selectedDepartmentFilter.set(null)" />
                  }
                </div>
              </div>

              @if (filteredCourses().length === 0) {
                <app-empty-state title="No matching courses" description="Clear the department filter or search query to browse all academic courses." />
              } @else {
                <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                  @for (course of filteredCourses(); track course.id) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-2.5 shadow-xs">
                      <div class="flex items-center justify-between gap-2 text-[11px] text-[var(--text-muted)]">
                        <span class="font-mono-code font-bold" [style.color]="data.config.primaryColor || '#002147'">{{ course.code }}</span>
                        <span>{{ course.degreeLevel }} &bull; {{ course.durationYears }} yrs</span>
                      </div>
                      <h3 class="text-base font-bold m-0">{{ course.name }}</h3>
                      <div class="text-xs text-[var(--text-secondary)]">{{ course.departmentName }} &bull; {{ course.programName }}</div>
                      <div class="flex items-center justify-between text-[11px] pt-2.5 border-t border-[var(--border-subtle)] text-[var(--text-muted)]">
                        <span>{{ course.deliveryMode }} &bull; {{ course.totalSemesters }} semesters</span>
                        <span class="font-semibold text-[var(--text-primary)]">Intake: {{ course.intakeCapacity }}</span>
                      </div>
                    </div>
                  }
                </div>
              }
            </section>

            <!-- 9. ABOUT INSTITUTION, VISION & MISSION + LEADERSHIP MESSAGES -->
            <section id="about" class="space-y-6 scroll-mt-20">
              <div class="flex flex-wrap items-end justify-between gap-4">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.secondaryColor || '#b50000'">
                    Know Us
                  </div>
                  <h2 class="text-2xl sm:text-3xl font-extrabold m-0 mt-0.5">About {{ data.college.name }}</h2>
                </div>
                @if (data.college.affiliationNumber || data.college.establishedYear) {
                  <div class="text-xs text-[var(--text-muted)]">
                    @if (data.college.establishedYear) { <span>Est. {{ data.college.establishedYear }}</span> }
                    @if (data.college.affiliationNumber) { <span> &bull; Affiliation {{ data.college.affiliationNumber }}</span> }
                  </div>
                }
              </div>

              <div class="grid grid-cols-1 lg:grid-cols-12 gap-6">
                <div class="lg:col-span-7 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 space-y-5 shadow-xs">
                  <p class="text-sm sm:text-base text-[var(--text-secondary)] leading-relaxed m-0">
                    {{ data.config.aboutSummary }}
                  </p>
                  <div class="grid grid-cols-1 md:grid-cols-2 gap-4 pt-3 border-t border-[var(--border-subtle)]">
                    <div class="rounded-xl bg-[var(--surface-subtle)] p-4 border-l-4 space-y-1" [style.border-left-color]="data.config.primaryColor || '#002147'">
                      <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.primaryColor || '#002147'">Our Vision</div>
                      <p class="text-xs sm:text-sm text-[var(--text-secondary)] m-0 leading-relaxed">{{ data.config.visionStatement }}</p>
                    </div>
                    <div class="rounded-xl bg-[var(--surface-subtle)] p-4 border-l-4 space-y-1" [style.border-left-color]="data.config.secondaryColor || '#b50000'">
                      <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.secondaryColor || '#b50000'">Our Mission</div>
                      <p class="text-xs sm:text-sm text-[var(--text-secondary)] m-0 leading-relaxed">{{ data.config.missionStatement }}</p>
                    </div>
                  </div>
                  @if (data.pages.length > 0) {
                    <div class="pt-3 border-t border-[var(--border-subtle)] space-y-2">
                      <div class="text-xs font-bold uppercase tracking-wider text-[var(--text-muted)]">Institutional Pages & Disclosures</div>
                      <div class="flex flex-wrap gap-2">
                        @for (pg of data.pages; track pg.id) {
                          <a
                            [routerLink]="['/site', data.college.slug, 'p', pg.slug]"
                            class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] text-xs font-semibold text-inherit no-underline transition"
                          >
                            <i class="pi pi-file text-[11px]" [style.color]="data.config.primaryColor || '#002147'"></i>
                            <span>{{ pg.title }}</span>
                          </a>
                        }
                      </div>
                    </div>
                  }
                </div>

                <!-- Leadership Messages -->
                <div class="lg:col-span-5 space-y-4">
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 space-y-3 shadow-xs">
                    <div class="flex items-center gap-3">
                      @if (leadershipMedia().length > 0) {
                        <img
                          [src]="resolveMediaSrc(data.college.slug, leadershipMedia()[0])"
                          [alt]="data.config.principalName || 'Principal'"
                          class="w-12 h-12 rounded-full object-cover border border-[var(--border-subtle)] shrink-0"
                        />
                      } @else {
                        <div
                          class="w-12 h-12 rounded-full text-white flex items-center justify-center font-bold text-sm shrink-0"
                          [style.background]="data.config.primaryColor || '#002147'"
                        >
                          {{ (data.config.principalName || 'PR').slice(0, 2).toUpperCase() }}
                        </div>
                      }
                      <div>
                        <div class="text-[11px] font-bold uppercase tracking-wider" [style.color]="data.config.secondaryColor || '#b50000'">
                          Leadership Desk
                        </div>
                        <div class="text-sm font-bold">{{ data.config.principalName || 'Office of the Principal' }}</div>
                      </div>
                    </div>
                    @if (data.config.principalMessage) {
                      <blockquote class="text-xs sm:text-sm italic text-[var(--text-secondary)] m-0 leading-relaxed">
                        "{{ data.config.principalMessage }}"
                      </blockquote>
                    } @else {
                      <p class="text-xs sm:text-sm text-[var(--text-secondary)] m-0 leading-relaxed">
                        Academic Year {{ data.college.currentAcademicYear }} focus: research excellence, outcome-based curricula, and transparent student services.
                      </p>
                    }
                  </div>

                  @if (portalMeta().chairmanMessage || portalMeta().chairmanName) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 space-y-3 shadow-xs">
                      <div class="flex items-center gap-3">
                        @if (leadershipMedia().length > 1) {
                          <img
                            [src]="resolveMediaSrc(data.college.slug, leadershipMedia()[1])"
                            [alt]="portalMeta().chairmanName || 'Chairman'"
                            class="w-12 h-12 rounded-full object-cover border border-[var(--border-subtle)] shrink-0"
                          />
                        } @else {
                          <div
                            class="w-12 h-12 rounded-full text-white flex items-center justify-center font-bold text-sm shrink-0"
                            [style.background]="data.config.secondaryColor || '#b50000'"
                          >
                            {{ (portalMeta().chairmanName || 'CH').slice(0, 2).toUpperCase() }}
                          </div>
                        }
                        <div>
                          <div class="text-[11px] font-bold uppercase tracking-wider" [style.color]="data.config.primaryColor || '#002147'">
                            {{ portalMeta().chairmanTitle || 'Chairman / Patron Message' }}
                          </div>
                          <div class="text-sm font-bold">{{ portalMeta().chairmanName }}</div>
                        </div>
                      </div>
                      @if (portalMeta().chairmanMessage) {
                        <blockquote class="text-xs sm:text-sm italic text-[var(--text-secondary)] m-0 leading-relaxed">
                          "{{ portalMeta().chairmanMessage }}"
                        </blockquote>
                      }
                    </div>
                  }
                </div>
              </div>
            </section>

            <!-- 10. ADMISSIONS INFORMATION & OPEN CYCLES -->
            <section id="admissions" class="space-y-4 scroll-mt-20">
              <div class="flex flex-wrap items-center justify-between gap-3">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.secondaryColor || '#b50000'">
                    Join Our Campus
                  </div>
                  <h2 class="text-2xl font-extrabold m-0 mt-0.5">Admission Information & Open Cycles</h2>
                </div>
                <div class="flex flex-wrap gap-2">
                  <a routerLink="/admissions/track" class="no-underline">
                    <p-button label="Track Existing Application" icon="pi pi-search" size="small" severity="secondary" [outlined]="true" />
                  </a>
                  <a [routerLink]="['/admissions/portal', data.college.slug]" class="no-underline">
                    <p-button label="Open Admission Portal" icon="pi pi-external-link" size="small" />
                  </a>
                </div>
              </div>

              @if (data.admissionCycles.length === 0) {
                <app-empty-state title="No currently open admission cycles" description="Use our contact form below or check the central Admissions Portal for upcoming cohort announcements." />
              } @else {
                <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                  @for (cyc of data.admissionCycles; track cyc.id) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 flex flex-col justify-between gap-4 shadow-xs">
                      <div class="space-y-2">
                        <div class="flex items-center justify-between text-xs text-[var(--text-muted)]">
                          <span class="font-mono-code font-semibold">{{ cyc.code }}</span>
                          <span>{{ cyc.startDate }} &ndash; {{ cyc.endDate }}</span>
                        </div>
                        <h3 class="text-lg font-bold m-0">{{ cyc.title }}</h3>
                        <p class="text-xs text-[var(--text-secondary)] m-0">{{ cyc.announcementSummary }}</p>
                      </div>
                      <div class="flex flex-wrap items-center justify-between gap-3 pt-3 border-t border-[var(--border-subtle)] text-xs">
                        <span>Min: {{ cyc.defaultMinimumPercentage }}% &bull; Fee: {{ cyc.applicationFeeAmount | inr:cyc.currencyCode:0 }}</span>
                        <a [routerLink]="['/admissions/portal', data.college.slug]" class="no-underline">
                          <p-button label="Apply in Portal" icon="pi pi-arrow-right" iconPos="right" size="small" />
                        </a>
                      </div>
                    </div>
                  }
                </div>
              }
            </section>

            <!-- 11. PLACEMENT HIGHLIGHTS & INDUSTRY RECRUITER CAROUSEL -->
            <section
              id="placements"
              class="rounded-3xl p-6 sm:p-10 text-white space-y-6 scroll-mt-20 shadow-lg"
              [style.background]="'linear-gradient(135deg, ' + (data.config.primaryColor || '#002147') + ' 0%, #0f1f3d 100%)'"
            >
              <div class="flex flex-wrap items-end justify-between gap-4">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider text-amber-300">Career Outcomes</div>
                  <h2 class="text-2xl sm:text-3xl font-extrabold m-0 mt-0.5 text-white">Placement Highlights & Recruiters</h2>
                </div>
                <span class="px-3 py-1 rounded-full bg-white/15 text-xs font-semibold">
                  {{ data.placementHighlights.activeDrivesCount }} Active Placement Drives
                </span>
              </div>

              <div class="grid grid-cols-2 lg:grid-cols-4 gap-4">
                <div class="rounded-2xl bg-white/10 border border-white/15 p-5">
                  <div class="text-xs text-white/75">Highest Package</div>
                  <div class="text-2xl font-extrabold mt-1 text-amber-300">
                    {{ data.placementHighlights.highestPackageCtc | inr:data.placementHighlights.currencyCode:0 }}
                  </div>
                </div>
                <div class="rounded-2xl bg-white/10 border border-white/15 p-5">
                  <div class="text-xs text-white/75">Average Package</div>
                  <div class="text-2xl font-extrabold mt-1 text-white">
                    {{ data.placementHighlights.averagePackageCtc | inr:data.placementHighlights.currencyCode:0 }}
                  </div>
                </div>
                <div class="rounded-2xl bg-white/10 border border-white/15 p-5">
                  <div class="text-xs text-white/75">Offers Issued</div>
                  <div class="text-2xl font-extrabold mt-1 text-white">{{ data.placementHighlights.totalOffersIssued }}</div>
                </div>
                <div class="rounded-2xl bg-white/10 border border-white/15 p-5">
                  <div class="text-xs text-white/75">Recruiting Partners</div>
                  <div class="text-2xl font-extrabold mt-1 text-white">{{ data.placementHighlights.approvedCompaniesCount }}</div>
                </div>
              </div>

              @if (data.placementHighlights.featuredCompanies.length > 0) {
                <div class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-3">
                  @for (comp of data.placementHighlights.featuredCompanies; track comp.name) {
                    <div class="rounded-xl bg-white/10 border border-white/15 p-4 flex flex-col justify-between gap-2">
                      <div>
                        <div class="text-sm font-bold text-white">{{ comp.name }}</div>
                        <div class="text-[11px] text-white/75">{{ comp.industry }}</div>
                      </div>
                      <span
                        class="self-start px-2 py-0.5 rounded text-[10px] font-bold text-white"
                        [style.background]="data.config.secondaryColor || '#b50000'"
                      >
                        {{ comp.tier }}
                      </span>
                    </div>
                  }
                </div>
              }

              @if (recruiterMedia().length > 0) {
                <div class="pt-3 border-t border-white/15 space-y-2.5">
                  <div class="text-xs font-semibold uppercase tracking-wider text-white/75">Verified Industry Partners</div>
                  <div class="flex items-center gap-3 overflow-x-auto pb-1">
                    @for (rec of recruiterMedia(); track rec.id) {
                      <div class="shrink-0 bg-white rounded-xl px-4 py-2.5 h-16 flex items-center justify-center shadow-xs">
                        <img
                          [src]="resolveMediaSrc(data.college.slug, rec)"
                          [alt]="rec.altText || rec.title"
                          [title]="rec.title"
                          class="max-h-11 w-auto object-contain"
                        />
                      </div>
                    }
                  </div>
                </div>
              }
            </section>

            <!-- 12. FACULTY DIRECTORY -->
            <section id="faculty" class="space-y-4 scroll-mt-20">
              <div class="flex flex-wrap items-end justify-between gap-3">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.primaryColor || '#002147'">
                    Academic Mentors
                  </div>
                  <h2 class="text-2xl font-extrabold m-0 mt-0.5">Faculty Directory</h2>
                </div>
                <input pInputText aria-label="Search faculty" [(ngModel)]="facultySearch" placeholder="Search faculty or specialization..." class="w-64" />
              </div>

              @if (filteredFaculty().length === 0) {
                <app-empty-state title="No matching faculty profiles" description="Verified faculty profiles from the ERP HR & Faculty directory appear here." />
              } @else {
                <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                  @for (fac of filteredFaculty(); track fac.id) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2.5 shadow-xs">
                      <div class="flex items-center gap-3">
                        @if (fac.photoUrl) {
                          <img [src]="fac.photoUrl" [alt]="fac.fullName" class="w-11 h-11 rounded-full object-cover border border-[var(--border-subtle)] shrink-0" />
                        } @else {
                          <div
                            class="w-11 h-11 rounded-full text-white flex items-center justify-center font-bold text-xs shrink-0 shadow-xs"
                            [style.background]="'linear-gradient(135deg, ' + (data.config.primaryColor || '#002147') + ', ' + (data.config.secondaryColor || '#b50000') + ')'"
                          >
                            {{ fac.fullName.slice(0, 2).toUpperCase() }}
                          </div>
                        }
                        <div class="min-w-0">
                          <div class="text-sm font-bold truncate">{{ fac.fullName }}</div>
                          <div class="text-[11px] text-[var(--text-muted)] truncate">{{ fac.designation }}</div>
                        </div>
                      </div>
                      @if (fac.departmentName) {
                        <div class="text-xs font-semibold" [style.color]="data.config.primaryColor || '#002147'">{{ fac.departmentName }}</div>
                      }
                      @if (fac.specialization) {
                        <div class="text-xs text-[var(--text-secondary)] line-clamp-2">{{ fac.specialization }}</div>
                      }
                      <div class="text-[11px] text-[var(--text-muted)] truncate">{{ fac.email }}</div>
                    </div>
                  }
                </div>
              }
            </section>

            <!-- 13. CAMPUS PHOTO & VIDEO GALLERY -->
            <section id="gallery" class="space-y-6 scroll-mt-20">
              <div class="flex flex-wrap items-end justify-between gap-3">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.secondaryColor || '#b50000'">
                    Campus Media
                  </div>
                  <h2 class="text-2xl font-extrabold m-0 mt-0.5">Photo & Video Gallery</h2>
                </div>
                @if (photoAlbums().length > 1) {
                  <div class="flex flex-wrap gap-1.5">
                    <button
                      type="button"
                      (click)="selectedAlbum.set(null)"
                      class="px-3 py-1 rounded-lg border text-xs font-semibold cursor-pointer transition-colors"
                      [style.background]="selectedAlbum() === null ? (data.config.primaryColor || '#002147') : ''"
                      [style.border-color]="selectedAlbum() === null ? (data.config.primaryColor || '#002147') : ''"
                      [class]="selectedAlbum() === null ? 'text-white' : 'border-[var(--border-subtle)] bg-[var(--surface-card)]'"
                    >
                      All Albums
                    </button>
                    @for (album of photoAlbums(); track album) {
                      <button
                        type="button"
                        (click)="selectedAlbum.set(album)"
                        class="px-3 py-1 rounded-lg border text-xs font-semibold cursor-pointer transition-colors"
                        [style.background]="selectedAlbum() === album ? (data.config.primaryColor || '#002147') : ''"
                        [style.border-color]="selectedAlbum() === album ? (data.config.primaryColor || '#002147') : ''"
                        [class]="selectedAlbum() === album ? 'text-white' : 'border-[var(--border-subtle)] bg-[var(--surface-card)]'"
                      >
                        {{ album }}
                      </button>
                    }
                  </div>
                }
              </div>

              @if (filteredPhotos().length === 0 && data.videoGallery.length === 0) {
                <app-empty-state title="Gallery is currently empty" description="Published campus photos and videos from the CMS appear here." />
              } @else {
                @if (filteredPhotos().length > 0) {
                  <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
                    @for (photo of filteredPhotos(); track photo.id) {
                      <button
                        type="button"
                        (click)="lightboxItem.set(photo)"
                        class="text-left rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] overflow-hidden hover:shadow-md transition cursor-pointer p-0 group"
                      >
                        <div class="overflow-hidden h-52 bg-[var(--surface-subtle)]">
                          <img
                            [src]="resolveMediaSrc(data.college.slug, photo)"
                            [alt]="photo.altText || photo.title"
                            class="w-full h-full object-cover group-hover:scale-105 transition-transform duration-300"
                          />
                        </div>
                        <div class="p-4">
                          <div class="text-xs font-bold">{{ photo.title }}</div>
                          <div class="text-[11px] text-[var(--text-muted)]">{{ photo.albumName }}</div>
                        </div>
                      </button>
                    }
                  </div>
                }

                @if (data.videoGallery.length > 0) {
                  <div class="grid grid-cols-1 md:grid-cols-2 gap-4 pt-2">
                    @for (vid of data.videoGallery; track vid.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 flex items-center justify-between gap-4">
                        <div class="space-y-1">
                          <div class="text-xs text-[var(--text-muted)]"><i class="pi pi-video mr-1"></i>{{ vid.albumName }}</div>
                          <div class="text-sm font-bold">{{ vid.title }}</div>
                          @if (vid.description) { <div class="text-xs text-[var(--text-secondary)]">{{ vid.description }}</div> }
                        </div>
                        @if (vid.mediaUrl) {
                          <a [href]="vid.mediaUrl" target="_blank" rel="noopener noreferrer" class="no-underline shrink-0">
                            <p-button label="Watch" icon="pi pi-play" size="small" />
                          </a>
                        }
                      </div>
                    }
                  </div>
                }
              }
            </section>

            <!-- 14. DOWNLOAD CENTER & CONTACT INQUIRY FORM -->
            <section class="grid grid-cols-1 lg:grid-cols-12 gap-8 scroll-mt-20">
              <div id="downloads" class="lg:col-span-6 space-y-4">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.primaryColor || '#002147'">
                    Official Resources
                  </div>
                  <h2 class="text-2xl font-extrabold m-0 mt-0.5">Download Center</h2>
                </div>
                @if (data.downloads.length === 0) {
                  <app-empty-state title="No downloadable resources published" description="Prospectuses, academic calendars, and forms will appear here once published." />
                } @else {
                  <div class="space-y-3">
                    @for (dl of data.downloads; track dl.id) {
                      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex items-center justify-between gap-3">
                        <div class="min-w-0">
                          <div class="text-[11px] text-[var(--text-muted)]">{{ dl.category }} &bull; {{ dl.downloadCount }} downloads</div>
                          <div class="text-sm font-bold truncate">{{ dl.title }}</div>
                          @if (dl.description) { <div class="text-xs text-[var(--text-secondary)] truncate">{{ dl.description }}</div> }
                        </div>
                        <a
                          [href]="dl.hasStoredFile ? api.getPublicDownloadFileUrl(data.college.slug, dl.id) : dl.externalUrl"
                          target="_blank"
                          rel="noopener noreferrer"
                          class="no-underline shrink-0"
                        >
                          <p-button label="Download" icon="pi pi-download" size="small" severity="secondary" [outlined]="true" />
                        </a>
                      </div>
                    }
                  </div>
                }
              </div>

              <div id="contact" class="lg:col-span-6 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 space-y-4 shadow-xs">
                <div>
                  <div class="text-xs font-bold uppercase tracking-wider" [style.color]="data.config.secondaryColor || '#b50000'">
                    Get in Touch
                  </div>
                  <h2 class="text-2xl font-extrabold m-0 mt-0.5">Contact {{ data.college.shortName || data.college.name }}</h2>
                </div>

                @if (contactSubmitted()) {
                  <div class="rounded-xl border border-emerald-500/30 bg-emerald-500/10 p-4 text-sm text-emerald-700 dark:text-emerald-300">
                    Thank you! Your inquiry has been received by our admissions &amp; administration desk.
                  </div>
                }

                <form (ngSubmit)="submitContact(data.college.slug)" class="space-y-3">
                  <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div>
                      <label for="cntName" class="block text-xs font-medium mb-1">Full Name *</label>
                      <input id="cntName" pInputText name="fullName" [(ngModel)]="contactForm.fullName" required class="w-full" />
                    </div>
                    <div>
                      <label for="cntEmail" class="block text-xs font-medium mb-1">Email *</label>
                      <input id="cntEmail" pInputText type="email" name="email" [(ngModel)]="contactForm.email" required class="w-full" />
                    </div>
                  </div>
                  <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div>
                      <label for="cntPhone" class="block text-xs font-medium mb-1">Phone Number</label>
                      <input id="cntPhone" pInputText name="phone" [(ngModel)]="contactForm.phoneNumber" class="w-full" />
                    </div>
                    <div>
                      <label for="cntDept" class="block text-xs font-medium mb-1">Department Interest</label>
                      <input id="cntDept" pInputText name="departmentInterest" [(ngModel)]="contactForm.departmentInterest" class="w-full" />
                    </div>
                  </div>
                  <div>
                    <label for="cntSubject" class="block text-xs font-medium mb-1">Subject *</label>
                    <input id="cntSubject" pInputText name="subject" [(ngModel)]="contactForm.subject" required class="w-full" />
                  </div>
                  <div>
                    <label for="cntMsg" class="block text-xs font-medium mb-1">Message *</label>
                    <textarea id="cntMsg" pTextarea rows="3" name="message" [(ngModel)]="contactForm.message" required class="w-full"></textarea>
                  </div>
                  <div class="pt-1">
                    <p-button type="submit" label="Send Inquiry" icon="pi pi-send" [loading]="contactSubmitting()" />
                  </div>
                </form>
              </div>
            </section>
          </main>
        }

        <!-- 15. IMPERIAL MULTI-COLUMN INSTITUTIONAL FOOTER -->
        <footer
          class="text-white mt-14 border-t-4"
          [style.background]="data.config.primaryColor || '#002147'"
          [style.border-top-color]="data.config.accentColor || '#eab308'"
        >
          <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-12 grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-8 text-xs">
            <div class="space-y-3">
              <div class="text-base font-extrabold text-white">{{ data.config.siteTitle }}</div>
              <p class="text-white/80 m-0 leading-relaxed">{{ data.config.footerAboutText || data.config.tagline }}</p>
              @if (data.college.address) {
                <div class="text-white/75 flex items-start gap-2">
                  <i class="pi pi-map-marker text-amber-300 mt-0.5"></i>
                  <span>{{ data.college.address }}</span>
                </div>
              }
              @if (data.college.phoneNumber) {
                <div class="text-white/85 flex items-center gap-2">
                  <i class="pi pi-phone text-amber-300"></i>
                  <span>{{ data.college.phoneNumber }}</span>
                </div>
              }
              @if (data.college.email) {
                <div class="text-white/85 flex items-center gap-2">
                  <i class="pi pi-envelope text-amber-300"></i>
                  <span>{{ data.college.email }}</span>
                </div>
              }
              @if (activeSocialLinks().length > 0) {
                <div class="flex flex-wrap gap-2 pt-2">
                  @for (soc of activeSocialLinks(); track soc.key) {
                    <a
                      [href]="soc.url"
                      target="_blank"
                      rel="noopener noreferrer"
                      [attr.aria-label]="soc.label"
                      class="w-8 h-8 rounded-full flex items-center justify-center text-white no-underline transition hover:scale-110"
                      [style.background]="soc.color"
                    >
                      <i [class]="soc.icon + ' text-xs'"></i>
                    </a>
                  }
                </div>
              }
            </div>

            @for (col of footerColumns(); track col.group) {
              <div class="space-y-3">
                <div class="text-xs font-bold uppercase tracking-wider text-amber-300">{{ col.group }}</div>
                <div class="flex flex-col gap-2">
                  @for (nav of col.items; track nav.id) {
                    @if (nav.isExternal) {
                      <a
                        [href]="nav.urlOrSlug"
                        [target]="nav.openInNewTab ? '_blank' : '_self'"
                        rel="noopener noreferrer"
                        class="inline-flex items-center gap-1.5 text-white/85 hover:text-amber-300 no-underline"
                      >
                        <i class="pi pi-angle-right text-[10px] text-amber-300"></i>
                        <span>{{ nav.label }}</span>
                      </a>
                    } @else {
                      <button
                        type="button"
                        (click)="handleNavClick(nav)"
                        class="text-left inline-flex items-center gap-1.5 text-white/85 hover:text-amber-300 bg-transparent border-0 p-0 cursor-pointer text-xs"
                      >
                        <i class="pi pi-angle-right text-[10px] text-amber-300"></i>
                        <span>{{ nav.label }}</span>
                      </button>
                    }
                  }
                </div>
              </div>
            }

            <div class="space-y-3">
              <div class="text-xs font-bold uppercase tracking-wider text-amber-300">Portals & Verification</div>
              <div class="flex flex-col gap-2">
                <a [routerLink]="['/admissions/portal', data.college.slug]" class="inline-flex items-center gap-1.5 text-white/85 hover:text-amber-300 no-underline">
                  <i class="pi pi-angle-right text-[10px] text-amber-300"></i>
                  <span>Online Admission Portal</span>
                </a>
                <a routerLink="/admissions/track" class="inline-flex items-center gap-1.5 text-white/85 hover:text-amber-300 no-underline">
                  <i class="pi pi-angle-right text-[10px] text-amber-300"></i>
                  <span>Track Admission Status</span>
                </a>
                <a routerLink="/verify-hall-ticket" class="inline-flex items-center gap-1.5 text-white/85 hover:text-amber-300 no-underline">
                  <i class="pi pi-angle-right text-[10px] text-amber-300"></i>
                  <span>Verify Exam Hall Ticket</span>
                </a>
                <a routerLink="/verify-certificate" class="inline-flex items-center gap-1.5 text-white/85 hover:text-amber-300 no-underline">
                  <i class="pi pi-angle-right text-[10px] text-amber-300"></i>
                  <span>Verify Student Certificate</span>
                </a>
                <a routerLink="/auth/login" class="inline-flex items-center gap-1.5 text-white/85 hover:text-amber-300 no-underline">
                  <i class="pi pi-angle-right text-[10px] text-amber-300"></i>
                  <span>Student, Faculty &amp; ERP Login</span>
                </a>
                <a [href]="api.getSitemapXmlUrl(data.college.slug)" target="_blank" rel="noopener noreferrer" class="inline-flex items-center gap-1.5 text-white/85 hover:text-amber-300 no-underline">
                  <i class="pi pi-angle-right text-[10px] text-amber-300"></i>
                  <span>XML Sitemap</span>
                </a>
              </div>
            </div>
          </div>
          <div class="border-t border-white/15 bg-black/20">
            <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-4 flex flex-wrap items-center justify-between gap-2 text-[11px] text-white/70">
              <span>&copy; {{ currentYear }} {{ data.college.name }}. All rights reserved.</span>
              <span>Academic Session {{ data.college.currentAcademicYear }} &bull; Powered by CollegeERP</span>
            </div>
          </div>
        </footer>

        <!-- Article Reader Dialog -->
        <p-dialog
          appendTo="body"
          [maximizable]="true"
          [dismissableMask]="true"
          [visible]="!!selectedArticle()"
          (visibleChange)="!$event && selectedArticle.set(null)"
          [header]="selectedArticle()?.title || 'Campus Story'"
          [modal]="true"
          [style]="{ width: 'min(92vw, 46rem)' }"
        >
          @if (selectedArticle(); as art) {
            <div class="space-y-4 text-sm">
              @if (art.coverImageUrl) {
                <img [src]="art.coverImageUrl" [alt]="art.title" class="w-full max-h-72 object-cover rounded-xl border border-[var(--border-subtle)]" />
              }
              <div class="text-xs text-[var(--text-muted)]">
                {{ art.contentType }}
                @if (art.categoryTag) { <span> &bull; {{ art.categoryTag }}</span> }
                @if (art.publishedAtUtc) { <span> &bull; {{ art.publishedAtUtc | date: 'mediumDate' }}</span> }
                @if (art.eventLocation) { <span> &bull; {{ art.eventLocation }}</span> }
              </div>
              <p class="font-semibold m-0">{{ art.summary }}</p>
              <div class="whitespace-pre-line text-[var(--text-secondary)] leading-relaxed pt-3 border-t border-[var(--border-subtle)]">
                {{ art.bodyMarkdown }}
              </div>
            </div>
          }
        </p-dialog>

        <!-- Notice Reader Dialog -->
        <p-dialog
          appendTo="body"
          [dismissableMask]="true"
          [visible]="!!selectedNotice()"
          (visibleChange)="!$event && selectedNotice.set(null)"
          [header]="selectedNotice()?.title || 'Official Notice'"
          [modal]="true"
          [style]="{ width: 'min(92vw, 38rem)' }"
        >
          @if (selectedNotice(); as notice) {
            <div class="space-y-3 text-sm">
              <div class="flex flex-wrap items-center gap-2 text-xs text-[var(--text-muted)]">
                <span class="px-2 py-0.5 rounded bg-[var(--surface-subtle)] font-semibold">{{ notice.category }}</span>
                <span>Priority: {{ notice.priority }}</span>
                @if (notice.publishedAtUtc) { <span>&bull; {{ notice.publishedAtUtc | date: 'mediumDate' }}</span> }
              </div>
              <div class="whitespace-pre-line text-[var(--text-secondary)] leading-relaxed pt-2 border-t border-[var(--border-subtle)]">
                {{ notice.summary }}
              </div>
            </div>
          }
        </p-dialog>

        <!-- Lightbox Dialog -->
        <p-dialog
          appendTo="body"
          [maximizable]="true"
          [dismissableMask]="true"
          [visible]="!!lightboxItem()"
          (visibleChange)="!$event && lightboxItem.set(null)"
          [header]="lightboxItem()?.title || 'Photo Preview'"
          [modal]="true"
          [style]="{ width: 'min(94vw, 54rem)' }"
        >
          @if (lightboxItem(); as img) {
            <div class="space-y-3">
              <img [src]="resolveMediaSrc(data.college.slug, img)" [alt]="img.altText || img.title" class="w-full max-h-[65vh] object-contain rounded-xl bg-black/5" />
              <div class="flex flex-wrap items-center justify-between gap-2">
                <div>
                  <div class="text-xs font-semibold">{{ img.albumName }}</div>
                  @if (img.description) {
                    <p class="text-xs text-[var(--text-secondary)] m-0 mt-0.5">{{ img.description }}</p>
                  }
                </div>
                @if (filteredPhotos().length > 1) {
                  <div class="flex items-center gap-2">
                    <p-button icon="pi pi-chevron-left" label="Prev" size="small" severity="secondary" [outlined]="true" (onClick)="stepLightbox(-1)" />
                    <p-button icon="pi pi-chevron-right" iconPos="right" label="Next" size="small" severity="secondary" [outlined]="true" (onClick)="stepLightbox(1)" />
                  </div>
                }
              </div>
            </div>
          }
        </p-dialog>
      </div>
    }
  `
})
export class PublicCollegeWebsitePage implements OnInit, OnDestroy {
  protected readonly api = inject(WebsiteApiService);
  protected readonly themeService = inject(ThemeService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly titleService = inject(Title);
  private readonly metaService = inject(Meta);
  private readonly toast = inject(NotificationService);

  protected readonly currentYear = new Date().getFullYear();

  protected readonly loading = signal(true);
  protected readonly error = signal<{ title: string; detail: string; traceId?: string } | null>(null);
  protected readonly site = signal<PublicCollegeWebsiteDto | null>(null);
  protected readonly activeSubpage = signal<WebsitePageDto | null>(null);
  protected readonly mobileNavOpen = signal(false);
  protected readonly openDropdownGroup = signal<string | null>(null);

  protected readonly heroSlideIndex = signal(0);
  protected readonly sliderPaused = signal(false);
  private sliderTimerId: ReturnType<typeof setInterval> | null = null;

  protected readonly postFilters: { value: 'All' | 'News' | 'Event' | 'Featured'; label: string }[] = [
    { value: 'All', label: 'All Posts' },
    { value: 'News', label: 'News' },
    { value: 'Event', label: 'Events' },
    { value: 'Featured', label: 'Featured' }
  ];
  protected readonly selectedPostFilter = signal<'All' | 'News' | 'Event' | 'Featured'>('All');

  protected readonly selectedDepartmentFilter = signal<string | null>(null);
  protected courseSearch = '';
  protected facultySearch = '';
  protected readonly selectedAlbum = signal<string | null>(null);
  protected readonly selectedArticle = signal<WebsiteContentItemDto | null>(null);
  protected readonly selectedNotice = signal<PublicAnnouncementDto | null>(null);
  protected readonly lightboxItem = signal<WebsiteMediaItemDto | null>(null);

  protected readonly contactSubmitting = signal(false);
  protected readonly contactSubmitted = signal(false);
  protected contactForm = {
    fullName: '',
    email: '',
    phoneNumber: '',
    subject: '',
    departmentInterest: '',
    message: ''
  };

  protected readonly portalMeta = computed(() => parsePortalMeta(this.site()?.config.socialLinksJson));

  protected readonly activeSocialLinks = computed<SocialBadgeItem[]>(() => {
    const social = this.portalMeta().social;
    const defs: { key: keyof typeof social; label: string; icon: string; color: string }[] = [
      { key: 'facebook', label: 'Facebook', icon: 'pi pi-facebook', color: '#1877F2' },
      { key: 'instagram', label: 'Instagram', icon: 'pi pi-instagram', color: '#E4405F' },
      { key: 'linkedin', label: 'LinkedIn', icon: 'pi pi-linkedin', color: '#0A66C2' },
      { key: 'youtube', label: 'YouTube', icon: 'pi pi-youtube', color: '#FF0000' },
      { key: 'twitter', label: 'X / Twitter', icon: 'pi pi-twitter', color: '#111827' },
      { key: 'whatsapp', label: 'WhatsApp', icon: 'pi pi-whatsapp', color: '#25D366' }
    ];
    return defs
      .filter((d) => !!social[d.key])
      .map((d) => ({ ...d, url: social[d.key] }));
  });

  protected readonly heroSlides = computed<HeroSlideView[]>(() => {
    const s = this.site();
    if (!s) return [];
    const slug = s.college.slug;
    const sliderPhotos = s.photoGallery.filter(
      (p) => p.albumName.trim().toLowerCase() === WEBSITE_SYSTEM_ALBUMS.HERO_SLIDER.toLowerCase()
    );
    if (sliderPhotos.length > 0) {
      return sliderPhotos.map((p) => ({
        id: p.id,
        title: p.title || s.config.heroHeadline,
        subtitle: p.description || s.config.heroSubheadline,
        badge: s.config.heroBadge,
        imageUrl: this.resolveMediaSrc(slug, p) || s.config.heroImageUrl || null
      }));
    }
    return [
      {
        id: 'default-hero',
        title: s.config.heroHeadline,
        subtitle: s.config.heroSubheadline,
        badge: s.config.heroBadge,
        imageUrl: s.config.heroImageUrl || null
      }
    ];
  });

  protected readonly currentHeroSlide = computed<HeroSlideView | null>(() => {
    const slides = this.heroSlides();
    if (slides.length === 0) return null;
    const idx = ((this.heroSlideIndex() % slides.length) + slides.length) % slides.length;
    return slides[idx];
  });

  protected readonly accreditationMedia = computed(() =>
    (this.site()?.photoGallery ?? []).filter(
      (p) => p.albumName.trim().toLowerCase() === WEBSITE_SYSTEM_ALBUMS.ACCREDITATIONS.toLowerCase()
    )
  );

  protected readonly recruiterMedia = computed(() =>
    (this.site()?.photoGallery ?? []).filter(
      (p) => p.albumName.trim().toLowerCase() === WEBSITE_SYSTEM_ALBUMS.RECRUITERS.toLowerCase()
    )
  );

  protected readonly leadershipMedia = computed(() =>
    (this.site()?.photoGallery ?? []).filter(
      (p) => p.albumName.trim().toLowerCase() === WEBSITE_SYSTEM_ALBUMS.LEADERSHIP.toLowerCase()
    )
  );

  protected readonly campusPhotos = computed(() =>
    (this.site()?.photoGallery ?? []).filter((p) => !isSystemPortalAlbum(p.albumName))
  );

  protected readonly headerMenuGroups = computed<HeaderMenuNode[]>(() => {
    const s = this.site();
    if (!s) return [];

    const nav = s.headerNavigation;
    if (nav.length === 0) {
      return [
        { id: 'home', label: 'Home', urlOrSlug: '#top' },
        { id: 'about', label: 'About', urlOrSlug: '#about' },
        { id: 'departments', label: 'Departments', urlOrSlug: '#departments' },
        { id: 'courses', label: 'Courses', urlOrSlug: '#courses' },
        { id: 'notices', label: 'Notices', urlOrSlug: '#notices' },
        { id: 'admissions', label: 'Admissions', urlOrSlug: '#admissions' },
        { id: 'placements', label: 'Placements', urlOrSlug: '#placements' },
        { id: 'gallery', label: 'Gallery', urlOrSlug: '#gallery' },
        { id: 'downloads', label: 'Downloads', urlOrSlug: '#downloads' },
        { id: 'contact', label: 'Contact', urlOrSlug: '#contact' }
      ].map((d, idx) => ({
        key: d.id,
        label: d.label,
        isDropdown: false,
        item: {
          id: d.id,
          location: 'Header',
          label: d.label,
          urlOrSlug: d.urlOrSlug,
          isExternal: false,
          openInNewTab: false,
          displayOrder: idx,
          isVisible: true
        },
        children: []
      }));
    }

    const nodes: HeaderMenuNode[] = [];
    const groupMap = new Map<string, HeaderMenuNode>();

    for (const item of nav) {
      const group = (item.sectionGroup ?? '').trim();
      const isTopLevel = !group || group.toLowerCase() === 'primary';
      if (isTopLevel) {
        nodes.push({
          key: `item-${item.id}`,
          label: item.label,
          isDropdown: false,
          item,
          children: []
        });
      } else {
        const groupKey = `group-${group.toLowerCase()}`;
        let existing = groupMap.get(groupKey);
        if (!existing) {
          existing = {
            key: groupKey,
            label: group,
            isDropdown: true,
            children: []
          };
          groupMap.set(groupKey, existing);
          nodes.push(existing);
        }
        existing.children.push(item);
      }
    }

    return nodes;
  });

  protected readonly footerColumns = computed(() => {
    const s = this.site();
    if (!s) return [];
    const groups = new Map<string, WebsiteNavigationItemDto[]>();
    for (const item of s.footerNavigation) {
      const group = (item.sectionGroup ?? '').trim() || 'Quick Links';
      const arr = groups.get(group) ?? [];
      arr.push(item);
      groups.set(group, arr);
    }
    return [...groups.entries()].slice(0, 2).map(([group, items]) => ({ group, items }));
  });

  protected readonly filteredPosts = computed(() => {
    const s = this.site();
    if (!s) return [];
    const combined = [...s.news, ...s.events];
    const filter = this.selectedPostFilter();
    if (filter === 'News') return s.news;
    if (filter === 'Event') return s.events;
    if (filter === 'Featured') return combined.filter((p) => p.isFeatured);
    return combined;
  });

  protected readonly filteredCourses = computed(() => {
    const s = this.site();
    if (!s) return [];
    const q = this.courseSearch.trim().toLowerCase();
    const dept = this.selectedDepartmentFilter();
    return s.courses.filter((c) => {
      if (dept && c.departmentName !== dept) return false;
      if (!q) return true;
      return c.name.toLowerCase().includes(q) || c.code.toLowerCase().includes(q) || c.departmentName.toLowerCase().includes(q);
    });
  });

  protected readonly filteredFaculty = computed(() => {
    const s = this.site();
    if (!s) return [];
    const q = this.facultySearch.trim().toLowerCase();
    if (!q) return s.faculty;
    return s.faculty.filter(
      (f) =>
        f.fullName.toLowerCase().includes(q) ||
        (f.departmentName ?? '').toLowerCase().includes(q) ||
        (f.specialization ?? '').toLowerCase().includes(q)
    );
  });

  protected readonly photoAlbums = computed(() => {
    const photos = this.campusPhotos();
    return [...new Set(photos.map((p) => p.albumName))];
  });

  protected readonly filteredPhotos = computed(() => {
    const photos = this.campusPhotos();
    const album = this.selectedAlbum();
    return album ? photos.filter((p) => p.albumName === album) : photos;
  });

  ngOnInit(): void {
    this.route.paramMap.subscribe(() => {
      void this.loadWebsite();
    });
    this.startSliderAutoplay();
  }

  ngOnDestroy(): void {
    if (this.sliderTimerId !== null) {
      clearInterval(this.sliderTimerId);
      this.sliderTimerId = null;
    }
  }

  protected async loadWebsite(): Promise<void> {
    const slug = this.route.snapshot.paramMap.get('slug');
    const pageSlug = this.route.snapshot.paramMap.get('pageSlug');
    if (!slug) {
      this.error.set({ title: 'Missing college slug', detail: 'Select a campus from the public directory.' });
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.error.set(null);
    this.activeSubpage.set(null);
    this.heroSlideIndex.set(0);
    this.openDropdownGroup.set(null);
    try {
      const data = await firstValueFrom(this.api.getPublicWebsite(slug));
      this.site.set(data);
      this.applySeoMetadata(data, null);

      if (pageSlug) {
        const subpage = await firstValueFrom(this.api.getPublicPage(slug, pageSlug));
        this.activeSubpage.set(subpage);
        this.applySeoMetadata(data, subpage);
      }

      const articleSlug = this.route.snapshot.queryParamMap.get('article');
      if (articleSlug) {
        const match = [...data.news, ...data.events].find((x) => x.slug === articleSlug);
        if (match) this.selectedArticle.set(match);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected resolveMediaSrc(slug: string, media: WebsiteMediaItemDto): string {
    if (media.hasStoredFile && typeof this.api.getPublicMediaFileUrl === 'function') {
      return this.api.getPublicMediaFileUrl(slug, media.id);
    }
    return media.mediaUrl || '';
  }

  protected toggleDropdown(key: string): void {
    this.openDropdownGroup.update((cur) => (cur === key ? null : key));
  }

  protected closeMenus(): void {
    this.openDropdownGroup.set(null);
    this.mobileNavOpen.set(false);
  }

  protected onDocumentClick(event: Event): void {
    if (!this.openDropdownGroup()) return;
    const target = event.target as Element | null;
    if (target?.closest('.mega-menu-root')) return;
    this.openDropdownGroup.set(null);
  }

  protected nextSlide(): void {
    const count = this.heroSlides().length;
    if (count <= 1) return;
    this.heroSlideIndex.update((i) => (i + 1) % count);
  }

  protected prevSlide(): void {
    const count = this.heroSlides().length;
    if (count <= 1) return;
    this.heroSlideIndex.update((i) => (i - 1 + count) % count);
  }

  protected goToSlide(idx: number): void {
    this.heroSlideIndex.set(idx);
  }

  protected stepLightbox(delta: number): void {
    const list = this.filteredPhotos();
    const cur = this.lightboxItem();
    if (!cur || list.length <= 1) return;
    const idx = list.findIndex((x) => x.id === cur.id);
    if (idx < 0) return;
    const nextIdx = (idx + delta + list.length) % list.length;
    this.lightboxItem.set(list[nextIdx]);
  }

  protected isRecentDate(dateIso?: string | null): boolean {
    if (!dateIso) return false;
    const ts = Date.parse(dateIso);
    if (Number.isNaN(ts)) return false;
    const fourteenDaysMs = 14 * 24 * 60 * 60 * 1000;
    return Date.now() - ts <= fourteenDaysMs;
  }

  protected handleNavClick(nav: WebsiteNavigationItemDto): void {
    const target = nav.urlOrSlug.trim();
    if (nav.isExternal) {
      window.open(target, nav.openInNewTab ? '_blank' : '_self', 'noopener,noreferrer');
      return;
    }
    this.navigateTarget(target);
  }

  protected navigateTarget(rawTarget: string): void {
    const target = rawTarget.trim();
    if (!target) return;
    if (target.startsWith('#')) {
      const sectionId = target.slice(1);
      if (this.activeSubpage()) {
        const slug = this.site()?.college.slug;
        if (slug) {
          void this.router.navigate(['/site', slug]).then(() => {
            setTimeout(() => this.scrollToSection(sectionId), 80);
          });
        }
        return;
      }
      this.scrollToSection(sectionId);
      return;
    }
    if (target.startsWith('/')) {
      void this.router.navigateByUrl(target);
      return;
    }
    if (/^https?:\/\//i.test(target)) {
      window.open(target, '_blank', 'noopener,noreferrer');
    }
  }

  protected scrollToSection(id: string): void {
    document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  protected async submitContact(slug: string): Promise<void> {
    if (
      !this.contactForm.fullName.trim() ||
      !this.contactForm.email.trim() ||
      !this.contactForm.subject.trim() ||
      this.contactForm.message.trim().length < 10
    ) {
      this.toast.error(
        'Incomplete form',
        'Provide your name, valid email, subject, and at least 10 characters in your message.'
      );
      return;
    }

    this.contactSubmitting.set(true);
    try {
      await firstValueFrom(
        this.api.submitContactForm(slug, {
          fullName: this.contactForm.fullName,
          email: this.contactForm.email,
          phoneNumber: this.contactForm.phoneNumber || null,
          subject: this.contactForm.subject,
          departmentInterest: this.contactForm.departmentInterest || null,
          message: this.contactForm.message
        })
      );
      this.contactSubmitted.set(true);
      this.contactForm = { fullName: '', email: '', phoneNumber: '', subject: '', departmentInterest: '', message: '' };
      this.toast.success('Inquiry sent', 'Your message has been delivered to the college office.');
    } catch (err) {
      this.toast.error('Submission failed', parseApiError(err).detail);
    } finally {
      this.contactSubmitting.set(false);
    }
  }

  private startSliderAutoplay(): void {
    if (typeof window === 'undefined') return;
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)')?.matches) return;
    this.sliderTimerId = setInterval(() => {
      if (!this.sliderPaused() && !this.activeSubpage() && this.heroSlides().length > 1) {
        this.nextSlide();
      }
    }, 6000);
  }

  private applySeoMetadata(site: PublicCollegeWebsiteDto, subpage: WebsitePageDto | null): void {
    const pageTitle = subpage?.metaTitle || (subpage ? `${subpage.title} • ${site.config.siteTitle}` : site.seo.title);
    const description = subpage?.metaDescription || site.seo.metaDescription;
    const keywords = subpage?.metaKeywords || site.seo.metaKeywords;

    this.titleService.setTitle(pageTitle);
    this.metaService.updateTag({ name: 'description', content: description });
    if (keywords) this.metaService.updateTag({ name: 'keywords', content: keywords });
    this.metaService.updateTag({ name: 'robots', content: site.seo.robotsIndex ? 'index,follow' : 'noindex,nofollow' });
  }
}
