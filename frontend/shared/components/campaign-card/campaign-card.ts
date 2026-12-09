import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Campaign } from '../../models/campaign';

@Component({
  selector: 'app-campaign-card',
  imports: [DatePipe, RouterLink],
  templateUrl: './campaign-card.html',
  styles: `
    :host { display: block; }
    .card { overflow-wrap: anywhere; }
    .description { white-space: pre-wrap; }
  `,
})
export class CampaignCard {
  readonly campaign = input.required<Campaign>();
  /** When set, the campaign name links here (for example to the campaign's page). */
  readonly link = input<string | readonly unknown[] | null>(null);
}
