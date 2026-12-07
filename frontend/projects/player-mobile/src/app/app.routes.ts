import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'campaigns' },
  {
    path: 'campaigns',
    title: 'Campaigns | Daggerheart Player',
    loadComponent: () => import('./pages/campaigns/campaigns-page').then((m) => m.CampaignsPage),
  },
  { path: '**', redirectTo: 'campaigns' },
];
