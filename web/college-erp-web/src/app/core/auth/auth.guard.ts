import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree(['/auth/login'], {
    queryParams: { returnUrl: state.url }
  });
};

export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree(['/overview']);
};

export const permissionGuard = (requiredPermission: string | string[]): CanActivateFn => {
  return (_route, state) => {
    const auth = inject(AuthService);
    const router = inject(Router);

    if (!auth.isAuthenticated()) {
      return router.createUrlTree(['/auth/login'], {
        queryParams: { returnUrl: state.url }
      });
    }

    const candidates = Array.isArray(requiredPermission) ? requiredPermission : [requiredPermission];
    if (candidates.some((perm) => auth.hasPermission(perm))) {
      return true;
    }

    return router.createUrlTree(['/overview'], {
      queryParams: { denied: candidates[0] }
    });
  };
};

export const featureGuard = (requiredFeature: string | string[]): CanActivateFn => {
  return async (_route, state) => {
    const auth = inject(AuthService);
    const entitlements = inject(SubscriptionEntitlementService);
    const router = inject(Router);

    if (!auth.isAuthenticated()) {
      return router.createUrlTree(['/auth/login'], {
        queryParams: { returnUrl: state.url }
      });
    }

    await entitlements.ensureLoaded();
    const candidates = Array.isArray(requiredFeature) ? requiredFeature : [requiredFeature];
    if (entitlements.hasAnyFeature(candidates)) {
      return true;
    }

    return router.createUrlTree(['/overview'], {
      queryParams: { upgradeFeature: candidates[0] }
    });
  };
};
