import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { parseApiError } from '@core/http/problem-details.util';
import { SaasApiService } from '@core/saas/saas-api.service';
import { BillingCycle, SubscriptionPlan } from '@core/saas/saas.models';
import { SAAS_FEATURES, SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import { SaasPlatformApiService } from '@core/saas-platform/saas-platform-api.service';
import {
  PlatformAnnouncementDto,
  SaasSupportTicketDto,
  SaasTicketCategory,
  SaasTicketPriority,
  SubscriptionInvoiceDto,
  TenantApiKeyDto,
  TenantCustomDomainDto,
  TenantIntegrationDto,
  TenantMeteringSummaryDto,
  TenantOnboardingTaskDto,
  TenantWebhookDeliveryDto,
  TenantWebhookDto,
  TenantWhiteLabelProfileDto
} from '@core/saas-platform/saas-platform.models';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-saas-commercial-hub-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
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
        eyebrow="Commercial & Developer Hub"
        title="Subscription, Billing, Custom Domains & API Access"
        description="Manage plan upgrades/downgrades with quota protection, invoices, usage metering, onboarding automation, white-label branding, webhooks, and API keys."
      >
        <div actions class="flex items-center gap-2">
          <p-button label="Automate Onboarding" icon="pi pi-bolt" size="small" severity="secondary" [outlined]="true" (onClick)="runAutomation()" />
          <p-button label="Refresh" icon="pi pi-refresh" size="small" severity="secondary" [outlined]="true" (onClick)="loadAll()" />
        </div>
      </app-page-header>

      <!-- Active Announcements for Tenant Plan -->
      @if (announcements().length > 0) {
        <div class="space-y-2">
          @for (ann of announcements(); track ann.id) {
            <div class="rounded-xl border border-indigo-500/30 bg-indigo-500/10 p-3.5 flex items-center justify-between gap-3 text-xs">
              <div>
                <span class="font-semibold">{{ ann.title }}:</span> {{ ann.message }}
              </div>
              <app-status-badge [label]="ann.severity" tone="info" />
            </div>
          }
        </div>
      }

      <!-- College Scope -->
      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3 text-xs">
        <div>
          <span class="font-semibold">Tenant Commercial Workspace:</span> {{ collegeContext.selectedCollegeName() }}
        </div>
        @if (collegeContext.isPlatformScope() && collegeContext.colleges().length > 0) {
          <select
            aria-label="Select college tenant"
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
      } @else {
        <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
          <app-metric-card
            label="Subscription Invoices"
            [value]="invoices().length.toString()"
            hint="Auto-proration & renewals"
            icon="pi pi-receipt"
            badgeTone="info"
          />
          <app-metric-card
            label="Custom Domains"
            [value]="domains().length.toString()"
            hint="DNS TXT verification & SSL"
            icon="pi pi-globe"
            badgeTone="success"
          />
          <app-metric-card
            label="Active Webhooks"
            [value]="webhooks().length.toString()"
            hint="HMAC-SHA256 signed events"
            icon="pi pi-share-alt"
            badgeTone="neutral"
          />
          <app-metric-card
            label="Tenant API Keys"
            [value]="apiKeys().length.toString()"
            hint="Scoped programmatic access"
            icon="pi pi-key"
            badgeTone="warning"
          />
        </div>

        <p-tabs value="plans">
          <p-tablist>
            <p-tab value="plans">Plan & Invoices ({{ invoices().length }})</p-tab>
            <p-tab value="metering">Usage & Onboarding</p-tab>
            @if (entitlements.hasAnyFeature([features.CUSTOM_DOMAIN, features.WHITE_LABEL_BRANDING])) {
              <p-tab value="branding">Domains & White-Label</p-tab>
            }
            @if (entitlements.hasFeature(features.CONFIGURABLE_INTEGRATIONS)) {
              <p-tab value="integrations">Integrations ({{ integrations().length }})</p-tab>
            }
            @if (entitlements.hasFeature(features.WEBHOOKS)) {
              <p-tab value="webhooks">Webhooks ({{ webhooks().length }})</p-tab>
            }
            @if (entitlements.hasFeature(features.API_ACCESS)) {
              <p-tab value="apikeys">API Keys ({{ apiKeys().length }})</p-tab>
            }
            <p-tab value="support">Support & Offboarding</p-tab>
          </p-tablist>

          <p-tabpanels>
            <!-- PLANS, RENEWALS & INVOICES -->
            <p-tabpanel value="plans">
              <div class="pt-4 space-y-6">
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <h3 class="text-sm font-semibold m-0">Upgrade / Downgrade Subscription Plan (Backend Quota Protected)</h3>
                    <p-button label="Renew Current Subscription" icon="pi pi-sync" size="small" severity="success" (onClick)="renewNow()" />
                  </div>
                  <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                    @for (p of plans(); track p.id) {
                      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-subtle)] p-4 flex flex-col justify-between gap-3 text-xs">
                        <div>
                          <div class="font-bold text-sm">{{ p.name }} ({{ p.code }})</div>
                          <div class="text-[var(--text-muted)] mt-0.5">{{ p.currencyCode }} {{ p.monthlyPrice }}/mo • {{ p.trialDays }}d trial</div>
                          <div class="text-[var(--text-secondary)] mt-2">Limits: {{ p.maxStudents }} students • {{ p.maxUsers }} users • {{ p.maxCampuses }} campuses</div>
                        </div>
                        <p-button label="Switch to {{ p.name }}" size="small" (onClick)="changePlan(p.id)" />
                      </div>
                    }
                  </div>
                </div>

                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <h3 class="text-sm font-semibold m-0">Subscription Invoices</h3>
                  @if (invoices().length === 0) {
                    <app-empty-state title="No subscription invoices yet" description="Run plan changes, renewals, or onboarding automation to generate invoices." />
                  } @else {
                    <div class="space-y-2 text-xs">
                      @for (inv of invoices(); track inv.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex flex-wrap items-center justify-between gap-3">
                          <div>
                            <span class="font-mono-code font-semibold">{{ inv.invoiceNumber }}</span>
                            <span class="ml-2 font-semibold">{{ inv.planNameSnapshot }} ({{ inv.invoiceType }})</span>
                            <span class="ml-2 text-[var(--text-muted)]">{{ inv.currencyCode }} {{ inv.totalAmount | number: '1.2-2' }}</span>
                            @if (inv.prorationCreditAmount > 0) {
                              <span class="ml-2 text-emerald-600">Credit: -{{ inv.prorationCreditAmount | number: '1.2-2' }}</span>
                            }
                          </div>
                          <div class="flex items-center gap-2">
                            <app-status-badge [label]="inv.status" [tone]="inv.status === 'Paid' ? 'success' : 'warning'" />
                            <p-button label="Print Invoice" icon="pi pi-file-pdf" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openSaasSubscriptionInvoice(inv)" />
                            @if (inv.status === 'Issued') {
                              <p-button label="Record Payment" size="small" severity="success" [outlined]="true" (onClick)="payInvoice(inv.id)" />
                            }
                          </div>
                        </div>
                      }
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- USAGE METERING & ONBOARDING -->
            <p-tabpanel value="metering">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-2 gap-6">
                @if (metering(); as m) {
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                    <div class="flex justify-between items-center">
                      <h3 class="text-sm font-semibold m-0">Usage Metering ({{ m.currentPeriodKey }})</h3>
                    </div>
                    <div class="space-y-2 text-xs">
                      @for (pt of m.currentPeriodMetrics; track pt.metricType) {
                        <div class="flex justify-between p-2.5 rounded-lg bg-[var(--surface-subtle)]">
                          <span class="font-medium">{{ pt.metricType }}</span>
                          <span class="font-mono-code font-semibold">{{ pt.totalQuantity }} {{ pt.unit }}</span>
                        </div>
                      }
                    </div>
                  </div>
                }

                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <div class="flex justify-between items-center">
                    <h3 class="text-sm font-semibold m-0">Onboarding Automation Checklist</h3>
                    <p-button label="Run Automation" icon="pi pi-play" size="small" (onClick)="runAutomation()" />
                  </div>
                  @if (onboardingTasks().length === 0) {
                    <app-empty-state title="No onboarding tasks executed yet" description="Click Run Automation to auto-provision academic year, website CMS, billing baseline, and portal branding." />
                  } @else {
                    <div class="space-y-2 text-xs">
                      @for (t of onboardingTasks(); track t.id) {
                        <div class="flex items-center justify-between p-2.5 rounded-lg border border-[var(--border-subtle)]">
                          <div>
                            <div class="font-semibold">{{ t.title }}</div>
                            <div class="text-[var(--text-muted)]">{{ t.notes || t.description }}</div>
                          </div>
                          <app-status-badge [label]="t.status" [tone]="t.status === 'Completed' ? 'success' : 'warning'" />
                        </div>
                      }
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- CUSTOM DOMAINS & WHITE-LABEL -->
            @if (entitlements.hasAnyFeature([features.CUSTOM_DOMAIN, features.WHITE_LABEL_BRANDING])) {
              <p-tabpanel value="branding">
                <div class="pt-4 grid grid-cols-1 lg:grid-cols-2 gap-6">
                  @if (entitlements.hasFeature(features.CUSTOM_DOMAIN)) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                      <h3 class="text-sm font-semibold m-0">Custom Domains (Plan Gated: custom_domain)</h3>
                      <div class="flex gap-2">
                        <input pInputText [(ngModel)]="newDomainName" placeholder="portal.mycollege.edu" class="flex-1" />
                        <p-button label="Add Domain" icon="pi pi-plus" size="small" (onClick)="addDomain()" />
                      </div>
                      @for (d of domains(); track d.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs space-y-1">
                          <div class="flex items-center justify-between">
                            <span class="font-semibold">{{ d.domainName }}</span>
                            <app-status-badge [label]="d.status" [tone]="d.status === 'SslActive' ? 'success' : 'warning'" />
                          </div>
                          <div class="font-mono-code text-[11px] text-[var(--text-muted)]">TXT: {{ d.verificationToken }}</div>
                          @if (d.status !== 'SslActive') {
                            <p-button label="Verify DNS & Activate SSL" size="small" severity="success" [outlined]="true" (onClick)="verifyDomain(d.id)" />
                          }
                        </div>
                      }
                    </div>
                  }

                  @if (entitlements.hasFeature(features.WHITE_LABEL_BRANDING)) {
                    <form (ngSubmit)="saveWhiteLabel()" class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                      <h3 class="text-sm font-semibold m-0">White-Label Portal Branding (Plan Gated: white_label_branding)</h3>
                      <div>
                        <label for="wlBrand" class="block text-xs font-medium mb-1">Brand Display Name</label>
                        <input id="wlBrand" pInputText name="wlBrand" [(ngModel)]="whiteLabelForm.brandDisplayName" class="w-full" />
                      </div>
                      <div>
                        <label for="wlTitle" class="block text-xs font-medium mb-1">Custom Browser Title</label>
                        <input id="wlTitle" pInputText name="wlTitle" [(ngModel)]="whiteLabelForm.customPortalTitle" class="w-full" />
                      </div>
                      <div>
                        <label for="wlEmail" class="block text-xs font-medium mb-1">Custom Email Sender Name</label>
                        <input id="wlEmail" pInputText name="wlEmail" [(ngModel)]="whiteLabelForm.customEmailFromName" class="w-full" />
                      </div>
                      <div class="flex items-center gap-3">
                        <p-toggleswitch inputId="wlHide" name="wlHide" [(ngModel)]="whiteLabelForm.hidePoweredByBadge" />
                        <label for="wlHide" class="text-xs font-medium">Hide Powered-By CollegeERP Footer Badge</label>
                      </div>
                      <p-button type="submit" label="Save White-Label Profile" icon="pi pi-palette" size="small" />
                    </form>
                  }
                </div>
              </p-tabpanel>
            }

            <!-- CONFIGURABLE INTEGRATIONS -->
            @if (entitlements.hasFeature(features.CONFIGURABLE_INTEGRATIONS)) {
              <p-tabpanel value="integrations">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <form (ngSubmit)="saveIntegration()" class="lg:col-span-5 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3 h-fit">
                  <h3 class="text-sm font-semibold m-0">Configure Encrypted Integration (configurable_integrations)</h3>
                  <div>
                    <label for="intKey" class="block text-xs font-medium mb-1">Provider Key *</label>
                    <input id="intKey" pInputText name="intKey" [(ngModel)]="intForm.providerKey" placeholder="stripe / sendgrid / twilio" class="w-full font-mono-code" />
                  </div>
                  <div>
                    <label for="intName" class="block text-xs font-medium mb-1">Display Name *</label>
                    <input id="intName" pInputText name="intName" [(ngModel)]="intForm.displayName" class="w-full" />
                  </div>
                  <div>
                    <label for="intSecret" class="block text-xs font-medium mb-1">API Secret (Protected with DataProtection)</label>
                    <input id="intSecret" pInputText type="password" name="intSecret" [(ngModel)]="intForm.plaintextSecret" class="w-full" />
                  </div>
                  <p-button type="submit" label="Save Integration" icon="pi pi-link" size="small" />
                </form>

                <div class="lg:col-span-7 space-y-2 text-xs">
                  @for (i of integrations(); track i.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex items-center justify-between gap-3">
                      <div>
                        <div class="font-semibold text-sm">{{ i.displayName }} ({{ i.providerKey }})</div>
                        <div class="text-[var(--text-muted)]">{{ i.category }} • Secret: {{ i.secretMaskHint || 'None' }}</div>
                      </div>
                      <p-button label="Verify" size="small" severity="secondary" [outlined]="true" (onClick)="verifyIntegration(i.id)" />
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>
            }

            <!-- WEBHOOKS -->
            @if (entitlements.hasFeature(features.WEBHOOKS)) {
              <p-tabpanel value="webhooks">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <form (ngSubmit)="createWebhook()" class="lg:col-span-5 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3 h-fit">
                  <h3 class="text-sm font-semibold m-0">Register HMAC Webhook (webhooks)</h3>
                  <div>
                    <label for="whName" class="block text-xs font-medium mb-1">Webhook Name *</label>
                    <input id="whName" pInputText name="whName" [(ngModel)]="webhookForm.name" class="w-full" />
                  </div>
                  <div>
                    <label for="whUrl" class="block text-xs font-medium mb-1">HTTPS Endpoint URL *</label>
                    <input id="whUrl" pInputText name="whUrl" [(ngModel)]="webhookForm.targetUrl" placeholder="https://hooks.mycollege.edu/erp" class="w-full" />
                  </div>
                  <div>
                    <label for="whEv" class="block text-xs font-medium mb-1">Subscribed Events (CSV)</label>
                    <input id="whEv" pInputText name="whEv" [(ngModel)]="webhookForm.eventsCsv" class="w-full font-mono-code" />
                  </div>
                  <p-button type="submit" label="Create Webhook" icon="pi pi-plus" size="small" />

                  @if (lastCreatedWebhookSecret()) {
                    <div class="rounded-xl border border-amber-500/30 bg-amber-500/10 p-3 text-xs">
                      <div class="font-semibold">Signing Secret (shown once):</div>
                      <div class="font-mono-code break-all mt-1">{{ lastCreatedWebhookSecret() }}</div>
                    </div>
                  }
                </form>

                <div class="lg:col-span-7 space-y-3 text-xs">
                  @for (w of webhooks(); track w.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
                      <div>
                        <div class="font-semibold text-sm">{{ w.name }}</div>
                        <div class="font-mono-code text-[var(--text-muted)]">{{ w.targetUrl }}</div>
                        <div>Events: {{ w.eventsCsv }} • Prefix: {{ w.secretPrefix }}</div>
                      </div>
                      <p-button label="Dispatch Signed Test" icon="pi pi-send" size="small" (onClick)="testWebhook(w.id)" />
                    </div>
                  }
                  @if (deliveries().length > 0) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                      <div class="font-semibold">Recent Signed Deliveries</div>
                      @for (del of deliveries(); track del.id) {
                        <div class="border-b border-[var(--border-subtle)]/60 pb-1.5 font-mono-code text-[11px]">
                          [{{ del.httpStatusCode }}] {{ del.eventType }} • {{ del.signatureHeader.slice(0, 24) }}...
                        </div>
                      }
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>
            }

            <!-- API ACCESS MANAGEMENT -->
            @if (entitlements.hasFeature(features.API_ACCESS)) {
              <p-tabpanel value="apikeys">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <form (ngSubmit)="createApiKey()" class="lg:col-span-5 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3 h-fit">
                  <h3 class="text-sm font-semibold m-0">Issue Tenant API Key (api_access)</h3>
                  <div>
                    <label for="akName" class="block text-xs font-medium mb-1">Key Name *</label>
                    <input id="akName" pInputText name="akName" [(ngModel)]="apiKeyForm.name" class="w-full" />
                  </div>
                  <div>
                    <label for="akScopes" class="block text-xs font-medium mb-1">Scopes (CSV)</label>
                    <input id="akScopes" pInputText name="akScopes" [(ngModel)]="apiKeyForm.scopesCsv" class="w-full font-mono-code" />
                  </div>
                  <div class="grid grid-cols-2 gap-3">
                    <div>
                      <label for="akRate" class="block text-xs font-medium mb-1">Rate Limit / Min</label>
                      <input id="akRate" pInputText type="number" name="akRate" [(ngModel)]="apiKeyForm.rateLimitPerMinute" class="w-full" />
                    </div>
                    <div>
                      <label for="akExp" class="block text-xs font-medium mb-1">Expires (Days)</label>
                      <input id="akExp" pInputText type="number" name="akExp" [(ngModel)]="apiKeyForm.expiresInDays" class="w-full" />
                    </div>
                  </div>
                  <p-button type="submit" label="Generate API Key" icon="pi pi-key" size="small" />

                  @if (lastCreatedRawKey()) {
                    <div class="rounded-xl border border-amber-500/30 bg-amber-500/10 p-3 text-xs">
                      <div class="font-semibold">Copy API Key Now (stored hashed; never shown again):</div>
                      <div class="font-mono-code break-all mt-1">{{ lastCreatedRawKey() }}</div>
                    </div>
                  }
                </form>

                <div class="lg:col-span-7 space-y-2 text-xs">
                  @for (k of apiKeys(); track k.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex items-center justify-between gap-3">
                      <div>
                        <div class="flex items-center gap-2">
                          <span class="font-semibold text-sm">{{ k.name }}</span>
                          <app-status-badge [label]="k.isRevoked ? 'Revoked' : 'Active'" [tone]="k.isRevoked ? 'danger' : 'success'" />
                        </div>
                        <div class="font-mono-code text-[var(--text-muted)]">{{ k.keyPrefix }}... • Scopes: {{ k.scopesCsv }} • {{ k.rateLimitPerMinute }}/min</div>
                      </div>
                      @if (!k.isRevoked) {
                        <p-button label="Revoke" size="small" severity="danger" [outlined]="true" (onClick)="revokeApiKey(k.id)" />
                      }
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>
            }

            <!-- TENANT SUPPORT & OFFBOARDING -->
            <p-tabpanel value="support">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-2 gap-6">
                <form (ngSubmit)="submitTicket()" class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <h3 class="text-sm font-semibold m-0">Open SaaS Platform Support Ticket</h3>
                  <div>
                    <label for="tktSubj" class="block text-xs font-medium mb-1">Subject *</label>
                    <input id="tktSubj" pInputText name="tktSubj" [(ngModel)]="ticketForm.subject" class="w-full" />
                  </div>
                  <div>
                    <label for="tktMsg" class="block text-xs font-medium mb-1">Details *</label>
                    <textarea id="tktMsg" pTextarea rows="3" name="tktMsg" [(ngModel)]="ticketForm.initialMessage" class="w-full"></textarea>
                  </div>
                  <p-button type="submit" label="Submit Ticket" icon="pi pi-send" size="small" />
                </form>

                <form (ngSubmit)="requestOffboarding()" class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <h3 class="text-sm font-semibold m-0 text-rose-600 dark:text-rose-400">Request Tenant Offboarding & Final Archive</h3>
                  <div>
                    <label for="offReason" class="block text-xs font-medium mb-1">Offboarding Reason *</label>
                    <textarea id="offReason" pTextarea rows="3" name="offReason" [(ngModel)]="offboardReason" class="w-full"></textarea>
                  </div>
                  <p-button type="submit" label="Request Offboarding" icon="pi pi-sign-out" severity="danger" [outlined]="true" size="small" />
                </form>
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }
    </div>
  `
})
export class SaasCommercialHubPage implements OnInit {
  private readonly api = inject(SaasPlatformApiService);
  private readonly saasApi = inject(SaasApiService);
  protected readonly collegeContext = inject(AdminCollegeContextService);
  protected readonly entitlements = inject(SubscriptionEntitlementService);
  private readonly toast = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected readonly features = SAAS_FEATURES;

  protected readonly loading = signal(true);
  protected readonly error = signal<{ title: string; detail: string; traceId?: string } | null>(null);

  protected readonly announcements = signal<PlatformAnnouncementDto[]>([]);
  protected readonly plans = signal<SubscriptionPlan[]>([]);
  protected readonly invoices = signal<SubscriptionInvoiceDto[]>([]);
  protected readonly metering = signal<TenantMeteringSummaryDto | null>(null);
  protected readonly onboardingTasks = signal<TenantOnboardingTaskDto[]>([]);
  protected readonly domains = signal<TenantCustomDomainDto[]>([]);
  protected readonly integrations = signal<TenantIntegrationDto[]>([]);
  protected readonly webhooks = signal<TenantWebhookDto[]>([]);
  protected readonly deliveries = signal<TenantWebhookDeliveryDto[]>([]);
  protected readonly apiKeys = signal<TenantApiKeyDto[]>([]);
  protected readonly tickets = signal<SaasSupportTicketDto[]>([]);

  protected readonly lastCreatedWebhookSecret = signal<string | null>(null);
  protected readonly lastCreatedRawKey = signal<string | null>(null);

  protected newDomainName = '';
  protected offboardReason = '';

  protected whiteLabelForm: Omit<TenantWhiteLabelProfileDto, 'id' | 'collegeId'> = {
    brandDisplayName: '',
    customPortalTitle: '',
    loginBackgroundUrl: null,
    faviconUrl: null,
    hidePoweredByBadge: false,
    customEmailFromName: '',
    customSupportUrl: null,
    customTermsUrl: null,
    customPrivacyUrl: null,
    customCssVariablesJson: '{}'
  };

  protected intForm = {
    providerKey: '',
    category: 'Payments',
    displayName: '',
    isEnabled: true,
    endpointUrl: '',
    settingsJson: '{}',
    plaintextSecret: ''
  };

  protected webhookForm = {
    name: '',
    targetUrl: '',
    eventsCsv: 'student.enrolled,fee.paid',
    isActive: true,
    maxRetries: 3
  };

  protected apiKeyForm = {
    name: '',
    scopesCsv: 'students.read,admissions.read',
    rateLimitPerMinute: 120,
    expiresInDays: 365
  };

  protected ticketForm = {
    subject: '',
    category: 'Technical' as SaasTicketCategory,
    priority: 'Normal' as SaasTicketPriority,
    initialMessage: ''
  };

  ngOnInit(): void {
    void this.loadAll();
  }

  protected async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      await this.collegeContext.ensureInitialized();
      const collegeId = this.collegeContext.selectedCollegeId();

      const [plans, invs, mtr, tasks, doms, wl, ints, hooks, keys, tkt, anns] = await Promise.all([
        firstValueFrom(this.saasApi.getPublicPlans()),
        firstValueFrom(this.api.getInvoices(collegeId)),
        firstValueFrom(this.api.getMetering(collegeId)),
        firstValueFrom(this.api.getOnboardingTasks(collegeId)),
        firstValueFrom(this.api.getDomains(collegeId)),
        firstValueFrom(this.api.getWhiteLabel(collegeId)),
        firstValueFrom(this.api.getIntegrations(collegeId)),
        firstValueFrom(this.api.getWebhooks(collegeId)),
        firstValueFrom(this.api.getApiKeys(collegeId)),
        firstValueFrom(this.api.getSupportTickets(collegeId)),
        firstValueFrom(this.api.getActiveAnnouncements())
      ]);
      this.plans.set(plans);
      this.invoices.set(invs);
      this.metering.set(mtr);
      this.onboardingTasks.set(tasks);
      this.domains.set(doms);
      this.integrations.set(ints);
      this.webhooks.set(hooks);
      this.apiKeys.set(keys);
      this.tickets.set(tkt);
      this.announcements.set(anns);
      this.whiteLabelForm = {
        brandDisplayName: wl.brandDisplayName,
        customPortalTitle: wl.customPortalTitle,
        loginBackgroundUrl: wl.loginBackgroundUrl ?? null,
        faviconUrl: wl.faviconUrl ?? null,
        hidePoweredByBadge: wl.hidePoweredByBadge,
        customEmailFromName: wl.customEmailFromName,
        customSupportUrl: wl.customSupportUrl ?? null,
        customTermsUrl: wl.customTermsUrl ?? null,
        customPrivacyUrl: wl.customPrivacyUrl ?? null,
        customCssVariablesJson: wl.customCssVariablesJson
      };
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected async changePlan(targetPlanId: string): Promise<void> {
    try {
      const res = await firstValueFrom(this.api.changePlan({
        collegeId: this.collegeContext.selectedCollegeId(),
        targetPlanId,
        billingCycle: 'Monthly' as BillingCycle,
        autoRenew: true,
        generateInvoice: true
      }));
      this.toast.success(`Plan ${res.changeType}`, `Switched from ${res.previousPlanCode} to ${res.newPlanCode}.`);
      await this.entitlements.refresh();
      await this.loadAll();
    } catch (err) {
      this.toast.error('Plan change blocked', parseApiError(err).detail);
    }
  }

  protected async renewNow(): Promise<void> {
    try {
      const inv = await firstValueFrom(this.api.renewSubscription({ collegeId: this.collegeContext.selectedCollegeId(), generateInvoice: true }));
      this.toast.success('Subscription renewed', `Invoice ${inv.invoiceNumber} generated.`);
      await this.entitlements.refresh();
      await this.loadAll();
    } catch (err) {
      this.toast.error('Renewal failed', parseApiError(err).detail);
    }
  }

  protected async payInvoice(invoiceId: string): Promise<void> {
    try {
      await firstValueFrom(this.api.markInvoicePaid(invoiceId, this.collegeContext.selectedCollegeId(), `TXN-${Date.now()}`));
      this.toast.success('Invoice paid', 'Payment recorded.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Payment failed', parseApiError(err).detail);
    }
  }

  protected async runAutomation(): Promise<void> {
    try {
      const res = await firstValueFrom(this.api.automateOnboarding(this.collegeContext.selectedCollegeId()));
      this.onboardingTasks.set(res.tasks);
      this.toast.success('Onboarding automated', `${res.tasksCompleted}/${res.totalTasks} tasks verified.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Automation failed', parseApiError(err).detail);
    }
  }

  protected async addDomain(): Promise<void> {
    if (!this.newDomainName.trim()) return;
    try {
      await firstValueFrom(this.api.addDomain({
        collegeId: this.collegeContext.selectedCollegeId(),
        domainName: this.newDomainName,
        verificationMethod: 'DNS_TXT',
        isPrimary: true
      }));
      this.newDomainName = '';
      this.toast.success('Domain added', 'Verify the DNS TXT token to activate SSL.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Custom domain error', parseApiError(err).detail);
    }
  }

  protected async verifyDomain(domainId: string): Promise<void> {
    try {
      await firstValueFrom(this.api.verifyDomain(domainId, this.collegeContext.selectedCollegeId()));
      this.toast.success('Domain verified', 'SSL activated for custom domain.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Verification failed', parseApiError(err).detail);
    }
  }

  protected async saveWhiteLabel(): Promise<void> {
    try {
      await firstValueFrom(this.api.updateWhiteLabel({
        collegeId: this.collegeContext.selectedCollegeId(),
        ...this.whiteLabelForm
      }));
      this.toast.success('White-label updated', 'Tenant white-label profile saved.');
    } catch (err) {
      this.toast.error('White-label error', parseApiError(err).detail);
    }
  }

  protected async saveIntegration(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertIntegration({
        collegeId: this.collegeContext.selectedCollegeId(),
        ...this.intForm
      }));
      this.intForm.plaintextSecret = '';
      this.toast.success('Integration saved', 'Encrypted credentials updated.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Integration failed', parseApiError(err).detail);
    }
  }

  protected async verifyIntegration(id: string): Promise<void> {
    try {
      await firstValueFrom(this.api.verifyIntegration(id, this.collegeContext.selectedCollegeId()));
      this.toast.success('Verified', 'Integration connection verified.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Verification failed', parseApiError(err).detail);
    }
  }

  protected async createWebhook(): Promise<void> {
    try {
      const created = await firstValueFrom(this.api.createWebhook({
        collegeId: this.collegeContext.selectedCollegeId(),
        ...this.webhookForm
      }));
      this.lastCreatedWebhookSecret.set(created.plaintextSigningSecret);
      this.webhookForm.name = '';
      this.webhookForm.targetUrl = '';
      this.toast.success('Webhook registered', 'Copy the signing secret shown below.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Webhook failed', parseApiError(err).detail);
    }
  }

  protected async testWebhook(id: string): Promise<void> {
    try {
      const log = await firstValueFrom(this.api.dispatchWebhookTest(id, {
        collegeId: this.collegeContext.selectedCollegeId(),
        eventType: 'saas.webhook.test',
        payloadJson: ''
      }));
      this.deliveries.set([log, ...this.deliveries()]);
      this.toast.success('Webhook signed & queued', `Signature: ${log.signatureHeader.slice(0, 20)}...`);
    } catch (err) {
      this.toast.error('Webhook test failed', parseApiError(err).detail);
    }
  }

  protected async createApiKey(): Promise<void> {
    try {
      const res = await firstValueFrom(this.api.createApiKey({
        collegeId: this.collegeContext.selectedCollegeId(),
        ...this.apiKeyForm
      }));
      this.lastCreatedRawKey.set(res.rawApiKey);
      this.apiKeyForm.name = '';
      this.toast.success('API Key issued', 'Copy your raw API key now.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('API Key failed', parseApiError(err).detail);
    }
  }

  protected async revokeApiKey(id: string): Promise<void> {
    try {
      await firstValueFrom(this.api.revokeApiKey(id, this.collegeContext.selectedCollegeId(), 'Revoked from Commercial Hub'));
      this.toast.success('API Key revoked', 'Access immediately invalidated.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Revoke failed', parseApiError(err).detail);
    }
  }

  protected async submitTicket(): Promise<void> {
    try {
      await firstValueFrom(this.api.createSupportTicket({
        collegeId: this.collegeContext.selectedCollegeId(),
        ...this.ticketForm
      }));
      this.ticketForm.subject = '';
      this.ticketForm.initialMessage = '';
      this.toast.success('Support ticket opened', 'Platform engineering team notified.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Ticket failed', parseApiError(err).detail);
    }
  }

  protected async requestOffboarding(): Promise<void> {
    if (!this.offboardReason.trim()) return;
    try {
      await firstValueFrom(this.api.createOffboardingRequest({
        collegeId: this.collegeContext.selectedCollegeId(),
        reason: this.offboardReason,
        gracePeriodDays: 14
      }));
      this.offboardReason = '';
      this.toast.success('Offboarding requested', 'Platform Governance will review and execute final export.');
    } catch (err) {
      this.toast.error('Offboarding request failed', parseApiError(err).detail);
    }
  }
}
