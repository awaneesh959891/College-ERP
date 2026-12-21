import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { NotificationService } from '@core/services/notification.service';
import { WebsiteApiService } from '@core/website/website-api.service';
import {
  PortalInstitutionalMeta,
  PortalQuickPill,
  WEBSITE_ALBUM_PRESETS,
  WEBSITE_SYSTEM_ALBUMS,
  createEmptyPortalMeta,
  parsePortalMeta,
  serializePortalMeta
} from '@core/website/website-portal-meta.util';
import {
  ContactInquiryStatus,
  WebsiteCmsOverviewDto,
  WebsiteContactSubmissionDto,
  WebsiteContentItemDto,
  WebsiteContentType,
  WebsiteDownloadItemDto,
  WebsiteMediaItemDto,
  WebsiteMediaType,
  WebsiteNavLocation,
  WebsiteNavigationItemDto,
  WebsitePageDto,
  WebsitePublishStatus,
  WebsiteSitemapPreviewDto
} from '@core/website/website.models';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-website-cms-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    TabsModule,
    TextareaModule,
    ToggleSwitchModule,
    EmptyStateComponent,
    ErrorStateComponent,
    MetricCardComponent,
    PageHeaderComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 page-enter">
      <app-page-header
        eyebrow="Website & CMS"
        title="College Website & Content Studio"
        description="Manage institutional masthead, mega-menu navigation, hero carousels, news & event posts with images, galleries, downloads, SEO sitemaps, and visitor inquiries."
      >
        <div actions class="flex flex-wrap items-center gap-2">
          @if (overview()?.config; as cfg) {
            <a [routerLink]="['/site', cfg.collegeSlug]" target="_blank" rel="noopener noreferrer" class="no-underline">
              <p-button label="Open Public Website" icon="pi pi-external-link" size="small" severity="secondary" [outlined]="true" />
            </a>
            @if (canPublish()) {
              <p-button
                [label]="cfg.isPublished ? 'Unpublish Site' : 'Publish Website Live'"
                [icon]="cfg.isPublished ? 'pi pi-eye-slash' : 'pi pi-globe'"
                [severity]="cfg.isPublished ? 'warn' : 'success'"
                size="small"
                [loading]="publishingSite()"
                (onClick)="toggleSitePublished(!cfg.isPublished)"
              />
            }
          }
          <p-button label="Refresh" icon="pi pi-refresh" size="small" severity="secondary" [outlined]="true" (onClick)="loadAll()" />
        </div>
      </app-page-header>

      <!-- College Scope Selector -->
      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
        <div class="text-xs text-[var(--text-secondary)]">
          <span class="font-semibold text-[var(--text-primary)]">Active College Website:</span>
          {{ overview()?.config?.collegeName || collegeContext.selectedCollegeName() }}
          @if (overview()?.config; as cfg) {
            <span class="ml-2">
              <app-status-badge [label]="cfg.isPublished ? 'LIVE' : 'UNPUBLISHED'" [tone]="cfg.isPublished ? 'success' : 'warning'" />
            </span>
          }
        </div>
        @if (collegeContext.isPlatformScope() && collegeContext.colleges().length > 0) {
          <select
            aria-label="Select college website"
            class="px-3 py-1.5 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-ground)] text-xs"
            [ngModel]="collegeContext.selectedCollegeId()"
            (ngModelChange)="collegeContext.selectCollege($event); loadAll()"
          >
            @for (col of collegeContext.colleges(); track col.id) {
              <option [ngValue]="col.id">{{ col.name }}</option>
            }
          </select>
        }
      </div>

      @if (loading()) {
        <div class="grid grid-cols-1 md:grid-cols-4 gap-4">
          @for (i of [1, 2, 3, 4]; track i) {
            <div class="h-28 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] animate-pulse"></div>
          }
        </div>
      } @else if (error(); as err) {
        <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.traceId" (retry)="loadAll()" />
      } @else if (overview(); as ov) {
        <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
          <app-metric-card
            label="Published Pages"
            [value]="ov.publishedPages + ' / ' + ov.totalPages"
            [hint]="ov.pendingReviewPages + ' pending review'"
            icon="pi pi-file"
            badgeTone="info"
          />
          <app-metric-card
            label="News, Events & Notices"
            [value]="ov.publishedContentItems + ' / ' + ov.totalContentItems"
            [hint]="ov.pendingReviewContentItems + ' awaiting approval'"
            icon="pi pi-megaphone"
            badgeTone="success"
          />
          <app-metric-card
            label="Media & Downloads"
            [value]="ov.totalMediaItems + ' / ' + ov.totalDownloadItems"
            [hint]="ov.totalDownloadHits + ' tracked file downloads'"
            icon="pi pi-images"
            badgeTone="neutral"
          />
          <app-metric-card
            label="Open Inquiries"
            [value]="ov.openContactInquiries.toString()"
            hint="Website contact submissions"
            icon="pi pi-inbox"
            [badgeTone]="ov.openContactInquiries > 0 ? 'warning' : 'success'"
          />
        </div>

        <p-tabs value="branding">
          <p-tablist>
            <p-tab value="branding">Branding, Masthead &amp; Socials</p-tab>
            <p-tab value="pages">Pages &amp; Workflow ({{ pages().length }})</p-tab>
            <p-tab value="content">Posts, News &amp; Events ({{ contentItems().length }})</p-tab>
            <p-tab value="navigation">Navigation &amp; Mega-Menu ({{ navItems().length }})</p-tab>
            <p-tab value="media">Gallery &amp; Visual Assets ({{ mediaItems().length }})</p-tab>
            <p-tab value="downloads">Downloads ({{ downloads().length }})</p-tab>
            <p-tab value="seo">SEO &amp; Sitemap</p-tab>
            <p-tab value="contacts">Inquiries ({{ contacts().length }})</p-tab>
          </p-tablist>

          <p-tabpanels>
            <!-- BRANDING, MASTHEAD & SOCIALS -->
            <p-tabpanel value="branding">
              <form (ngSubmit)="saveConfig()" class="pt-4 space-y-5">
                <!-- Core Identity & Hero Banner -->
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                  <div class="flex flex-wrap items-center justify-between gap-2 border-b border-[var(--border-subtle)] pb-3">
                    <div>
                      <h3 class="text-sm font-bold m-0">Institution Identity &amp; Hero Banner</h3>
                      <p class="text-xs text-[var(--text-muted)] m-0 mt-0.5">Configure site title, default hero copy, CTAs, and upload a default hero image (or add multi-slide banners under Gallery &rarr; Hero Slider).</p>
                    </div>
                    <div class="flex flex-wrap gap-1.5">
                      @for (pal of colorPresets; track pal.label) {
                        <button
                          type="button"
                          (click)="applyColorPreset(pal)"
                          class="px-2.5 py-1 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] text-[11px] font-medium cursor-pointer flex items-center gap-1.5"
                        >
                          <span class="w-2.5 h-2.5 rounded-full" [style.background]="pal.primary"></span>
                          <span class="w-2.5 h-2.5 rounded-full" [style.background]="pal.secondary"></span>
                          <span>{{ pal.label }}</span>
                        </button>
                      }
                    </div>
                  </div>

                  <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                    <div>
                      <label for="cfgSiteTitle" class="block text-xs font-medium mb-1">Website Title *</label>
                      <input id="cfgSiteTitle" pInputText name="siteTitle" [(ngModel)]="configForm.siteTitle" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgTagline" class="block text-xs font-medium mb-1">Tagline *</label>
                      <input id="cfgTagline" pInputText name="tagline" [(ngModel)]="configForm.tagline" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgBadge" class="block text-xs font-medium mb-1">Hero Badge *</label>
                      <input id="cfgBadge" pInputText name="heroBadge" [(ngModel)]="configForm.heroBadge" class="w-full" />
                    </div>

                    <div class="md:col-span-2">
                      <label for="cfgHeadline" class="block text-xs font-medium mb-1">Hero Headline *</label>
                      <input id="cfgHeadline" pInputText name="heroHeadline" [(ngModel)]="configForm.heroHeadline" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgHeroImg" class="block text-xs font-medium mb-1">Default Hero Image URL or Upload</label>
                      <div class="flex items-center gap-2">
                        <input id="cfgHeroImg" pInputText name="heroImageUrl" [(ngModel)]="configForm.heroImageUrl" placeholder="https://... or /api/..." class="w-full" />
                        <label
                          for="cfgHeroFile"
                          class="px-2.5 py-2 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] text-xs font-semibold cursor-pointer shrink-0 whitespace-nowrap"
                        >
                          {{ uploadingHeroImage() ? 'Uploading...' : 'Upload' }}
                        </label>
                        <input id="cfgHeroFile" type="file" accept="image/*" (change)="uploadHeroImageFile($event)" class="hidden" />
                      </div>
                      @if (configForm.heroImageUrl) {
                        <div class="mt-2 flex items-center gap-2">
                          <img [src]="configForm.heroImageUrl" alt="Hero preview" class="h-12 w-20 object-cover rounded border border-[var(--border-subtle)]" />
                          <button type="button" (click)="configForm.heroImageUrl = ''" class="text-[11px] text-rose-600 bg-transparent border-0 cursor-pointer underline">Remove</button>
                        </div>
                      }
                    </div>

                    <div class="md:col-span-3">
                      <label for="cfgSubheadline" class="block text-xs font-medium mb-1">Hero Subheadline *</label>
                      <textarea id="cfgSubheadline" pTextarea rows="2" name="heroSubheadline" [(ngModel)]="configForm.heroSubheadline" class="w-full"></textarea>
                    </div>

                    <div>
                      <label for="cfgPrimaryCta" class="block text-xs font-medium mb-1">Primary CTA Label</label>
                      <input id="cfgPrimaryCta" pInputText name="heroCtaText" [(ngModel)]="configForm.heroCtaText" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgPrimaryCtaUrl" class="block text-xs font-medium mb-1">Primary CTA URL</label>
                      <input id="cfgPrimaryCtaUrl" pInputText name="heroCtaUrl" [(ngModel)]="configForm.heroCtaUrl" class="w-full" />
                    </div>
                    <div class="grid grid-cols-2 gap-2">
                      <div>
                        <label for="cfgSecCta" class="block text-xs font-medium mb-1">Secondary CTA</label>
                        <input id="cfgSecCta" pInputText name="secondaryCtaText" [(ngModel)]="configForm.secondaryCtaText" class="w-full" />
                      </div>
                      <div>
                        <label for="cfgSecCtaUrl" class="block text-xs font-medium mb-1">Secondary URL</label>
                        <input id="cfgSecCtaUrl" pInputText name="secondaryCtaUrl" [(ngModel)]="configForm.secondaryCtaUrl" class="w-full" />
                      </div>
                    </div>

                    <div>
                      <label for="cfgPrimaryColor" class="block text-xs font-medium mb-1">Primary Navy / Header Color</label>
                      <div class="flex items-center gap-2">
                        <input aria-label="Primary color picker" type="color" name="primaryColorPicker" [(ngModel)]="configForm.primaryColor" class="w-9 h-9 rounded border border-[var(--border-subtle)] cursor-pointer p-0.5 bg-transparent" />
                        <input id="cfgPrimaryColor" pInputText name="primaryColor" [(ngModel)]="configForm.primaryColor" class="w-full font-mono-code" />
                      </div>
                    </div>
                    <div>
                      <label for="cfgSecondaryColor" class="block text-xs font-medium mb-1">Secondary / Crimson Accent</label>
                      <div class="flex items-center gap-2">
                        <input aria-label="Secondary color picker" type="color" name="secondaryColorPicker" [(ngModel)]="configForm.secondaryColor" class="w-9 h-9 rounded border border-[var(--border-subtle)] cursor-pointer p-0.5 bg-transparent" />
                        <input id="cfgSecondaryColor" pInputText name="secondaryColor" [(ngModel)]="configForm.secondaryColor" class="w-full font-mono-code" />
                      </div>
                    </div>
                    <div>
                      <label for="cfgAccentColor" class="block text-xs font-medium mb-1">Gold / Highlight Color</label>
                      <div class="flex items-center gap-2">
                        <input aria-label="Accent color picker" type="color" name="accentColorPicker" [(ngModel)]="configForm.accentColor" class="w-9 h-9 rounded border border-[var(--border-subtle)] cursor-pointer p-0.5 bg-transparent" />
                        <input id="cfgAccentColor" pInputText name="accentColor" [(ngModel)]="configForm.accentColor" class="w-full font-mono-code" />
                      </div>
                    </div>
                  </div>
                </div>

                <!-- Masthead Highlights, Deadlines & Quick Pills -->
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                  <div class="border-b border-[var(--border-subtle)] pb-3">
                    <h3 class="text-sm font-bold m-0">Top Bar, Masthead Alerts &amp; Quick Pills</h3>
                    <p class="text-xs text-[var(--text-muted)] m-0 mt-0.5">Controls the registration deadline strip, affiliation badges, feedback link, and masthead action buttons.</p>
                  </div>

                  <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                    <div class="flex items-center gap-3 pt-2">
                      <p-toggleswitch inputId="cfgBannerSwitch" name="showAdmissionsBanner" [(ngModel)]="configForm.showAdmissionsBanner" />
                      <label for="cfgBannerSwitch" class="text-xs font-medium">Show Admissions Masthead Alert</label>
                    </div>
                    <div>
                      <label for="cfgBannerText" class="block text-xs font-medium mb-1">Admissions Banner Message</label>
                      <input id="cfgBannerText" pInputText name="admissionsBannerText" [(ngModel)]="configForm.admissionsBannerText" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgRegAlert" class="block text-xs font-medium mb-1">Registration Deadline Pill Text</label>
                      <input id="cfgRegAlert" pInputText name="registrationAlertText" [(ngModel)]="portalMetaForm.registrationAlertText" placeholder="e.g. Admissions Open 2026-27 • Apply Before 30 June" class="w-full" />
                    </div>

                    <div class="md:col-span-2">
                      <label for="cfgAffilBadges" class="block text-xs font-medium mb-1">Affiliation / Approval Badges (comma-separated)</label>
                      <input id="cfgAffilBadges" pInputText name="affiliationBadgesInput" [(ngModel)]="affiliationBadgesInput" placeholder="AICTE Approved, NAAC A+ Accredited, NBA Programs" class="w-full" />
                    </div>
                    <div class="grid grid-cols-2 gap-2">
                      <div>
                        <label for="cfgFeedbackLbl" class="block text-xs font-medium mb-1">Top Bar Link Label</label>
                        <input id="cfgFeedbackLbl" pInputText name="feedbackPortalLabel" [(ngModel)]="portalMetaForm.feedbackPortalLabel" placeholder="Feedback Portal" class="w-full" />
                      </div>
                      <div>
                        <label for="cfgFeedbackUrl" class="block text-xs font-medium mb-1">Top Bar Link URL</label>
                        <input id="cfgFeedbackUrl" pInputText name="feedbackPortalUrl" [(ngModel)]="portalMetaForm.feedbackPortalUrl" placeholder="https://..." class="w-full" />
                      </div>
                    </div>
                  </div>

                  <!-- Quick Action Pills Builder -->
                  <div class="pt-3 border-t border-[var(--border-subtle)] space-y-2.5">
                    <div class="flex items-center justify-between gap-2">
                      <span class="text-xs font-semibold">Masthead Quick Circulars &amp; Action Pills ({{ portalMetaForm.quickPills.length }}/6)</span>
                      <p-button
                        type="button"
                        label="Add Quick Pill"
                        icon="pi pi-plus"
                        size="small"
                        severity="secondary"
                        [outlined]="true"
                        [disabled]="portalMetaForm.quickPills.length >= 6"
                        (onClick)="addQuickPill()"
                      />
                    </div>
                    @if (portalMetaForm.quickPills.length > 0) {
                      <div class="space-y-2">
                        @for (pill of portalMetaForm.quickPills; track $index; let i = $index) {
                          <div class="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-subtle)] p-2.5">
                            <div class="sm:col-span-4">
                              <input pInputText [attr.aria-label]="'Quick pill label ' + (i + 1)" [name]="'pillLabel' + i" [(ngModel)]="pill.label" placeholder="Pill label (e.g. Exam Schedule)" class="w-full" />
                            </div>
                            <div class="sm:col-span-5">
                              <input pInputText [attr.aria-label]="'Quick pill URL ' + (i + 1)" [name]="'pillUrl' + i" [(ngModel)]="pill.url" placeholder="#notices or /admissions/portal/slug" class="w-full" />
                            </div>
                            <div class="sm:col-span-2">
                              <select [attr.aria-label]="'Quick pill color ' + (i + 1)" [name]="'pillAccent' + i" [(ngModel)]="pill.accent" class="w-full px-2.5 py-2 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-card)] text-xs">
                                <option value="crimson">Crimson</option>
                                <option value="navy">Navy</option>
                                <option value="gold">Gold</option>
                              </select>
                            </div>
                            <div class="sm:col-span-1 flex justify-end">
                              <p-button type="button" icon="pi pi-trash" size="small" severity="danger" [text]="true" (onClick)="removeQuickPill(i)" />
                            </div>
                          </div>
                        }
                      </div>
                    }
                  </div>
                </div>

                <!-- About, Vision, Mission & Leadership Desk -->
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                  <div class="border-b border-[var(--border-subtle)] pb-3">
                    <h3 class="text-sm font-bold m-0">About College, Vision, Mission &amp; Leadership Desk</h3>
                  </div>

                  <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                    <div class="md:col-span-3">
                      <label for="cfgAbout" class="block text-xs font-medium mb-1">About College *</label>
                      <textarea id="cfgAbout" pTextarea rows="3" name="aboutSummary" [(ngModel)]="configForm.aboutSummary" class="w-full"></textarea>
                    </div>
                    <div>
                      <label for="cfgVision" class="block text-xs font-medium mb-1">Vision Statement *</label>
                      <textarea id="cfgVision" pTextarea rows="2" name="visionStatement" [(ngModel)]="configForm.visionStatement" class="w-full"></textarea>
                    </div>
                    <div class="md:col-span-2">
                      <label for="cfgMission" class="block text-xs font-medium mb-1">Mission Statement *</label>
                      <textarea id="cfgMission" pTextarea rows="2" name="missionStatement" [(ngModel)]="configForm.missionStatement" class="w-full"></textarea>
                    </div>

                    <div>
                      <label for="cfgPrincipalName" class="block text-xs font-medium mb-1">Principal / Director Name</label>
                      <input id="cfgPrincipalName" pInputText name="principalName" [(ngModel)]="configForm.principalName" class="w-full" />
                    </div>
                    <div class="md:col-span-2">
                      <label for="cfgPrincipalMsg" class="block text-xs font-medium mb-1">Principal / Director Message</label>
                      <textarea id="cfgPrincipalMsg" pTextarea rows="2" name="principalMessage" [(ngModel)]="configForm.principalMessage" class="w-full"></textarea>
                    </div>

                    <div>
                      <label for="cfgChairmanName" class="block text-xs font-medium mb-1">Chairman / Patron Name</label>
                      <input id="cfgChairmanName" pInputText name="chairmanName" [(ngModel)]="portalMetaForm.chairmanName" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgChairmanTitle" class="block text-xs font-medium mb-1">Chairman Desk Title</label>
                      <input id="cfgChairmanTitle" pInputText name="chairmanTitle" [(ngModel)]="portalMetaForm.chairmanTitle" placeholder="Chairman's Message" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgChairmanMsg" class="block text-xs font-medium mb-1">Chairman / Patron Message</label>
                      <textarea id="cfgChairmanMsg" pTextarea rows="2" name="chairmanMessage" [(ngModel)]="portalMetaForm.chairmanMessage" class="w-full"></textarea>
                    </div>
                  </div>
                </div>

                <!-- Social Links & Contact Overrides -->
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                  <div class="border-b border-[var(--border-subtle)] pb-3">
                    <h3 class="text-sm font-bold m-0">Floating Social Bar, Footer &amp; Contact Overrides</h3>
                    <p class="text-xs text-[var(--text-muted)] m-0 mt-0.5">Populates the floating left social strip and footer social icons automatically (leave blank to hide a platform).</p>
                  </div>

                  <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
                    <div>
                      <label for="socFb" class="block text-xs font-medium mb-1">Facebook URL</label>
                      <input id="socFb" pInputText name="socFacebook" [(ngModel)]="portalMetaForm.social.facebook" placeholder="https://facebook.com/..." class="w-full" />
                    </div>
                    <div>
                      <label for="socIg" class="block text-xs font-medium mb-1">Instagram URL</label>
                      <input id="socIg" pInputText name="socInstagram" [(ngModel)]="portalMetaForm.social.instagram" placeholder="https://instagram.com/..." class="w-full" />
                    </div>
                    <div>
                      <label for="socLi" class="block text-xs font-medium mb-1">LinkedIn URL</label>
                      <input id="socLi" pInputText name="socLinkedin" [(ngModel)]="portalMetaForm.social.linkedin" placeholder="https://linkedin.com/school/..." class="w-full" />
                    </div>
                    <div>
                      <label for="socYt" class="block text-xs font-medium mb-1">YouTube URL</label>
                      <input id="socYt" pInputText name="socYoutube" [(ngModel)]="portalMetaForm.social.youtube" placeholder="https://youtube.com/@..." class="w-full" />
                    </div>
                    <div>
                      <label for="socTw" class="block text-xs font-medium mb-1">X / Twitter URL</label>
                      <input id="socTw" pInputText name="socTwitter" [(ngModel)]="portalMetaForm.social.twitter" placeholder="https://x.com/..." class="w-full" />
                    </div>
                    <div>
                      <label for="socWa" class="block text-xs font-medium mb-1">WhatsApp Helpdesk URL</label>
                      <input id="socWa" pInputText name="socWhatsapp" [(ngModel)]="portalMetaForm.social.whatsapp" placeholder="https://wa.me/..." class="w-full" />
                    </div>

                    <div class="sm:col-span-2 lg:col-span-3">
                      <label for="cfgFooterAbout" class="block text-xs font-medium mb-1">Footer About Summary</label>
                      <input id="cfgFooterAbout" pInputText name="footerAboutText" [(ngModel)]="configForm.footerAboutText" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgContactAddr" class="block text-xs font-medium mb-1">Contact Address Override</label>
                      <input id="cfgContactAddr" pInputText name="contactAddressOverride" [(ngModel)]="configForm.contactAddressOverride" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgContactEmail" class="block text-xs font-medium mb-1">Contact Email Override</label>
                      <input id="cfgContactEmail" pInputText name="contactEmailOverride" [(ngModel)]="configForm.contactEmailOverride" class="w-full" />
                    </div>
                    <div>
                      <label for="cfgContactPhone" class="block text-xs font-medium mb-1">Contact Phone Override</label>
                      <input id="cfgContactPhone" pInputText name="contactPhoneOverride" [(ngModel)]="configForm.contactPhoneOverride" class="w-full" />
                    </div>
                  </div>
                </div>

                <div class="flex justify-end">
                  <p-button type="submit" label="Save Branding, Masthead &amp; Site Settings" icon="pi pi-save" [loading]="savingConfig()" [disabled]="!canManage()" />
                </div>
              </form>
            </p-tabpanel>

            <!-- PAGES & WORKFLOW -->
            <p-tabpanel value="pages">
              <div class="pt-4 space-y-4">
                <div class="flex justify-between items-center">
                  <div class="text-xs text-[var(--text-muted)]">Draft &rarr; InReview &rarr; Published &rarr; Archived editorial workflow</div>
                  <p-button label="New Page" icon="pi pi-plus" size="small" [disabled]="!canManage()" (onClick)="openPageDialog()" />
                </div>

                @if (pages().length === 0) {
                  <app-empty-state title="No custom pages yet" description="Create About, Governing Body, Research, Hostel Rules, or Mandatory Disclosure subpages." />
                } @else {
                  <div class="space-y-3">
                    @for (pg of pages(); track pg.id) {
                      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
                        <div class="flex items-center gap-3 min-w-0">
                          @if (pg.heroImageUrl) {
                            <img [src]="pg.heroImageUrl" [alt]="pg.title" class="w-16 h-12 rounded-lg object-cover border border-[var(--border-subtle)] shrink-0" />
                          }
                          <div class="space-y-1 min-w-0">
                            <div class="flex items-center gap-2 flex-wrap">
                              <span class="font-semibold text-sm">{{ pg.title }}</span>
                              <span class="text-xs font-mono-code text-[var(--text-muted)]">/p/{{ pg.slug }}</span>
                              <app-status-badge [label]="pg.status" [tone]="statusTone(pg.status)" />
                            </div>
                            <div class="text-xs text-[var(--text-secondary)] truncate max-w-xl">{{ pg.summary }}</div>
                          </div>
                        </div>
                        <div class="flex flex-wrap items-center gap-1.5">
                          @if (canManage()) {
                            <p-button label="Edit" size="small" severity="secondary" [outlined]="true" (onClick)="openPageDialog(pg)" />
                            @if (pg.status === 'Draft') {
                              <p-button label="Submit Review" size="small" severity="info" [outlined]="true" (onClick)="transitionPage(pg.id, 'SubmitForReview')" />
                            }
                          }
                          @if (canPublish()) {
                            @if (pg.status !== 'Published') {
                              <p-button label="Publish" size="small" severity="success" (onClick)="transitionPage(pg.id, 'Publish')" />
                            } @else {
                              <p-button label="Archive" size="small" severity="warn" [outlined]="true" (onClick)="transitionPage(pg.id, 'Archive')" />
                            }
                            @if (pg.status === 'InReview') {
                              <p-button label="Return Draft" size="small" severity="secondary" [text]="true" (onClick)="transitionPage(pg.id, 'RejectToDraft')" />
                            }
                          }
                          @if (canManage()) {
                            <p-button icon="pi pi-trash" size="small" severity="danger" [text]="true" (onClick)="deletePage(pg.id)" />
                          }
                        </div>
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <!-- POSTS, NEWS, EVENTS & ANNOUNCEMENTS -->
            <p-tabpanel value="content">
              <div class="pt-4 space-y-4">
                <div class="flex flex-wrap justify-between items-center gap-2">
                  <select
                    aria-label="Filter content type"
                    class="px-3 py-1.5 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-card)] text-xs"
                    [(ngModel)]="contentTypeFilter"
                  >
                    <option value="">All Content Types</option>
                    <option value="News">News</option>
                    <option value="Event">Events</option>
                    <option value="Announcement">Announcements</option>
                  </select>
                  <p-button label="Create Post / Story / Event" icon="pi pi-plus" size="small" [disabled]="!canManage()" (onClick)="openContentDialog()" />
                </div>

                @if (filteredContent().length === 0) {
                  <app-empty-state title="No posts, news, events, or announcements" description="Create campus updates with cover photos and run them through review and publishing." />
                } @else {
                  <div class="space-y-3">
                    @for (item of filteredContent(); track item.id) {
                      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
                        <div class="flex items-center gap-3 max-w-2xl min-w-0">
                          @if (item.coverImageUrl) {
                            <img [src]="item.coverImageUrl" [alt]="item.title" class="w-16 h-12 rounded-lg object-cover border border-[var(--border-subtle)] shrink-0" />
                          }
                          <div class="space-y-1 min-w-0">
                            <div class="flex items-center gap-2 flex-wrap">
                              <span class="px-2 py-0.5 rounded bg-[var(--surface-subtle)] text-[10px] font-semibold">{{ item.contentType }}</span>
                              @if (item.isFeatured) {
                                <span class="px-2 py-0.5 rounded bg-amber-500/20 text-amber-800 dark:text-amber-300 text-[10px] font-bold">Featured</span>
                              }
                              <span class="font-semibold text-sm">{{ item.title }}</span>
                              <app-status-badge [label]="item.status" [tone]="statusTone(item.status)" />
                            </div>
                            <div class="text-xs text-[var(--text-secondary)] truncate">{{ item.summary }}</div>
                          </div>
                        </div>
                        <div class="flex flex-wrap items-center gap-1.5">
                          @if (canManage()) {
                            <p-button label="Edit" size="small" severity="secondary" [outlined]="true" (onClick)="openContentDialog(item)" />
                            @if (item.status === 'Draft') {
                              <p-button label="Submit Review" size="small" severity="info" [outlined]="true" (onClick)="transitionContent(item.id, 'SubmitForReview')" />
                            }
                          }
                          @if (canPublish()) {
                            @if (item.status !== 'Published') {
                              <p-button label="Publish" size="small" severity="success" (onClick)="transitionContent(item.id, 'Publish')" />
                            } @else {
                              <p-button label="Archive" size="small" severity="warn" [outlined]="true" (onClick)="transitionContent(item.id, 'Archive')" />
                            }
                          }
                          @if (canManage()) {
                            <p-button icon="pi pi-trash" size="small" severity="danger" [text]="true" (onClick)="deleteContent(item.id)" />
                          }
                        </div>
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <!-- NAVIGATION & MEGA-MENU MANAGER -->
            <p-tabpanel value="navigation">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <form (ngSubmit)="saveNavigation()" class="lg:col-span-5 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3 h-fit">
                  <div class="flex items-center justify-between gap-2">
                    <h3 class="text-sm font-bold m-0">{{ editingNavId ? 'Edit Navigation Item' : 'Add Navigation / Mega-Menu Link' }}</h3>
                    @if (editingNavId) {
                      <p-button type="button" label="Cancel Edit" size="small" severity="secondary" [text]="true" (onClick)="resetNavForm()" />
                    }
                  </div>

                  <div class="grid grid-cols-2 gap-3">
                    <div>
                      <label for="navLoc" class="block text-xs font-medium mb-1">Location</label>
                      <select id="navLoc" name="navLocation" [(ngModel)]="navForm.location" class="w-full px-3 py-2 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-ground)] text-xs">
                        <option value="Header">Header</option>
                        <option value="Footer">Footer</option>
                      </select>
                    </div>
                    <div>
                      <label for="navGroup" class="block text-xs font-medium mb-1">Mega-Menu / Footer Group</label>
                      <input id="navGroup" pInputText name="navSectionGroup" [(ngModel)]="navForm.sectionGroup" placeholder="Primary or Know Us" class="w-full" />
                    </div>
                  </div>

                  <div class="flex flex-wrap gap-1">
                    @for (grp of navGroupPresets; track grp) {
                      <button
                        type="button"
                        (click)="navForm.sectionGroup = grp"
                        class="px-2 py-0.5 rounded text-[10px] border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] cursor-pointer"
                      >
                        {{ grp }}
                      </button>
                    }
                  </div>

                  <div>
                    <label for="navLabel" class="block text-xs font-medium mb-1">Label *</label>
                    <input id="navLabel" pInputText name="navLabel" [(ngModel)]="navForm.label" placeholder="e.g. Mission & Vision" class="w-full" />
                  </div>
                  <div>
                    <label for="navUrl" class="block text-xs font-medium mb-1">URL, Route or #Section *</label>
                    <input id="navUrl" pInputText name="navUrl" [(ngModel)]="navForm.urlOrSlug" placeholder="#about or /site/slug/p/mission" class="w-full" />
                  </div>
                  <div class="grid grid-cols-3 gap-3 items-center pt-1">
                    <div>
                      <label for="navOrder" class="block text-xs font-medium mb-1">Order</label>
                      <input id="navOrder" pInputText type="number" name="navOrder" [(ngModel)]="navForm.displayOrder" class="w-full" />
                    </div>
                    <div class="flex items-center gap-2 pt-5">
                      <p-toggleswitch inputId="navExt" name="navExternal" [(ngModel)]="navForm.isExternal" />
                      <label for="navExt" class="text-xs">External</label>
                    </div>
                    <div class="flex items-center gap-2 pt-5">
                      <p-toggleswitch inputId="navNewTab" name="navNewTab" [(ngModel)]="navForm.openInNewTab" />
                      <label for="navNewTab" class="text-xs">New Tab</label>
                    </div>
                  </div>
                  <div class="flex items-center gap-2">
                    <p-toggleswitch inputId="navVis" name="navVisible" [(ngModel)]="navForm.isVisible" />
                    <label for="navVis" class="text-xs">Visible on public portal</label>
                  </div>
                  <p-button type="submit" [label]="editingNavId ? 'Update Menu Item' : 'Add Menu Item'" [icon]="editingNavId ? 'pi pi-save' : 'pi pi-plus'" size="small" [disabled]="!canManage()" />
                </form>

                <div class="lg:col-span-7 space-y-2">
                  @if (navItems().length === 0) {
                    <app-empty-state title="No custom menu items" description="The public navbar automatically shows default anchors until you add custom single links or grouped mega-menus here." />
                  } @else {
                    @for (nav of navItems(); track nav.id) {
                      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-3 flex items-center justify-between gap-3 text-xs">
                        <div class="flex flex-wrap items-center gap-2 min-w-0">
                          <span class="px-2 py-0.5 rounded bg-[var(--surface-subtle)] font-semibold">{{ nav.location }}</span>
                          @if (nav.sectionGroup) {
                            <span class="px-2 py-0.5 rounded bg-blue-500/15 text-blue-700 dark:text-blue-300 font-semibold">{{ nav.sectionGroup }}</span>
                          }
                          <span class="font-semibold">{{ nav.label }}</span>
                          <span class="font-mono-code text-[var(--text-muted)] truncate">{{ nav.urlOrSlug }}</span>
                        </div>
                        <div class="flex items-center gap-1 shrink-0">
                          <p-button icon="pi pi-pencil" size="small" severity="secondary" [text]="true" [disabled]="!canManage()" (onClick)="editNav(nav)" />
                          <p-button icon="pi pi-trash" size="small" severity="danger" [text]="true" [disabled]="!canManage()" (onClick)="deleteNav(nav.id)" />
                        </div>
                      </div>
                    }
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- GALLERY & VISUAL ASSETS -->
            <p-tabpanel value="media">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <div class="lg:col-span-5 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3 h-fit">
                  <h3 class="text-sm font-bold m-0">Upload Hero Banner, Logo, Portrait or Gallery Item</h3>
                  <div>
                    <label for="medType" class="block text-xs font-medium mb-1">Media Type</label>
                    <select id="medType" name="medType" [(ngModel)]="mediaForm.mediaType" class="w-full px-3 py-2 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-ground)] text-xs">
                      <option value="Photo">Photo</option>
                      <option value="Video">Video</option>
                    </select>
                  </div>
                  <div>
                    <label for="medTitle" class="block text-xs font-medium mb-1">Title / Slide Headline *</label>
                    <input id="medTitle" pInputText name="medTitle" [(ngModel)]="mediaForm.title" class="w-full" />
                  </div>
                  <div>
                    <label for="medAlbum" class="block text-xs font-medium mb-1">Album / Placement Slot</label>
                    <input id="medAlbum" pInputText name="medAlbum" [(ngModel)]="mediaForm.albumName" class="w-full" />
                    <div class="flex flex-wrap gap-1 mt-1.5">
                      @for (preset of albumPresets; track preset.value) {
                        <button
                          type="button"
                          [title]="preset.hint"
                          (click)="mediaForm.albumName = preset.value"
                          class="px-2 py-0.5 rounded text-[10px] border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] cursor-pointer"
                        >
                          {{ preset.label }}
                        </button>
                      }
                    </div>
                  </div>
                  <div>
                    <label for="medDesc" class="block text-xs font-medium mb-1">Caption / Slide Subheadline</label>
                    <input id="medDesc" pInputText name="medDescription" [(ngModel)]="mediaForm.description" class="w-full" />
                  </div>
                  <div class="grid grid-cols-2 gap-3 items-center">
                    <div>
                      <label for="medOrder" class="block text-xs font-medium mb-1">Order</label>
                      <input id="medOrder" pInputText type="number" name="medOrder" [(ngModel)]="mediaForm.displayOrder" class="w-full" />
                    </div>
                    <div class="flex items-center gap-2 pt-5">
                      <p-toggleswitch inputId="medFeatured" name="medFeatured" [(ngModel)]="mediaForm.isFeatured" />
                      <label for="medFeatured" class="text-xs">Featured</label>
                    </div>
                  </div>
                  @if (mediaForm.mediaType === 'Photo') {
                    <div>
                      <label for="medFile" class="block text-xs font-medium mb-1">Upload Image (.png/.jpg/.webp)</label>
                      <input id="medFile" type="file" accept="image/*" (change)="onPhotoFileSelected($event)" class="text-xs w-full" />
                    </div>
                  }
                  <div>
                    <label for="medUrl" class="block text-xs font-medium mb-1">{{ mediaForm.mediaType === 'Video' ? 'Video URL *' : 'Or External Photo URL' }}</label>
                    <input id="medUrl" pInputText name="medUrl" [(ngModel)]="mediaForm.mediaUrl" class="w-full" />
                  </div>
                  <p-button label="Save Media Asset" icon="pi pi-upload" size="small" [disabled]="!canManage()" (onClick)="saveMedia()" />
                </div>

                <div class="lg:col-span-7 grid grid-cols-1 sm:grid-cols-2 gap-3 content-start">
                  @for (m of mediaItems(); track m.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] overflow-hidden flex flex-col justify-between text-xs">
                      @if (m.mediaType === 'Photo' && resolveMediaThumbSrc(m); as thumb) {
                        <img [src]="thumb" [alt]="m.altText || m.title" class="w-full h-32 object-cover bg-[var(--surface-subtle)]" />
                      }
                      <div class="p-4 space-y-1.5 flex-1">
                        <div class="flex items-center justify-between text-[var(--text-muted)]">
                          <span class="font-semibold">{{ m.mediaType }} &bull; {{ m.albumName }}</span>
                          <app-status-badge [label]="m.isPublished ? 'Published' : 'Hidden'" [tone]="m.isPublished ? 'success' : 'neutral'" />
                        </div>
                        <div class="font-semibold text-sm">{{ m.title }}</div>
                        @if (m.description) {
                          <div class="text-[11px] text-[var(--text-secondary)] line-clamp-2">{{ m.description }}</div>
                        }
                        @if (m.fileName) {
                          <div class="font-mono-code text-[11px] text-[var(--text-muted)] truncate">{{ m.fileName }}</div>
                        }
                      </div>
                      <div class="px-4 pb-3 flex justify-end">
                        <p-button icon="pi pi-trash" size="small" severity="danger" [text]="true" [disabled]="!canManage()" (onClick)="deleteMedia(m.id)" />
                      </div>
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- DOWNLOAD CENTER -->
            <p-tabpanel value="downloads">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <div class="lg:col-span-5 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3 h-fit">
                  <h3 class="text-sm font-bold m-0">Upload or Link Download Resource</h3>
                  <div>
                    <label for="dlTitle" class="block text-xs font-medium mb-1">Resource Title *</label>
                    <input id="dlTitle" pInputText name="dlTitle" [(ngModel)]="downloadForm.title" class="w-full" />
                  </div>
                  <div>
                    <label for="dlCat" class="block text-xs font-medium mb-1">Category *</label>
                    <input id="dlCat" pInputText name="dlCat" [(ngModel)]="downloadForm.category" class="w-full" />
                    <div class="flex flex-wrap gap-1 mt-1.5">
                      @for (cat of downloadCategories; track cat) {
                        <button
                          type="button"
                          (click)="downloadForm.category = cat"
                          class="px-2 py-0.5 rounded text-[10px] border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] cursor-pointer"
                        >
                          {{ cat }}
                        </button>
                      }
                    </div>
                  </div>
                  <div>
                    <label for="dlDesc" class="block text-xs font-medium mb-1">Description</label>
                    <input id="dlDesc" pInputText name="dlDesc" [(ngModel)]="downloadForm.description" class="w-full" />
                  </div>
                  <div>
                    <label for="dlFile" class="block text-xs font-medium mb-1">Upload File (.pdf/.docx/.xlsx)</label>
                    <input id="dlFile" type="file" (change)="onDownloadFileSelected($event)" class="text-xs w-full" />
                  </div>
                  <div>
                    <label for="dlExt" class="block text-xs font-medium mb-1">Or External Document URL</label>
                    <input id="dlExt" pInputText name="dlExt" [(ngModel)]="downloadForm.externalUrl" class="w-full" />
                  </div>
                  <p-button label="Publish to Download Center" icon="pi pi-cloud-upload" size="small" [disabled]="!canManage()" (onClick)="saveDownload()" />
                </div>

                <div class="lg:col-span-7 space-y-2">
                  @for (dl of downloads(); track dl.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex items-center justify-between gap-3 text-xs">
                      <div>
                        <div class="font-semibold text-sm">{{ dl.title }}</div>
                        <div class="text-[var(--text-muted)]">{{ dl.category }} &bull; {{ dl.fileName }} &bull; {{ dl.downloadCount }} downloads</div>
                      </div>
                      <p-button icon="pi pi-trash" size="small" severity="danger" [text]="true" [disabled]="!canManage()" (onClick)="deleteDownload(dl.id)" />
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- SEO & SITEMAP -->
            <p-tabpanel value="seo">
              <div class="pt-4 space-y-5">
                <form (ngSubmit)="saveConfig()" class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div>
                    <label for="seoTpl" class="block text-xs font-medium mb-1">SEO Title Template</label>
                    <input id="seoTpl" pInputText name="seoTitleTemplate" [(ngModel)]="configForm.seoTitleTemplate" class="w-full" />
                  </div>
                  <div>
                    <label for="seoCanonical" class="block text-xs font-medium mb-1">Canonical Base URL</label>
                    <input id="seoCanonical" pInputText name="canonicalBaseUrl" [(ngModel)]="configForm.canonicalBaseUrl" class="w-full" />
                  </div>
                  <div class="md:col-span-2">
                    <label for="seoDesc" class="block text-xs font-medium mb-1">Meta Description</label>
                    <textarea id="seoDesc" pTextarea rows="2" name="metaDescription" [(ngModel)]="configForm.metaDescription" class="w-full"></textarea>
                  </div>
                  <div>
                    <label for="seoKeys" class="block text-xs font-medium mb-1">Meta Keywords</label>
                    <input id="seoKeys" pInputText name="metaKeywords" [(ngModel)]="configForm.metaKeywords" class="w-full" />
                  </div>
                  <div class="flex items-center gap-3 pt-5">
                    <p-toggleswitch inputId="seoRobots" name="robotsIndex" [(ngModel)]="configForm.robotsIndex" />
                    <label for="seoRobots" class="text-xs font-medium">Allow Search Engine Indexing (robots)</label>
                  </div>
                  <div class="md:col-span-2 flex justify-end">
                    <p-button type="submit" label="Save SEO Metadata" icon="pi pi-save" size="small" [disabled]="!canManage()" />
                  </div>
                </form>

                @if (sitemap(); as sm) {
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                    <div class="flex items-center justify-between flex-wrap gap-2">
                      <div>
                        <h3 class="text-sm font-semibold m-0">Generated XML Sitemap Entries ({{ sm.entries.length }})</h3>
                        <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ sm.sitemapEndpoint }}</div>
                      </div>
                      <a [href]="api.getSitemapXmlUrl(sm.collegeSlug)" target="_blank" rel="noopener noreferrer" class="no-underline">
                        <p-button label="View Raw sitemap.xml" icon="pi pi-code" size="small" severity="secondary" [outlined]="true" />
                      </a>
                    </div>
                    <div class="space-y-1.5 text-xs">
                      @for (entry of sm.entries; track entry.loc) {
                        <div class="flex flex-wrap items-center justify-between gap-2 py-1.5 border-b border-[var(--border-subtle)]/60">
                          <span class="font-mono-code">{{ entry.loc }}</span>
                          <span class="text-[var(--text-muted)]">{{ entry.changeFreq }} &bull; Priority {{ entry.priority }}</span>
                        </div>
                      }
                    </div>
                  </div>
                }
              </div>
            </p-tabpanel>

            <!-- CONTACT SUBMISSIONS -->
            <p-tabpanel value="contacts">
              <div class="pt-4 space-y-3">
                @if (contacts().length === 0) {
                  <app-empty-state title="No website contact submissions yet" description="Inquiries submitted from the public college website Contact form arrive here." />
                } @else {
                  @for (c of contacts(); track c.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-start justify-between gap-4">
                      <div class="space-y-1 max-w-3xl">
                        <div class="flex items-center gap-2 flex-wrap">
                          <span class="font-semibold text-sm">{{ c.subject }}</span>
                          <app-status-badge [label]="c.status" [tone]="contactTone(c.status)" />
                        </div>
                        <div class="text-xs text-[var(--text-muted)]">From {{ c.fullName }} ({{ c.email }}) &bull; {{ c.createdAtUtc | date: 'medium' }}</div>
                        <p class="text-xs text-[var(--text-secondary)] m-0 pt-1">{{ c.message }}</p>
                        @if (c.responseNotes) {
                          <div class="text-xs text-emerald-600 dark:text-emerald-400 pt-1">Staff Note: {{ c.responseNotes }}</div>
                        }
                      </div>
                      @if (canManage()) {
                        <div class="flex items-center gap-1.5">
                          <p-button label="In Progress" size="small" severity="info" [outlined]="true" (onClick)="updateContactStatus(c, 'InProgress')" />
                          <p-button label="Resolve" size="small" severity="success" (onClick)="updateContactStatus(c, 'Resolved')" />
                        </div>
                      }
                    </div>
                  }
                }
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <!-- PAGE DIALOG -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [visible]="pageDialogOpen()" (visibleChange)="pageDialogOpen.set($event)" header="Website Page &amp; SEO" [modal]="true" [style]="{ width: 'min(94vw, 46rem)' }">
        <div class="space-y-3 text-xs">
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label for="pgTitle" class="block font-medium mb-1">Page Title *</label>
              <input id="pgTitle" pInputText [(ngModel)]="pageForm.title" (ngModelChange)="onPageTitleChange($event)" class="w-full" />
            </div>
            <div>
              <label for="pgSlug" class="block font-medium mb-1">URL Slug *</label>
              <input id="pgSlug" pInputText [(ngModel)]="pageForm.slug" class="w-full font-mono-code" />
            </div>
          </div>
          <div>
            <label for="pgSummary" class="block font-medium mb-1">Summary *</label>
            <input id="pgSummary" pInputText [(ngModel)]="pageForm.summary" class="w-full" />
          </div>
          <div>
            <label for="pgHeroImg" class="block font-medium mb-1">Hero Banner Image URL or Upload</label>
            <div class="flex items-center gap-2">
              <input id="pgHeroImg" pInputText [(ngModel)]="pageForm.heroImageUrl" placeholder="https://... or /api/..." class="w-full" />
              <label
                for="pgHeroFile"
                class="px-2.5 py-2 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] text-xs font-semibold cursor-pointer shrink-0 whitespace-nowrap"
              >
                {{ uploadingPageImage() ? 'Uploading...' : 'Upload Image' }}
              </label>
              <input id="pgHeroFile" type="file" accept="image/*" (change)="uploadPageImageFile($event)" class="hidden" />
            </div>
            @if (pageForm.heroImageUrl) {
              <img [src]="pageForm.heroImageUrl" alt="Page hero preview" class="mt-2 h-20 w-36 object-cover rounded-lg border border-[var(--border-subtle)]" />
            }
          </div>
          <div>
            <label for="pgBody" class="block font-medium mb-1">Page Content *</label>
            <textarea id="pgBody" pTextarea rows="5" [(ngModel)]="pageForm.bodyMarkdown" class="w-full"></textarea>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label for="pgMetaTitle" class="block font-medium mb-1">SEO Meta Title</label>
              <input id="pgMetaTitle" pInputText [(ngModel)]="pageForm.metaTitle" class="w-full" />
            </div>
            <div>
              <label for="pgMetaDesc" class="block font-medium mb-1">SEO Meta Description</label>
              <input id="pgMetaDesc" pInputText [(ngModel)]="pageForm.metaDescription" class="w-full" />
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <p-button label="Cancel" severity="secondary" [outlined]="true" size="small" (onClick)="pageDialogOpen.set(false)" />
            <p-button label="Save Draft" icon="pi pi-save" size="small" severity="secondary" [outlined]="true" (onClick)="savePage(false)" />
            @if (canPublish()) {
              <p-button label="Save &amp; Publish" icon="pi pi-globe" size="small" severity="success" (onClick)="savePage(true)" />
            }
          </div>
        </div>
      </p-dialog>

      <!-- CONTENT / POST DIALOG -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [visible]="contentDialogOpen()" (visibleChange)="contentDialogOpen.set($event)" header="Post, News, Event or Announcement" [modal]="true" [style]="{ width: 'min(94vw, 48rem)' }">
        <div class="space-y-3 text-xs">
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label for="cntType" class="block font-medium mb-1">Type *</label>
              <select id="cntType" [(ngModel)]="contentForm.contentType" class="w-full px-3 py-2 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-ground)]">
                <option value="News">News / Campus Post</option>
                <option value="Event">Event</option>
                <option value="Announcement">Announcement / Notice</option>
              </select>
            </div>
            <div>
              <label for="cntTitle" class="block font-medium mb-1">Title *</label>
              <input id="cntTitle" pInputText [(ngModel)]="contentForm.title" (ngModelChange)="onContentTitleChange($event)" class="w-full" />
            </div>
            <div>
              <label for="cntSlug" class="block font-medium mb-1">Slug *</label>
              <input id="cntSlug" pInputText [(ngModel)]="contentForm.slug" class="w-full font-mono-code" />
            </div>
          </div>
          <div>
            <label for="cntSum" class="block font-medium mb-1">Summary *</label>
            <input id="cntSum" pInputText [(ngModel)]="contentForm.summary" class="w-full" />
          </div>
          <div>
            <label for="cntCoverImg" class="block font-medium mb-1">Cover Image URL or Upload</label>
            <div class="flex items-center gap-2">
              <input id="cntCoverImg" pInputText [(ngModel)]="contentForm.coverImageUrl" placeholder="https://... or /api/..." class="w-full" />
              <label
                for="cntCoverFile"
                class="px-2.5 py-2 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] text-xs font-semibold cursor-pointer shrink-0 whitespace-nowrap"
              >
                {{ uploadingContentImage() ? 'Uploading...' : 'Upload Photo' }}
              </label>
              <input id="cntCoverFile" type="file" accept="image/*" (change)="uploadContentImageFile($event)" class="hidden" />
            </div>
            @if (contentForm.coverImageUrl) {
              <div class="mt-2 flex items-center gap-2">
                <img [src]="contentForm.coverImageUrl" alt="Post cover preview" class="h-20 w-36 object-cover rounded-lg border border-[var(--border-subtle)]" />
                <button type="button" (click)="contentForm.coverImageUrl = ''" class="text-[11px] text-rose-600 bg-transparent border-0 cursor-pointer underline">Remove</button>
              </div>
            }
          </div>
          <div>
            <label for="cntBody" class="block font-medium mb-1">Article / Post Body *</label>
            <textarea id="cntBody" pTextarea rows="5" [(ngModel)]="contentForm.bodyMarkdown" class="w-full"></textarea>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-3 items-center">
            <div>
              <label for="cntTag" class="block font-medium mb-1">Category Tag</label>
              <input id="cntTag" pInputText [(ngModel)]="contentForm.categoryTag" placeholder="Achievements, Workshop..." class="w-full" />
            </div>
            <div>
              <label for="cntLoc" class="block font-medium mb-1">Event Venue (if event)</label>
              <input id="cntLoc" pInputText [(ngModel)]="contentForm.eventLocation" class="w-full" />
            </div>
            <div class="flex items-center gap-2 pt-5">
              <p-toggleswitch inputId="cntFeatured" [(ngModel)]="contentForm.isFeatured" />
              <label for="cntFeatured" class="font-medium">Feature on Home Portal</label>
            </div>
          </div>
          @if (contentForm.contentType === 'Event') {
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label for="cntStart" class="block font-medium mb-1">Event Start Date &amp; Time</label>
                <input id="cntStart" pInputText type="datetime-local" [(ngModel)]="contentForm.eventStartLocal" class="w-full" />
              </div>
              <div>
                <label for="cntEnd" class="block font-medium mb-1">Event End Date &amp; Time</label>
                <input id="cntEnd" pInputText type="datetime-local" [(ngModel)]="contentForm.eventEndLocal" class="w-full" />
              </div>
            </div>
          }
          <div class="flex justify-end gap-2 pt-2">
            <p-button label="Cancel" severity="secondary" [outlined]="true" size="small" (onClick)="contentDialogOpen.set(false)" />
            <p-button label="Save Draft" icon="pi pi-save" size="small" severity="secondary" [outlined]="true" (onClick)="saveContent(false)" />
            @if (canPublish()) {
              <p-button label="Save &amp; Publish" icon="pi pi-globe" size="small" severity="success" (onClick)="saveContent(true)" />
            }
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class WebsiteCmsPage implements OnInit {
  protected readonly api = inject(WebsiteApiService);
  protected readonly collegeContext = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(NotificationService);

  protected readonly loading = signal(true);
  protected readonly savingConfig = signal(false);
  protected readonly publishingSite = signal(false);
  protected readonly uploadingHeroImage = signal(false);
  protected readonly uploadingPageImage = signal(false);
  protected readonly uploadingContentImage = signal(false);
  protected readonly error = signal<{ title: string; detail: string; traceId?: string } | null>(null);

  protected readonly overview = signal<WebsiteCmsOverviewDto | null>(null);
  protected readonly navItems = signal<WebsiteNavigationItemDto[]>([]);
  protected readonly pages = signal<WebsitePageDto[]>([]);
  protected readonly contentItems = signal<WebsiteContentItemDto[]>([]);
  protected readonly mediaItems = signal<WebsiteMediaItemDto[]>([]);
  protected readonly downloads = signal<WebsiteDownloadItemDto[]>([]);
  protected readonly contacts = signal<WebsiteContactSubmissionDto[]>([]);
  protected readonly sitemap = signal<WebsiteSitemapPreviewDto | null>(null);

  protected readonly colorPresets = [
    { label: 'Navy & Crimson', primary: '#002147', secondary: '#b50000', accent: '#eab308' },
    { label: 'Royal Blue', primary: '#1e3a8a', secondary: '#0284c7', accent: '#059669' },
    { label: 'Emerald', primary: '#064e3b', secondary: '#0f766e', accent: '#d97706' }
  ];

  protected readonly navGroupPresets = [
    'Primary',
    'Know Us',
    'Academics',
    'Admissions',
    'Campus Life',
    'IQAC & Disclosures',
    'Student Corner'
  ];

  protected readonly albumPresets = WEBSITE_ALBUM_PRESETS;
  protected readonly downloadCategories = [
    'Prospectus & Forms',
    'Circulars & Notices',
    'Mandatory Disclosures',
    'Academic Calendar',
    'Examination Rules'
  ];

  protected contentTypeFilter = '';
  protected readonly filteredContent = computed(() =>
    this.contentTypeFilter
      ? this.contentItems().filter((c) => c.contentType === this.contentTypeFilter)
      : this.contentItems()
  );

  protected readonly canManage = computed(() => this.auth.hasPermission('website.manage'));
  protected readonly canPublish = computed(() => this.auth.hasPermission('website.publish'));

  protected configForm = {
    siteTitle: '',
    tagline: '',
    heroBadge: '',
    heroHeadline: '',
    heroSubheadline: '',
    heroCtaText: '',
    heroCtaUrl: '',
    secondaryCtaText: '',
    secondaryCtaUrl: '',
    heroImageUrl: '',
    aboutSummary: '',
    visionStatement: '',
    missionStatement: '',
    principalName: '',
    principalMessage: '',
    primaryColor: '#002147',
    secondaryColor: '#b50000',
    accentColor: '#eab308',
    fontFamily: 'Inter',
    showAdmissionsBanner: true,
    admissionsBannerText: '',
    footerAboutText: '',
    contactAddressOverride: '',
    contactEmailOverride: '',
    contactPhoneOverride: '',
    socialLinksJson: '[]',
    seoTitleTemplate: '{page} • {site}',
    metaDescription: '',
    metaKeywords: '',
    ogImageUrl: '',
    canonicalBaseUrl: '',
    robotsIndex: true
  };

  protected portalMetaForm: PortalInstitutionalMeta = createEmptyPortalMeta();
  protected affiliationBadgesInput = '';

  protected editingNavId: string | null = null;
  protected navForm = {
    location: 'Header' as WebsiteNavLocation,
    label: '',
    urlOrSlug: '',
    isExternal: false,
    openInNewTab: false,
    displayOrder: 10,
    isVisible: true,
    sectionGroup: 'Primary'
  };

  protected readonly pageDialogOpen = signal(false);
  protected editingPageId: string | null = null;
  protected pageForm = {
    slug: '',
    title: '',
    summary: '',
    bodyMarkdown: '',
    heroImageUrl: '',
    templateKey: 'standard',
    displayOrder: 1,
    metaTitle: '',
    metaDescription: '',
    metaKeywords: ''
  };

  protected readonly contentDialogOpen = signal(false);
  protected editingContentId: string | null = null;
  protected contentForm = {
    contentType: 'News' as WebsiteContentType,
    slug: '',
    title: '',
    summary: '',
    bodyMarkdown: '',
    categoryTag: '',
    coverImageUrl: '',
    eventLocation: '',
    eventStartLocal: '',
    eventEndLocal: '',
    isFeatured: false
  };

  protected mediaForm = {
    mediaType: 'Photo' as WebsiteMediaType,
    title: '',
    albumName: 'Campus Life',
    altText: '',
    mediaUrl: '',
    description: '',
    displayOrder: 1,
    isFeatured: false
  };
  private selectedPhotoFile: File | null = null;

  protected downloadForm = {
    title: '',
    category: 'Prospectus & Forms',
    externalUrl: '',
    description: ''
  };
  private selectedDownloadFile: File | null = null;

  ngOnInit(): void {
    void this.loadAll();
  }

  protected async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      await this.collegeContext.ensureInitialized();
      const collegeId = this.collegeContext.selectedCollegeId();
      const [ov, nav, pgs, cnt, med, dls, ctc, sm] = await Promise.all([
        firstValueFrom(this.api.getOverview(collegeId)),
        firstValueFrom(this.api.getNavigation(collegeId)),
        firstValueFrom(this.api.getPages(collegeId)),
        firstValueFrom(this.api.getContent(collegeId)),
        firstValueFrom(this.api.getMedia(collegeId)),
        firstValueFrom(this.api.getDownloads(collegeId)),
        firstValueFrom(this.api.getContacts(collegeId)),
        firstValueFrom(this.api.getSitemapPreview(collegeId))
      ]);
      this.overview.set(ov);
      this.navItems.set(nav);
      this.pages.set(pgs);
      this.contentItems.set(cnt);
      this.mediaItems.set(med);
      this.downloads.set(dls);
      this.contacts.set(ctc);
      this.sitemap.set(sm);

      const c = ov.config;
      this.configForm = {
        siteTitle: c.siteTitle,
        tagline: c.tagline,
        heroBadge: c.heroBadge,
        heroHeadline: c.heroHeadline,
        heroSubheadline: c.heroSubheadline,
        heroCtaText: c.heroCtaText,
        heroCtaUrl: c.heroCtaUrl,
        secondaryCtaText: c.secondaryCtaText,
        secondaryCtaUrl: c.secondaryCtaUrl,
        heroImageUrl: c.heroImageUrl ?? '',
        aboutSummary: c.aboutSummary,
        visionStatement: c.visionStatement,
        missionStatement: c.missionStatement,
        principalName: c.principalName ?? '',
        principalMessage: c.principalMessage ?? '',
        primaryColor: c.primaryColor,
        secondaryColor: c.secondaryColor,
        accentColor: c.accentColor,
        fontFamily: c.fontFamily,
        showAdmissionsBanner: c.showAdmissionsBanner,
        admissionsBannerText: c.admissionsBannerText ?? '',
        footerAboutText: c.footerAboutText ?? '',
        contactAddressOverride: c.contactAddressOverride ?? '',
        contactEmailOverride: c.contactEmailOverride ?? '',
        contactPhoneOverride: c.contactPhoneOverride ?? '',
        socialLinksJson: c.socialLinksJson,
        seoTitleTemplate: c.seoTitleTemplate,
        metaDescription: c.metaDescription,
        metaKeywords: c.metaKeywords,
        ogImageUrl: c.ogImageUrl ?? '',
        canonicalBaseUrl: c.canonicalBaseUrl ?? '',
        robotsIndex: c.robotsIndex
      };

      this.portalMetaForm = parsePortalMeta(c.socialLinksJson);
      this.affiliationBadgesInput = this.portalMetaForm.affiliationBadges.join(', ');
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected applyColorPreset(pal: { primary: string; secondary: string; accent: string }): void {
    this.configForm.primaryColor = pal.primary;
    this.configForm.secondaryColor = pal.secondary;
    this.configForm.accentColor = pal.accent;
  }

  protected addQuickPill(): void {
    if (this.portalMetaForm.quickPills.length >= 6) return;
    const next: PortalQuickPill = { label: '', url: '#notices', accent: 'crimson' };
    this.portalMetaForm.quickPills = [...this.portalMetaForm.quickPills, next];
  }

  protected removeQuickPill(index: number): void {
    this.portalMetaForm.quickPills = this.portalMetaForm.quickPills.filter((_, i) => i !== index);
  }

  protected async saveConfig(): Promise<void> {
    this.savingConfig.set(true);
    try {
      this.portalMetaForm.affiliationBadges = this.affiliationBadgesInput
        .split(',')
        .map((x) => x.trim())
        .filter((x) => x.length > 0);
      const serializedMeta = serializePortalMeta(this.portalMetaForm);

      await firstValueFrom(
        this.api.updateConfig({
          collegeId: this.collegeContext.selectedCollegeId(),
          ...this.configForm,
          socialLinksJson: serializedMeta,
          heroImageUrl: this.configForm.heroImageUrl || null,
          principalName: this.configForm.principalName || null,
          principalMessage: this.configForm.principalMessage || null,
          admissionsBannerText: this.configForm.admissionsBannerText || null,
          footerAboutText: this.configForm.footerAboutText || null,
          contactAddressOverride: this.configForm.contactAddressOverride || null,
          contactEmailOverride: this.configForm.contactEmailOverride || null,
          contactPhoneOverride: this.configForm.contactPhoneOverride || null,
          ogImageUrl: this.configForm.ogImageUrl || null,
          canonicalBaseUrl: this.configForm.canonicalBaseUrl || null
        })
      );
      this.toast.success('Settings saved', 'College portal branding, masthead, socials & SEO updated.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Save failed', parseApiError(err).detail);
    } finally {
      this.savingConfig.set(false);
    }
  }

  protected async uploadHeroImageFile(event: Event): Promise<void> {
    await this.handleInlineImageUpload(event, WEBSITE_SYSTEM_ALBUMS.POST_COVERS, 'Hero Banner', this.uploadingHeroImage, (url) => {
      this.configForm.heroImageUrl = url;
    });
  }

  protected async uploadPageImageFile(event: Event): Promise<void> {
    const title = this.pageForm.title.trim() || 'Page Hero';
    await this.handleInlineImageUpload(event, WEBSITE_SYSTEM_ALBUMS.POST_COVERS, title, this.uploadingPageImage, (url) => {
      this.pageForm.heroImageUrl = url;
    });
  }

  protected async uploadContentImageFile(event: Event): Promise<void> {
    const title = this.contentForm.title.trim() || 'Post Cover';
    await this.handleInlineImageUpload(event, WEBSITE_SYSTEM_ALBUMS.POST_COVERS, title, this.uploadingContentImage, (url) => {
      this.contentForm.coverImageUrl = url;
    });
  }

  private async handleInlineImageUpload(
    event: Event,
    albumName: string,
    title: string,
    busySignal: ReturnType<typeof signal<boolean>>,
    onUrl: (url: string) => void
  ): Promise<void> {
    const input = event.target as HTMLInputElement | null;
    const file = input?.files?.[0];
    if (!file) return;

    const collegeId = this.collegeContext.selectedCollegeId();
    const slug = this.overview()?.config.collegeSlug;
    if (!slug) {
      this.toast.error('Upload unavailable', 'Active college slug could not be determined.');
      return;
    }

    busySignal.set(true);
    try {
      const fd = new FormData();
      if (collegeId) fd.append('collegeId', collegeId);
      fd.append('title', title);
      fd.append('albumName', albumName);
      fd.append('altText', title);
      fd.append('displayOrder', '1');
      fd.append('isFeatured', 'false');
      fd.append('isPublished', 'true');
      fd.append('file', file);
      const uploaded = await firstValueFrom(this.api.uploadPhotoMedia(fd));
      const publicUrl = this.api.getPublicMediaFileUrl(slug, uploaded.id);
      onUrl(publicUrl);
      this.toast.success('Image uploaded', 'Image bound cleanly and ready to save.');
    } catch (err) {
      this.toast.error('Upload failed', parseApiError(err).detail);
    } finally {
      busySignal.set(false);
      if (input) input.value = '';
    }
  }

  protected async toggleSitePublished(publish: boolean): Promise<void> {
    this.publishingSite.set(true);
    try {
      await firstValueFrom(this.api.setSitePublished(this.collegeContext.selectedCollegeId(), publish));
      this.toast.success(publish ? 'Website Published' : 'Website Unpublished', publish ? 'The public website is now live.' : 'The public website is hidden.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Publish action failed', parseApiError(err).detail);
    } finally {
      this.publishingSite.set(false);
    }
  }

  protected editNav(nav: WebsiteNavigationItemDto): void {
    this.editingNavId = nav.id;
    this.navForm = {
      location: nav.location,
      label: nav.label,
      urlOrSlug: nav.urlOrSlug,
      isExternal: nav.isExternal,
      openInNewTab: nav.openInNewTab,
      displayOrder: nav.displayOrder,
      isVisible: nav.isVisible,
      sectionGroup: nav.sectionGroup || 'Primary'
    };
  }

  protected resetNavForm(): void {
    this.editingNavId = null;
    this.navForm = {
      location: 'Header',
      label: '',
      urlOrSlug: '',
      isExternal: false,
      openInNewTab: false,
      displayOrder: 10,
      isVisible: true,
      sectionGroup: 'Primary'
    };
  }

  protected async saveNavigation(): Promise<void> {
    try {
      const payload = {
        collegeId: this.collegeContext.selectedCollegeId(),
        ...this.navForm,
        sectionGroup: this.navForm.sectionGroup?.trim() || null
      };
      if (this.editingNavId) {
        await firstValueFrom(this.api.updateNavigation(this.editingNavId, payload));
        this.toast.success('Navigation updated', 'Menu item changes saved.');
      } else {
        await firstValueFrom(this.api.createNavigation(payload));
        this.toast.success('Navigation added', 'Menu item saved.');
      }
      this.resetNavForm();
      await this.loadAll();
    } catch (err) {
      this.toast.error('Navigation error', parseApiError(err).detail);
    }
  }

  protected async deleteNav(id: string): Promise<void> {
    try {
      await firstValueFrom(this.api.deleteNavigation(id, this.collegeContext.selectedCollegeId()));
      await this.loadAll();
    } catch (err) {
      this.toast.error('Delete failed', parseApiError(err).detail);
    }
  }

  protected openPageDialog(existing?: WebsitePageDto): void {
    this.editingPageId = existing?.id ?? null;
    this.pageForm = existing
      ? {
          slug: existing.slug,
          title: existing.title,
          summary: existing.summary,
          bodyMarkdown: existing.bodyMarkdown,
          heroImageUrl: existing.heroImageUrl ?? '',
          templateKey: existing.templateKey,
          displayOrder: existing.displayOrder,
          metaTitle: existing.metaTitle ?? '',
          metaDescription: existing.metaDescription ?? '',
          metaKeywords: existing.metaKeywords ?? ''
        }
      : { slug: '', title: '', summary: '', bodyMarkdown: '', heroImageUrl: '', templateKey: 'standard', displayOrder: 1, metaTitle: '', metaDescription: '', metaKeywords: '' };
    this.pageDialogOpen.set(true);
  }

  protected onPageTitleChange(title: string): void {
    if (!this.editingPageId && !this.pageForm.slug) {
      this.pageForm.slug = this.toSlug(title);
    }
  }

  protected async savePage(publishImmediately: boolean): Promise<void> {
    const collegeId = this.collegeContext.selectedCollegeId();
    try {
      const payload = {
        collegeId,
        ...this.pageForm,
        heroImageUrl: this.pageForm.heroImageUrl || null,
        metaTitle: this.pageForm.metaTitle || null,
        metaDescription: this.pageForm.metaDescription || null,
        metaKeywords: this.pageForm.metaKeywords || null
      };
      const saved = this.editingPageId
        ? await firstValueFrom(this.api.updatePage(this.editingPageId, payload))
        : await firstValueFrom(this.api.createPage(payload));

      if (publishImmediately && saved.status !== 'Published') {
        await firstValueFrom(this.api.transitionPageWorkflow(saved.id, { collegeId, action: 'Publish' }));
      }

      this.pageDialogOpen.set(false);
      this.toast.success(
        publishImmediately ? 'Page published' : 'Page saved',
        publishImmediately ? 'Page is now live on the college portal.' : 'Page draft updated.'
      );
      await this.loadAll();
    } catch (err) {
      this.toast.error('Page error', parseApiError(err).detail);
    }
  }

  protected async transitionPage(id: string, action: 'SubmitForReview' | 'Publish' | 'RejectToDraft' | 'Archive'): Promise<void> {
    try {
      await firstValueFrom(this.api.transitionPageWorkflow(id, { collegeId: this.collegeContext.selectedCollegeId(), action }));
      this.toast.success('Workflow updated', `Action ${action} applied.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Workflow error', parseApiError(err).detail);
    }
  }

  protected async deletePage(id: string): Promise<void> {
    try {
      await firstValueFrom(this.api.deletePage(id, this.collegeContext.selectedCollegeId()));
      await this.loadAll();
    } catch (err) {
      this.toast.error('Delete failed', parseApiError(err).detail);
    }
  }

  protected openContentDialog(existing?: WebsiteContentItemDto): void {
    this.editingContentId = existing?.id ?? null;
    this.contentForm = existing
      ? {
          contentType: existing.contentType,
          slug: existing.slug,
          title: existing.title,
          summary: existing.summary,
          bodyMarkdown: existing.bodyMarkdown,
          categoryTag: existing.categoryTag ?? '',
          coverImageUrl: existing.coverImageUrl ?? '',
          eventLocation: existing.eventLocation ?? '',
          eventStartLocal: this.toLocalDateTimeInput(existing.eventStartUtc),
          eventEndLocal: this.toLocalDateTimeInput(existing.eventEndUtc),
          isFeatured: existing.isFeatured
        }
      : {
          contentType: 'News',
          slug: '',
          title: '',
          summary: '',
          bodyMarkdown: '',
          categoryTag: '',
          coverImageUrl: '',
          eventLocation: '',
          eventStartLocal: '',
          eventEndLocal: '',
          isFeatured: false
        };
    this.contentDialogOpen.set(true);
  }

  protected onContentTitleChange(title: string): void {
    if (!this.editingContentId && !this.contentForm.slug) {
      this.contentForm.slug = this.toSlug(title);
    }
  }

  protected async saveContent(publishImmediately: boolean): Promise<void> {
    const collegeId = this.collegeContext.selectedCollegeId();
    try {
      const payload = {
        collegeId,
        contentType: this.contentForm.contentType,
        slug: this.contentForm.slug,
        title: this.contentForm.title,
        summary: this.contentForm.summary,
        bodyMarkdown: this.contentForm.bodyMarkdown,
        categoryTag: this.contentForm.categoryTag || null,
        coverImageUrl: this.contentForm.coverImageUrl || null,
        eventLocation: this.contentForm.eventLocation || null,
        eventStartUtc: this.contentForm.eventStartLocal ? new Date(this.contentForm.eventStartLocal).toISOString() : null,
        eventEndUtc: this.contentForm.eventEndLocal ? new Date(this.contentForm.eventEndLocal).toISOString() : null,
        isFeatured: this.contentForm.isFeatured
      };

      const saved = this.editingContentId
        ? await firstValueFrom(this.api.updateContent(this.editingContentId, payload))
        : await firstValueFrom(this.api.createContent(payload));

      if (publishImmediately && saved.status !== 'Published') {
        await firstValueFrom(this.api.transitionContentWorkflow(saved.id, { collegeId, action: 'Publish' }));
      }

      this.contentDialogOpen.set(false);
      this.toast.success(
        publishImmediately ? 'Post published' : 'Content saved',
        publishImmediately ? 'Post/event is now live on the college portal.' : 'Story/event saved.'
      );
      await this.loadAll();
    } catch (err) {
      this.toast.error('Content error', parseApiError(err).detail);
    }
  }

  protected async transitionContent(id: string, action: 'SubmitForReview' | 'Publish' | 'RejectToDraft' | 'Archive'): Promise<void> {
    try {
      await firstValueFrom(this.api.transitionContentWorkflow(id, { collegeId: this.collegeContext.selectedCollegeId(), action }));
      this.toast.success('Workflow updated', `Action ${action} applied.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Workflow error', parseApiError(err).detail);
    }
  }

  protected async deleteContent(id: string): Promise<void> {
    try {
      await firstValueFrom(this.api.deleteContent(id, this.collegeContext.selectedCollegeId()));
      await this.loadAll();
    } catch (err) {
      this.toast.error('Delete failed', parseApiError(err).detail);
    }
  }

  protected resolveMediaThumbSrc(media: WebsiteMediaItemDto): string {
    const slug = this.overview()?.config.collegeSlug;
    if (media.hasStoredFile && slug && typeof this.api.getPublicMediaFileUrl === 'function') {
      return this.api.getPublicMediaFileUrl(slug, media.id);
    }
    return media.mediaUrl || '';
  }

  protected onPhotoFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    this.selectedPhotoFile = input?.files?.[0] ?? null;
  }

  protected async saveMedia(): Promise<void> {
    const collegeId = this.collegeContext.selectedCollegeId();
    try {
      if (this.mediaForm.mediaType === 'Photo' && this.selectedPhotoFile) {
        const fd = new FormData();
        if (collegeId) fd.append('collegeId', collegeId);
        fd.append('title', this.mediaForm.title);
        if (this.mediaForm.description) fd.append('description', this.mediaForm.description);
        fd.append('albumName', this.mediaForm.albumName || 'Campus Life');
        fd.append('altText', this.mediaForm.altText || this.mediaForm.title);
        fd.append('displayOrder', String(Math.max(0, Number(this.mediaForm.displayOrder) || 1)));
        fd.append('isFeatured', String(this.mediaForm.isFeatured));
        fd.append('isPublished', 'true');
        fd.append('file', this.selectedPhotoFile);
        await firstValueFrom(this.api.uploadPhotoMedia(fd));
      } else {
        await firstValueFrom(
          this.api.createMedia({
            collegeId,
            mediaType: this.mediaForm.mediaType,
            title: this.mediaForm.title,
            description: this.mediaForm.description || null,
            albumName: this.mediaForm.albumName || 'Campus Life',
            altText: this.mediaForm.altText || this.mediaForm.title,
            mediaUrl: this.mediaForm.mediaUrl || null,
            displayOrder: Math.max(0, Number(this.mediaForm.displayOrder) || 1),
            isFeatured: this.mediaForm.isFeatured,
            isPublished: true
          })
        );
      }
      this.mediaForm.title = '';
      this.mediaForm.mediaUrl = '';
      this.mediaForm.description = '';
      this.mediaForm.altText = '';
      this.selectedPhotoFile = null;
      this.toast.success('Gallery updated', 'Media asset published.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Media error', parseApiError(err).detail);
    }
  }

  protected async deleteMedia(id: string): Promise<void> {
    try {
      await firstValueFrom(this.api.deleteMedia(id, this.collegeContext.selectedCollegeId()));
      await this.loadAll();
    } catch (err) {
      this.toast.error('Delete failed', parseApiError(err).detail);
    }
  }

  protected onDownloadFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    this.selectedDownloadFile = input?.files?.[0] ?? null;
  }

  protected async saveDownload(): Promise<void> {
    const collegeId = this.collegeContext.selectedCollegeId();
    try {
      if (this.selectedDownloadFile) {
        const fd = new FormData();
        if (collegeId) fd.append('collegeId', collegeId);
        fd.append('title', this.downloadForm.title);
        fd.append('category', this.downloadForm.category || 'Prospectus');
        if (this.downloadForm.description) fd.append('description', this.downloadForm.description);
        fd.append('displayOrder', '1');
        fd.append('isPublished', 'true');
        fd.append('file', this.selectedDownloadFile);
        await firstValueFrom(this.api.uploadDownloadFile(fd));
      } else {
        await firstValueFrom(
          this.api.createDownload({
            collegeId,
            title: this.downloadForm.title,
            category: this.downloadForm.category || 'Prospectus',
            description: this.downloadForm.description || null,
            externalUrl: this.downloadForm.externalUrl || null,
            displayOrder: 1,
            isPublished: true
          })
        );
      }
      this.downloadForm.title = '';
      this.downloadForm.externalUrl = '';
      this.downloadForm.description = '';
      this.selectedDownloadFile = null;
      this.toast.success('Download added', 'Resource added to Download Center.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Download error', parseApiError(err).detail);
    }
  }

  protected async deleteDownload(id: string): Promise<void> {
    try {
      await firstValueFrom(this.api.deleteDownload(id, this.collegeContext.selectedCollegeId()));
      await this.loadAll();
    } catch (err) {
      this.toast.error('Delete failed', parseApiError(err).detail);
    }
  }

  protected async updateContactStatus(c: WebsiteContactSubmissionDto, status: ContactInquiryStatus): Promise<void> {
    try {
      await firstValueFrom(
        this.api.updateContact(c.id, {
          collegeId: this.collegeContext.selectedCollegeId(),
          status,
          assignedToEmail: c.assignedToEmail ?? null,
          responseNotes: status === 'Resolved' ? 'Resolved by college administration desk.' : c.responseNotes ?? null
        })
      );
      this.toast.success('Inquiry updated', `Status changed to ${status}.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Inquiry error', parseApiError(err).detail);
    }
  }

  protected statusTone(status: WebsitePublishStatus): 'success' | 'info' | 'warning' | 'neutral' {
    switch (status) {
      case 'Published':
        return 'success';
      case 'InReview':
        return 'info';
      case 'Draft':
        return 'warning';
      default:
        return 'neutral';
    }
  }

  protected contactTone(status: ContactInquiryStatus): 'warning' | 'info' | 'success' | 'neutral' {
    switch (status) {
      case 'New':
        return 'warning';
      case 'InProgress':
        return 'info';
      case 'Resolved':
        return 'success';
      default:
        return 'neutral';
    }
  }

  private toSlug(raw: string): string {
    return raw
      .trim()
      .toLowerCase()
      .replace(/[^a-z0-9-]+/g, '-')
      .replace(/-{2,}/g, '-')
      .replace(/^-+|-+$/g, '')
      .slice(0, 100);
  }

  private toLocalDateTimeInput(iso?: string | null): string {
    if (!iso) return '';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '';
    const pad = (n: number) => String(n).padStart(2, '0');
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
  }
}
