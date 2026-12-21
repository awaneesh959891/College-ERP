import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '@core/auth/auth.service';
import { SaasApiService } from '@core/saas/saas-api.service';
import { CollegeListItem } from '@core/saas/saas.models';
import { TenantContextService } from '@core/services/tenant-context.service';

@Injectable({ providedIn: 'root' })
export class AdminCollegeContextService {
  private readonly auth = inject(AuthService);
  private readonly saasApi = inject(SaasApiService);
  private readonly tenantContext = inject(TenantContextService);

  private readonly tenantCollegeIdSignal = signal<string | null>(null);
  private readonly tenantCollegeNameSignal = signal<string | null>(null);
  private readonly tenantLoadingSignal = signal(false);
  private readonly tenantInitializedSignal = signal(false);

  readonly isPlatformScope = computed(() => !this.auth.user()?.tenantId && this.auth.isPlatformAdmin());

  readonly colleges = computed<CollegeListItem[]>(() =>
    this.isPlatformScope() ? this.tenantContext.colleges() : []
  );

  readonly loading = computed(() =>
    this.isPlatformScope() ? this.tenantContext.loading() : this.tenantLoadingSignal()
  );

  readonly selectedCollegeId = computed(() => {
    const userTenantId = this.auth.user()?.tenantId;
    if (userTenantId) {
      return userTenantId;
    }
    return this.isPlatformScope() ? this.tenantContext.activeCollegeId() : this.tenantCollegeIdSignal();
  });

  readonly selectedCollegeName = computed(() => {
    const activeId = this.selectedCollegeId();
    if (!activeId) return null;
    if (this.isPlatformScope()) {
      const found = this.tenantContext.colleges().find((c) => c.id === activeId);
      return found?.name ?? this.tenantContext.activeCollege()?.name ?? null;
    }
    return this.tenantCollegeNameSignal();
  });

  async ensureInitialized(): Promise<void> {
    const user = this.auth.user();
    if (!user) return;

    if (user.tenantId) {
      if (!this.tenantInitializedSignal() || this.tenantCollegeIdSignal() !== user.tenantId) {
        this.tenantLoadingSignal.set(true);
        try {
          const current = await firstValueFrom(this.saasApi.getCurrentCollege());
          this.tenantCollegeIdSignal.set(current.id);
          this.tenantCollegeNameSignal.set(current.name);
        } catch {
          this.tenantCollegeIdSignal.set(user.tenantId);
        } finally {
          this.tenantLoadingSignal.set(false);
          this.tenantInitializedSignal.set(true);
        }
      }
      return;
    }

    if (this.auth.isPlatformAdmin()) {
      await this.tenantContext.loadCollegesForPlatformAdmin();
    }
  }

  selectCollege(collegeId: string | null): void {
    if (this.auth.user()?.tenantId || !collegeId) {
      return;
    }
    if (this.isPlatformScope()) {
      void this.tenantContext.selectCollege(collegeId, false);
    }
  }
}
