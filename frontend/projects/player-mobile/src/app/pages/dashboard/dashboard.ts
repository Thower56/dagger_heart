import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CampaignStore } from '@shared/stores/campaign-store';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  public campaignStore = inject(CampaignStore);

  public sections = [
    { label: 'Maps', path: 'maps' },
    { label: 'Character', path: 'character' },
    { label: 'Inventory', path: 'inventory' },
    { label: 'Quests', path: 'quests' },
    { label: 'Lores', path: 'lores' },
    { label: 'Chats', path: 'chats' }
  ]
}
