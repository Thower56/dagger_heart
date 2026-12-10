import { Routes } from '@angular/router';
import { campaignResolver } from '@shared/stores';
import { Dashboard } from './pages/dashboard/dashboard';

// Everything inside one campaign, loaded lazily. campaignResolver opens the campaign before any page
// renders; it runs again whenever :campaignId changes.
export const campaignRoutes: Routes = [
  {
    path: '',
    resolve: { campaign: campaignResolver },
    children: [
      {
        path: '',
        title: 'Campaign | Daggerheart Player',
        component: Dashboard,
      },
      {
        path: 'maps',
        title: 'Maps | Daggerheart Player',
        loadComponent: () => import('./pages/maps/maps').then((m) => m.Maps),
      },
      {
        path: 'character',
        title: 'Character | Daggerheart Player',
        loadComponent: () => import('./pages/character/character').then((m) => m.Character),
      },
      {
        path: 'inventory',
        title: 'Inventory | Daggerheart Player',
        loadComponent: () => import('./pages/inventory/inventory').then((m) => m.Inventory),
      },
      {
        path: 'quests',
        title: 'Quests | Daggerheart Player',
        loadComponent: () => import('./pages/quests/quests').then((m) => m.Quests),
      },
      {
        path: 'lores',
        title: 'Lore | Daggerheart Player',
        loadComponent: () => import('./pages/lores/lores').then((m) => m.Lores),
      },
      {
        path: 'chats',
        title: 'Chat | Daggerheart Player',
        loadComponent: () => import('./pages/chats/chats').then((m) => m.Chats),
      },
      // Unknown sections return to this campaign's dashboard.
      { path: '**', redirectTo: '' },
    ],
  },
];
