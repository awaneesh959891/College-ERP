import { Component, effect, inject, signal, untracked } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { SaasApiService } from '@core/saas/saas-api.service';
import { TenantContextService } from './tenant-context.service';

describe('TenantContextService', () => {
  it('fetches colleges once when zero colleges exist and does not tight-loop inside an effect', async () => {
    const getColleges = vi.fn().mockReturnValue(
      of({ items: [], pageNumber: 1, pageSize: 50, totalCount: 0, totalPages: 0 })
    );

    @Component({ template: '' })
    class HostComponent {
      readonly user = signal({ id: 'u1' });
      private readonly tenantContext = inject(TenantContextService);

      constructor() {
        effect(() => {
          this.user();
          untracked(() => {
            void this.tenantContext.loadCollegesForPlatformAdmin();
          });
        });
      }
    }

    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [
        provideRouter([]),
        {
          provide: SaasApiService,
          useValue: { getColleges }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(HostComponent);
    const service = TestBed.inject(TenantContextService);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 25));

    // Repeated calls without forceRefresh should reuse settled empty state
    await service.loadCollegesForPlatformAdmin();
    await service.loadCollegesForPlatformAdmin();
    expect(getColleges).toHaveBeenCalledTimes(1);
    expect(service.colleges()).toEqual([]);

    // Explicit forceRefresh triggers a fresh call (e.g. after onboarding a new college)
    await service.loadCollegesForPlatformAdmin(true);
    expect(getColleges).toHaveBeenCalledTimes(2);
  });
});
