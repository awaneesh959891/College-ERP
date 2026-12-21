import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';

@Component({
  selector: 'app-not-found-page',
  standalone: true,
  imports: [RouterLink, ButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="min-h-[60vh] flex flex-col items-center justify-center text-center px-4">
      <span class="text-xs font-mono-code uppercase tracking-widest text-[var(--text-brand)] mb-2">
        404 • Route Not Found
      </span>
      <h1 class="text-2xl font-semibold text-[var(--text-primary)] m-0">
        This page does not exist
      </h1>
      <p class="text-sm text-[var(--text-secondary)] mt-2 mb-6 max-w-md">
        The requested route is not registered in the Phase 1 foundation shell.
      </p>
      <a routerLink="/overview" class="no-underline">
        <p-button label="Return to System Overview" icon="pi pi-arrow-left" size="small" />
      </a>
    </div>
  `
})
export class NotFoundPageComponent {}
