import { Routes } from '@angular/router';
import { authGuard, guestGuard } from '@shared/services/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'campaigns' },
  {
    path: 'sign-in',
    title: 'Sign in | Daggerheart Player',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/sign-in/sign-in-page').then((m) => m.SignInPage),
  },
  {
    path: 'campaigns',
    title: 'Campaigns | Daggerheart Player',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/campaigns/campaigns-page').then((m) => m.CampaignsPage),
  },
  {
    path: 'campaigns/:campaignId',
    canActivate: [authGuard],
    loadChildren: () => import('./campaign.routes').then((m) => m.campaignRoutes),
  },
  { path: '**', redirectTo: 'campaigns' },
];
