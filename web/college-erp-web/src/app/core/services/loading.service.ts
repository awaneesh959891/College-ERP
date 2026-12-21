import { Injectable, computed, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class LoadingService {
  private readonly activeRequestsSignal = signal(0);

  readonly activeCount = this.activeRequestsSignal.asReadonly();
  readonly isLoading = computed(() => this.activeRequestsSignal() > 0);

  begin(): void {
    this.activeRequestsSignal.update((count) => count + 1);
  }

  end(): void {
    this.activeRequestsSignal.update((count) => Math.max(0, count - 1));
  }
}
