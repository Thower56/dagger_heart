import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { catchError, finalize, map, Observable, of, shareReplay } from 'rxjs';
import { Campaign } from '../models/campaign';
import { AuthService } from '../services/auth.service';
import { CampaignApi } from '../services/campaign-api.service';

/**
 * The campaign currently open, and the caller's role in it. It is an app-wide singleton, filled by
 * campaignResolver. Opening a different campaign, or signing in as someone else, tells every feature
 * store to drop the previous campaign's data.
 */
@Injectable({ providedIn: 'root' })
export class CampaignStore {
  private readonly api = inject(CampaignApi);
  private readonly auth = inject(AuthService);
  private readonly resets: (() => void)[] = [];
  private openedBy: string | null = null;
  private request?: Observable<Campaign | null>;

  readonly campaignId = signal<string | null>(null);
  readonly campaign = signal<Campaign | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly isGm = computed(() => this.campaign()?.role === 'gm');

  /**
   * Opens a campaign and emits it once loaded, or null when it cannot be loaded (see error()).
   * Opening the campaign that is already open reuses it instead of fetching again.
   */
  load(campaignId: string): Observable<Campaign | null> {
    const player = this.auth.player()?.id ?? null;
    if (this.campaignId() !== campaignId || this.openedBy !== player) {
      this.campaignId.set(campaignId);
      this.openedBy = player;
      this.campaign.set(null);
      this.error.set('');
      this.request = undefined;
      this.resets.forEach((reset) => reset());
    }
    const current = this.campaign();
    return current ? of(current) : (this.request ?? this.refresh());
  }

  /** Fetches the open campaign again. The request runs even if nothing subscribes. */
  refresh(): Observable<Campaign | null> {
    const id = this.campaignId();
    if (!id) return of(null);
    this.loading.set(true);
    this.error.set('');
    const request = this.api.get(id).pipe(
      map((campaign): Campaign | null => {
        if (this.campaignId() === id) this.campaign.set(campaign);
        return campaign;
      }),
      catchError((error: unknown) => {
        if (this.campaignId() === id) this.error.set(campaignError(error));
        return of(null);
      }),
      finalize(() => {
        if (this.request !== request) return;
        this.request = undefined;
        this.loading.set(false);
      }),
      shareReplay(1),
    );
    this.request = request;
    request.subscribe();
    return request;
  }

  /** Feature stores register here to clear their data when another campaign is opened. */
  onSwitch(reset: () => void): void {
    this.resets.push(reset);
  }

  /** Feature stores call this; it throws if no campaign has been opened yet. */
  requireId(): string {
    const id = this.campaignId();
    if (!id) throw new Error('Open a campaign (campaignResolver or CampaignStore.load) before using a feature store.');
    return id;
  }
}

function campaignError(error: unknown): string {
  return error instanceof HttpErrorResponse && error.status === 404
    ? 'This campaign does not exist, or you are not a member.'
    : 'The campaign could not be loaded. Please try again.';
}
