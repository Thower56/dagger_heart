import { Routes } from '@angular/router';
import { authGuard, guestGuard } from '@shared/services/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'campaigns' },
  {
    path: 'sign-in',
    title: 'Sign in | Daggerheart GM',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/sign-in/sign-in-page').then((m) => m.SignInPage),
  },
  {
    path: 'campaigns',
    title: 'Campaigns | Daggerheart GM',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/campaigns/campaigns-page').then((m) => m.CampaignsPage),
  },
  {
    path: 'campaigns/:id',
    title: 'Campaign map | Daggerheart GM',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/campaign/campaign-page').then((m) => m.CampaignPage),
  },
  { path: '**', redirectTo: 'campaigns' },
];
