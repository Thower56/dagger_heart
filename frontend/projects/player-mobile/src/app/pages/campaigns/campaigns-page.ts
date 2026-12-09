import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { CampaignCard } from '@shared/components/campaign-card/campaign-card';
import { Campaign } from '@shared/models/campaign';
import { CampaignApi } from '@shared/services/campaign-api.service';
import { campaignErrorMessage } from '@shared/utils/campaign-error-message';
import { finalize } from 'rxjs';

@Component({
  selector: 'app-campaigns-page',
  imports: [CampaignCard, FormsModule],
  templateUrl: './campaigns-page.html',
})
export class CampaignsPage implements OnInit {
  private readonly api = inject(CampaignApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly campaigns = signal<Campaign[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal('');
  protected readonly joining = signal(false);
  protected readonly joinError = signal('');
  protected readonly joinNotice = signal('');
  protected inviteCode = '';

  ngOnInit(): void {
    this.reload();
  }

  protected reload(): void {
    if (this.loading()) return;

    this.loading.set(true);
    this.error.set('');
    this.api.list().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false)),
    ).subscribe({
      next: (campaigns) => this.campaigns.set(campaigns),
      error: (error: unknown) => this.error.set(campaignErrorMessage(error)),
    });
  }

  protected join(): void {
    const code = this.inviteCode.trim();
    if (!code || this.joining()) return;

    this.joining.set(true);
    this.joinError.set('');
    this.joinNotice.set('');
    this.api.join(code).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.joining.set(false)),
    ).subscribe({
      next: (campaign) => {
        this.inviteCode = '';
        this.joinNotice.set(`You joined "${campaign.name}".`);
        this.reload();
      },
      error: (error: unknown) => this.joinError.set(
        error instanceof HttpErrorResponse && error.status === 404
          ? 'That invite code does not match an open campaign. Check it with your GM.'
          : campaignErrorMessage(error)),
    });
  }
}
