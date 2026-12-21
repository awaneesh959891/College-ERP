import { Injectable, computed, inject, signal } from '@angular/core';
import { catchError, firstValueFrom, of } from 'rxjs';
import { SaasApiService } from './saas-api.service';
import { TenantEntitlements } from './saas.models';

export const SAAS_FEATURES = {
  MULTI_CAMPUS: 'multi_campus',
  CUSTOM_BRANDING: 'custom_branding',
  CUSTOM_DOMAIN: 'custom_domain',
  SSO_OIDC: 'sso_oidc',
  ADVANCED_ANALYTICS: 'advanced_analytics',
  DATA_EXPORT: 'data_export',
  API_ACCESS: 'api_access',
  AUDIT_RETENTION: 'audit_retention',
  HOSTEL_MANAGEMENT: 'hostel_management',
  TRANSPORT_MANAGEMENT: 'transport_management',
  LIBRARY_MANAGEMENT: 'library_management',
  PLACEMENT_PORTAL: 'placement_portal',
  FEE_ONLINE_PAYMENTS: 'fee_online_payments',
  PARENT_PORTAL: 'parent_portal',
  WEBHOOKS: 'webhooks',
  WHITE_LABEL_BRANDING: 'white_label_branding',
  CONFIGURABLE_INTEGRATIONS: 'configurable_integrations'
} as const;

export const SAAS_FEATURE_LABELS: Record<string, string> = {
  [SAAS_FEATURES.MULTI_CAMPUS]: 'Multi-Campus Support',
  [SAAS_FEATURES.CUSTOM_BRANDING]: 'Custom Branding & Theme',
  [SAAS_FEATURES.CUSTOM_DOMAIN]: 'Custom Domain Routing',
  [SAAS_FEATURES.SSO_OIDC]: 'OIDC / SAML Single Sign-On',
  [SAAS_FEATURES.ADVANCED_ANALYTICS]: 'Executive Analytics & Reporting',
  [SAAS_FEATURES.DATA_EXPORT]: 'Tenant Data Export (ZIP)',
  [SAAS_FEATURES.API_ACCESS]: 'Programmatic API Access',
  [SAAS_FEATURES.AUDIT_RETENTION]: 'Extended Audit Retention',
  [SAAS_FEATURES.HOSTEL_MANAGEMENT]: 'Hostel & Dormitory Module',
  [SAAS_FEATURES.TRANSPORT_MANAGEMENT]: 'Campus Transport Fleet',
  [SAAS_FEATURES.LIBRARY_MANAGEMENT]: 'Library & Catalog System',
  [SAAS_FEATURES.PLACEMENT_PORTAL]: 'Career & Placement Cell',
  [SAAS_FEATURES.FEE_ONLINE_PAYMENTS]: 'Online Fee Collection',
  [SAAS_FEATURES.PARENT_PORTAL]: 'Parent Guardian Portal',
  [SAAS_FEATURES.WEBHOOKS]: 'Outbound Webhooks (HMAC)',
  [SAAS_FEATURES.WHITE_LABEL_BRANDING]: 'White-Label Portal Branding',
  [SAAS_FEATURES.CONFIGURABLE_INTEGRATIONS]: 'Configurable Integrations'
};

@Injectable({ providedIn: 'root' })
export class SubscriptionEntitlementService {
  private readonly saasApi = inject(SaasApiService);

  private readonly entitlementsSignal = signal<TenantEntitlements | null>(null);
  private readonly loadedSignal = signal(false);
  private readonly loadingSignal = signal(false);

  private lastCollegeId: string | null = null;
  private inFlight: Promise<void> | null = null;

  readonly entitlements = this.entitlementsSignal.asReadonly();
  readonly loaded = this.loadedSignal.asReadonly();
  readonly loading = this.loadingSignal.asReadonly();

  readonly planName = computed(() => this.entitlementsSignal()?.planName ?? null);
  readonly planCode = computed(() => this.entitlementsSignal()?.planCode ?? null);
  readonly subscriptionStatus = computed(() => this.entitlementsSignal()?.subscriptionStatus ?? null);
  readonly effectiveFeatures = computed(() => this.entitlementsSignal()?.effectiveFeatures ?? {});

  load(collegeId?: string | null, force = false): Promise<void> {
    const normalized = collegeId?.trim() || null;
    if (!force && this.loadedSignal() && normalized === this.lastCollegeId) {
      return Promise.resolve();
    }
    if (this.inFlight && normalized === this.lastCollegeId && !force) {
      return this.inFlight;
    }

    this.lastCollegeId = normalized;
    const promise = this.executeLoad(normalized);
    this.inFlight = promise;
    return promise;
  }

  ensureLoaded(collegeId?: string | null): Promise<void> {
    if (this.loadedSignal()) {
      return Promise.resolve();
    }
    return this.load(collegeId ?? this.lastCollegeId, false);
  }

  refresh(): Promise<void> {
    return this.load(this.lastCollegeId, true);
  }

  clear(): void {
    this.inFlight = null;
    this.lastCollegeId = null;
    this.entitlementsSignal.set(null);
    this.loadedSignal.set(false);
  }

  hasFeature(featureKey: string): boolean {
    if (!this.loadedSignal() || !this.entitlementsSignal()) {
      return true;
    }
    return Boolean(this.entitlementsSignal()!.effectiveFeatures[featureKey]);
  }

  hasAnyFeature(featureKeys: readonly string[]): boolean {
    if (featureKeys.length === 0) return true;
    if (!this.loadedSignal() || !this.entitlementsSignal()) {
      return true;
    }
    return featureKeys.some((k) => Boolean(this.entitlementsSignal()!.effectiveFeatures[k]));
  }

  getFeatureDisplayName(featureKey: string): string {
    return SAAS_FEATURE_LABELS[featureKey] ?? featureKey;
  }

  private async executeLoad(collegeId: string | null): Promise<void> {
    this.loadingSignal.set(true);
    try {
      const result = await firstValueFrom(
        this.saasApi.getEffectiveEntitlements(collegeId).pipe(catchError(() => of(null)))
      );
      if (result) {
        this.entitlementsSignal.set(result);
        this.loadedSignal.set(true);
      }
    } finally {
      this.loadingSignal.set(false);
      this.inFlight = null;
    }
  }
}
