import { Component, computed, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Campaign } from '@shared/models/campaign';
import { CampaignApi } from '@shared/services/campaign-api.service';
import { finalize } from 'rxjs';

@Component({
  selector: 'app-invite-code',
  templateUrl: './invite-code.html',
})
export class InviteCode {
  private readonly api = inject(CampaignApi);
  private readonly destroyRef = inject(DestroyRef);

  readonly campaign = input.required<Campaign>();
  /** Emits the campaign with its new code after the code is replaced. */
  readonly changed = output<Campaign>();

  /** Shown as two groups of five so it is easy to read aloud at the table. */
  protected readonly code = computed(() => {
    const code = this.campaign().inviteCode ?? '';
    return code.length === 10 ? `${code.slice(0, 5)}-${code.slice(5)}` : code;
  });
  protected readonly status = signal('');
  protected readonly busy = signal(false);

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.code());
      this.status.set('Copied.');
    } catch {
      this.status.set('Copy failed. Select the code and copy it manually.');
    }
  }

  protected regenerate(): void {
    if (this.busy() || !confirm('Make a new invite code? The current code will stop working.')) return;

    this.busy.set(true);
    this.status.set('');
    this.api.regenerateInviteCode(this.campaign().id).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: (campaign) => {
        this.status.set('New code ready. The old code no longer works.');
        this.changed.emit(campaign);
      },
      error: () => this.status.set('The code could not be replaced. Please try again.'),
    });
  }
}
