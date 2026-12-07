import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { Campaign } from '../../models/campaign';

@Component({
  selector: 'app-campaign-card',
  imports: [DatePipe],
  templateUrl: './campaign-card.html',
  styles: `
    :host { display: block; }
    .card { overflow-wrap: anywhere; }
    .description { white-space: pre-wrap; }
  `,
})
export class CampaignCard {
  readonly campaign = input.required<Campaign>();
}
