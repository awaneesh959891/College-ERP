import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { SaasApiService } from './saas-api.service';
import { SAAS_FEATURES, SubscriptionEntitlementService } from './subscription-entitlement.service';

describe('SubscriptionEntitlementService', () => {
  it('defaults to enabled before entitlements are loaded and enforces features once loaded', async () => {
    const getEffectiveEntitlements = vi.fn().mockReturnValue(
      of({
        collegeId: 'col-1',
        planCode: 'STARTER',
        planName: 'Starter Plan',
        subscriptionStatus: 'Active',
        isPlatformScope: false,
        effectiveFeatures: {
          [SAAS_FEATURES.LIBRARY_MANAGEMENT]: true,
          [SAAS_FEATURES.HOSTEL_MANAGEMENT]: false,
          [SAAS_FEATURES.API_ACCESS]: false,
          [SAAS_FEATURES.FEE_ONLINE_PAYMENTS]: false
        }
      })
    );

    TestBed.configureTestingModule({
      providers: [{ provide: SaasApiService, useValue: { getEffectiveEntitlements } }]
    });

    const service = TestBed.inject(SubscriptionEntitlementService);

    expect(service.loaded()).toBe(false);
    expect(service.hasFeature(SAAS_FEATURES.HOSTEL_MANAGEMENT)).toBe(true);

    await service.load();

    expect(service.loaded()).toBe(true);
    expect(service.planCode()).toBe('STARTER');
    expect(service.planName()).toBe('Starter Plan');
    expect(service.hasFeature(SAAS_FEATURES.LIBRARY_MANAGEMENT)).toBe(true);
    expect(service.hasFeature(SAAS_FEATURES.HOSTEL_MANAGEMENT)).toBe(false);
    expect(service.hasFeature(SAAS_FEATURES.API_ACCESS)).toBe(false);
    expect(service.hasAnyFeature([SAAS_FEATURES.HOSTEL_MANAGEMENT, SAAS_FEATURES.API_ACCESS])).toBe(false);
    expect(service.hasAnyFeature([SAAS_FEATURES.HOSTEL_MANAGEMENT, SAAS_FEATURES.LIBRARY_MANAGEMENT])).toBe(true);

    service.clear();
    expect(service.loaded()).toBe(false);
    expect(service.planCode()).toBeNull();
  });
});
