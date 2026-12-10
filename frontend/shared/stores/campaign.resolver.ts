import { inject } from '@angular/core';
import { ResolveFn } from '@angular/router';
import { Campaign } from '../models/campaign';
import { CampaignStore } from './campaign-store';

/**
 * Opens the campaign named by the :campaignId route parameter before its pages render. Resolves to
 * null when the campaign cannot be loaded, so the page can show CampaignStore.error().
 */
export const campaignResolver: ResolveFn<Campaign | null> = (route) =>
  inject(CampaignStore).load(route.paramMap.get('campaignId') ?? '');
