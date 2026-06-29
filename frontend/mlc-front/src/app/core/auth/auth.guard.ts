import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';

import { AuthSessionService } from './auth-session.service';

export const authGuard: CanActivateFn = (): boolean | UrlTree => {
  const authSessionService: AuthSessionService = inject(AuthSessionService);
  const router: Router = inject(Router);

  return authSessionService.session() === null ? router.createUrlTree(['/login']) : true;
};
