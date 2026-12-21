import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { SelectModule } from 'primeng/select';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { SaasApiService } from '@core/saas/saas-api.service';
import { CollegeDetail, CollegeListItem, SaasFeatureDefinition } from '@core/saas/saas.models';
import { SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-feature-management-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    SelectModule,
    PageHeaderComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Entitlements & Feature Gating"
        title="SaaS Feature Management"
        subtitle="Inspect platform feature definitions and apply per-college entitlement overrides."
      >
        @if (selectedDetail() && canManage()) {
          <p-button label="Save Tenant Overrides" icon="pi pi-check" size="small" [loading]="saving()" (onClick)="saveOverrides()" />
        }
      </app-page-header>

      <section class="surface-card p-5 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Target College Tenant</h2>
          <p class="text-xs text-[var(--text-secondary)] m-0">Select a college to inspect its plan entitlements and toggle overrides.</p>
        </div>
        <div class="flex items-center gap-2">
          <label for="featCollegeSelect" class="text-xs text-[var(--text-secondary)]">College:</label>
          <p-select
            inputId="featCollegeSelect"
            [options]="colleges()"
            optionLabel="name"
            optionValue="id"
            [ngModel]="selectedCollegeId()"
            (ngModelChange)="selectCollege($event)"
            placeholder="Choose a college..."
            styleClass="w-72"
          />
        </div>
      </section>

      <section class="surface-card overflow-hidden">
        <div class="px-5 py-4 border-b border-[var(--border-subtle)] flex items-center justify-between">
          <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Platform Feature Catalog ({{ catalog().length }})</h2>
          @if (selectedDetail(); as det) {
            <span class="text-xs text-[var(--text-secondary)]">Showing effective entitlements for <strong>{{ det.name }}</strong></span>
          }
        </div>

        <div class="divide-y divide-[var(--border-subtle)]">
          @for (feat of catalog(); track feat.key) {
            <div class="px-5 py-3.5 flex items-center justify-between gap-4 hover:bg-[var(--surface-hover)] transition-colors">
              <label [for]="'fm-' + feat.key" class="min-w-0 flex-1 cursor-pointer">
                <div class="flex items-center gap-2 flex-wrap">
                  <span class="text-sm font-medium text-[var(--text-primary)]">{{ feat.name }}</span>
                  <span class="text-[11px] font-mono-code text-[var(--text-muted)]">{{ feat.key }}</span>
                  <app-status-badge [label]="feat.minimumTier" tone="info" />
                </div>
                <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">{{ feat.description }}</p>
              </label>

              @if (selectedDetail(); as det) {
                <div class="flex items-center gap-3 shrink-0">
                  <app-status-badge
                    [label]="(draft()[feat.key] ?? det.effectiveFeatures[feat.key]) ? 'Enabled' : 'Disabled'"
                    [tone]="(draft()[feat.key] ?? det.effectiveFeatures[feat.key]) ? 'success' : 'neutral'"
                  />
                  @if (canManage()) {
                    <p-checkbox
                      [inputId]="'fm-' + feat.key"
                      [binary]="true"
                      [ngModel]="draft()[feat.key] ?? det.effectiveFeatures[feat.key]"
                      (ngModelChange)="toggle(feat.key, $event)"
                    />
                  }
                </div>
              }
            </div>
          }
        </div>
      </section>
    </div>
  `
})
export class FeatureManagementPageComponent implements OnInit {
  private readonly saasApi = inject(SaasApiService);
  private readonly auth = inject(AuthService);
  private readonly entitlements = inject(SubscriptionEntitlementService);
  private readonly messages = inject(MessageService);

  protected readonly catalog = signal<SaasFeatureDefinition[]>([]);
  protected readonly colleges = signal<CollegeListItem[]>([]);
  protected readonly selectedCollegeId = signal<string | null>(null);
  protected readonly selectedDetail = signal<CollegeDetail | null>(null);
  protected readonly draft = signal<Record<string, boolean>>({});
  protected readonly saving = signal(false);

  protected readonly canManage = computed(() => this.auth.hasPermission('subscriptions.manage'));

  ngOnInit(): void {
    this.saasApi.getFeatureCatalog().subscribe({ next: (c) => this.catalog.set(c) });
    this.saasApi.getColleges({ pageNumber: 1, pageSize: 50, sortBy: 'name', sortDirection: 'asc' }).subscribe({
      next: (res) => {
        this.colleges.set(res.items);
        if (res.items.length > 0) {
          this.selectCollege(res.items[0].id);
        }
      }
    });
  }

  selectCollege(collegeId: string): void {
    this.selectedCollegeId.set(collegeId);
    this.draft.set({});
    this.saasApi.getCollegeById(collegeId).subscribe({
      next: (detail) => this.selectedDetail.set(detail)
    });
  }

  toggle(key: string, enabled: boolean): void {
    this.draft.update((d) => ({ ...d, [key]: enabled }));
  }

  saveOverrides(): void {
    const col = this.selectedDetail();
    if (!col) return;
    const overrides = Object.entries(this.draft()).map(([featureKey, isEnabled]) => ({
      featureKey,
      isEnabled,
      reason: 'Platform feature management console'
    }));
    this.saving.set(true);
    this.saasApi.setFeatureOverrides(col.id, overrides).subscribe({
      next: () => {
        this.saving.set(false);
        this.selectCollege(col.id);
        void this.entitlements.refresh();
        this.messages.add({ severity: 'success', summary: 'Overrides Applied', detail: `Updated features for ${col.name}.` });
      },
      error: (err) => {
        this.saving.set(false);
        this.messages.add({ severity: 'error', summary: 'Update Failed', detail: parseApiError(err).detail });
      }
    });
  }
}
