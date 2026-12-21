import { Injectable, inject, signal } from '@angular/core';
import { ActivatedRouteSnapshot, NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';

export interface BreadcrumbItem {
  label: string;
  url: string;
  icon?: string;
}

@Injectable({ providedIn: 'root' })
export class BreadcrumbService {
  private readonly router = inject(Router);
  private readonly itemsSignal = signal<BreadcrumbItem[]>([]);

  readonly items = this.itemsSignal.asReadonly();

  constructor() {
    this.updateBreadcrumbs();
    this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe(() => this.updateBreadcrumbs());
  }

  private updateBreadcrumbs(): void {
    const breadcrumbs: BreadcrumbItem[] = [];
    this.collectFromRoute(this.router.routerState.snapshot.root, '', breadcrumbs);
    this.itemsSignal.set(breadcrumbs);
  }

  private collectFromRoute(
    route: ActivatedRouteSnapshot | null,
    parentUrl: string,
    breadcrumbs: BreadcrumbItem[]
  ): void {
    if (!route) {
      return;
    }

    const segmentPath = route.url.map((segment) => segment.path).join('/');
    const nextUrl = segmentPath ? `${parentUrl}/${segmentPath}` : parentUrl;

    const label = route.data['breadcrumb'] as string | undefined;
    const icon = route.data['breadcrumbIcon'] as string | undefined;

    if (label && (!breadcrumbs.length || breadcrumbs[breadcrumbs.length - 1].label !== label)) {
      breadcrumbs.push({
        label,
        url: nextUrl || '/',
        icon
      });
    }

    if (route.firstChild) {
      this.collectFromRoute(route.firstChild, nextUrl, breadcrumbs);
    }
  }
}
