import { HttpErrorResponse } from '@angular/common/http';
import { inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { CampaignStore } from './campaign-store';

/**
 * Shared plumbing for campaign feature stores: the campaign id, loading and error state, and a helper
 * that runs a request and applies its result. Writes return Observables so pages can react to success
 * or failure; the store's signals are already updated when the Observable emits.
 *
 * Stores are app-wide singletons, so when another campaign is opened reset() clears them, and replies
 * that arrive for the previous campaign are ignored.
 */
export abstract class CampaignFeatureStore {
  protected readonly campaignStore = inject(CampaignStore);

  readonly loading = signal(false);
  readonly error = signal('');
  /** True once the first load has finished, so pages can tell "empty" from "not loaded yet". */
  readonly loaded = signal(false);

  constructor() {
    this.campaignStore.onSwitch(() => this.reset());
  }

  protected get campaignId(): string {
    return this.campaignStore.requireId();
  }

  /** Clears everything held for the previous campaign. Subclasses clear their own data, then call super. */
  protected reset(): void {
    this.loading.set(false);
    this.error.set('');
    this.loaded.set(false);
  }

  protected fetch<T>(request: Observable<T>, apply: (value: T) => void): void {
    const campaignId = this.campaignId;
    this.loading.set(true);
    this.error.set('');
    request.subscribe({
      next: (value) => {
        if (!this.isCurrent(campaignId)) return;
        apply(value);
        this.loaded.set(true);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        if (!this.isCurrent(campaignId)) return;
        this.loading.set(false);
        this.error.set(describeError(error));
      },
    });
  }

  protected write<T>(request: Observable<T>, apply: (value: T) => void): Observable<T> {
    const campaignId = this.campaignId;
    return request.pipe(tap((value) => {
      if (this.isCurrent(campaignId)) apply(value);
    }));
  }

  private isCurrent(campaignId: string): boolean {
    return this.campaignStore.campaignId() === campaignId;
  }
}

export function describeError(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) return 'Cannot reach the campaign API. Check your connection and try again.';
    if (error.status === 403) return 'You do not have permission to do that.';
    if (error.status === 404) return 'This was not found. It may have been removed or hidden.';
    const errors = (error.error as { errors?: Record<string, string[]> } | null)?.errors;
    const first = errors ? Object.values(errors).flat()[0] : undefined;
    if (error.status === 400 && first) return first;
    if (error.status === 409) return (error.error as { title?: string } | null)?.title ?? 'That conflicts with existing data.';
  }
  return 'Something went wrong. Please try again.';
}
