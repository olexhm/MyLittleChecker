import { Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';
import { LoginPageComponent } from './features/login/login-page';
import { ArchivedSpecificationsPage } from './features/session/pages/archived-specifications/archived-specifications-page';
import { RawMaterialBatchesPage } from './features/session/pages/raw-material-batches/raw-material-batches-page';
import { SpecificationsPage } from './features/session/pages/specifications/specifications-page';
import { SessionPage } from './features/session/session-page';

export const routes: Routes = [
  {
    path: 'login',
    component: LoginPageComponent,
  },
  {
    path: 'session',
    component: SessionPage,
    canActivate: [authGuard],
    children: [
      {
        path: 'specifications',
        component: SpecificationsPage,
      },
      {
        path: 'archived-specifications',
        component: ArchivedSpecificationsPage,
      },
      {
        path: 'raw-material-batches',
        component: RawMaterialBatchesPage,
      },
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'specifications',
      },
    ],
  },
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'login',
  },
  {
    path: '**',
    redirectTo: 'login',
  },
];
