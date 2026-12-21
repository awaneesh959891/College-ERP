import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { LoadingService } from '@core/services/loading.service';

@Component({
  selector: 'app-loading-bar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (loadingService.isLoading()) {
      <div
        class="fixed top-0 left-0 right-0 z-50 h-0.5 overflow-hidden bg-transparent pointer-events-none"
        role="progressbar"
        aria-label="Loading application data"
        aria-busy="true"
      >
        <div
          class="h-full w-1/3 rounded-full bg-[var(--brand-500)]"
          style="animation: progressSlide 1.1s infinite ease-in-out;"
        ></div>
      </div>
    }
  `
})
export class LoadingBarComponent {
  protected readonly loadingService = inject(LoadingService);
}
