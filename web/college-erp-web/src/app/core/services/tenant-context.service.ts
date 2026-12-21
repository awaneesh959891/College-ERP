import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, firstValueFrom, of } from 'rxjs';
import { SaasApiService } from '@core/saas/saas-api.service';
import { CollegeListItem } from '@core/saas/saas.models';

const STORAGE_KEY = 'collegeerp.activeCollegeId';

@Injectable({ providedIn: 'root' })
export class TenantContextService {
  private readonly saasApi = inject(SaasApiService);
  private readonly router = inject(Router);

  private readonly collegesSignal = signal<CollegeListItem[]>([]);
  private readonly activeCollegeIdSignal = signal<string | null>(this.readStoredCollegeId());
  private readonly loadingSignal = signal(false);

  // Plain fields (not signals) so calling loadCollegesForPlatformAdmin inside an effect()
  // never creates an infinite reactive loop when zero colleges exist.
  private hasLoaded = false;
  private inFlight: Promise<void> | null = null;

  readonly colleges = this.collegesSignal.asReadonly();
  readonly activeCollegeId = this.activeCollegeIdSignal.asReadonly();
  readonly loading = this.loadingSignal.asReadonly();

  readonly activeCollege = computed(() => {
    const id = this.activeCollegeIdSignal();
    const list = this.collegesSignal();
    if (!id) {
      return list[0] ?? null;
    }
    return list.find((c) => c.id === id) ?? list[0] ?? null;
  });

  loadCollegesForPlatformAdmin(forceRefresh = false): Promise<void> {
    if (this.inFlight) {
      return this.inFlight;
    }
    if (!forceRefresh && this.hasLoaded) {
      return Promise.resolve();
    }

    const requestPromise = this.executeLoad();
    this.inFlight = requestPromise;
    return requestPromise;
  }

  private async executeLoad(): Promise<void> {
    this.loadingSignal.set(true);
    try {
      const response = await firstValueFrom(
        this.saasApi
          .getColleges({ pageNumber: 1, pageSize: 50, sortBy: 'name', sortDirection: 'asc' })
          .pipe(catchError(() => of(null)))
      );

      this.hasLoaded = true;
      const items = response?.items ?? [];
      this.collegesSignal.set(items);

      if (items.length === 0) {
        this.setStoredCollegeId(null);
        this.activeCollegeIdSignal.set(null);
        return;
      }

      const currentId = this.activeCollegeIdSignal();
      if (currentId && items.some((c) => c.id === currentId)) {
        return;
      }

      const preferred =
        [...items]
          .filter((c) => c.status === 'Active')
          .sort((a, b) => b.activeUserCount - a.activeUserCount)[0] ??
        items[0];

      this.activeCollegeIdSignal.set(preferred.id);
      this.setStoredCollegeId(preferred.id);
    } finally {
      this.loadingSignal.set(false);
      this.inFlight = null;
    }
  }

  async selectCollege(collegeId: string, refreshCurrentRoute = true): Promise<void> {
    const trimmed = collegeId.trim();
    if (!trimmed || trimmed === this.activeCollegeIdSignal()) {
      return;
    }

    this.activeCollegeIdSignal.set(trimmed);
    this.setStoredCollegeId(trimmed);

    if (refreshCurrentRoute) {
      const currentUrl = this.router.url;
      await this.router.navigateByUrl('/', { skipLocationChange: true });
      await this.router.navigateByUrl(currentUrl);
    }
  }

  clear(): void {
    this.hasLoaded = false;
    this.inFlight = null;
    this.collegesSignal.set([]);
    this.activeCollegeIdSignal.set(null);
    this.setStoredCollegeId(null);
  }

  private readStoredCollegeId(): string | null {
    if (typeof sessionStorage === 'undefined') {
      return null;
    }
    const raw = sessionStorage.getItem(STORAGE_KEY);
    return raw && raw.trim().length > 0 ? raw.trim() : null;
  }

  private setStoredCollegeId(value: string | null): void {
    if (typeof sessionStorage === 'undefined') {
      return;
    }
    if (value) {
      sessionStorage.setItem(STORAGE_KEY, value);
    } else {
      sessionStorage.removeItem(STORAGE_KEY);
    }
  }
}
