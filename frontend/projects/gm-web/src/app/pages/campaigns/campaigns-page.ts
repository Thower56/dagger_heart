import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { CampaignCard } from '@shared/components/campaign-card/campaign-card';
import { InviteCode } from '../../components/invite-code/invite-code';
import { Campaign } from '@shared/models/campaign';
import { CampaignApi } from '@shared/services/campaign-api.service';
import { campaignErrorMessage } from '@shared/utils/campaign-error-message';
import { finalize } from 'rxjs';

@Component({
  selector: 'app-campaigns-page',
  imports: [CampaignCard, FormsModule, InviteCode],
  templateUrl: './campaigns-page.html',
})
export class CampaignsPage implements OnInit {
  private readonly api = inject(CampaignApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly campaigns = signal<Campaign[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly loadError = signal('');
  protected readonly saveError = signal('');
  protected readonly notice = signal('');
  protected readonly deletingId = signal<string | null>(null);
  protected readonly deleteError = signal('');
  protected name = '';
  protected description = '';

  ngOnInit(): void {
    this.reload();
  }

  protected reload(): void {
    if (this.loading() || this.saving()) return;

    this.loading.set(true);
    this.loadError.set('');
    this.api.list().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false)),
    ).subscribe({
      // The GM app manages campaigns you run; ones you play in belong to the player app.
      next: (campaigns) => this.campaigns.set(campaigns.filter((c) => c.role === 'gm')),
      error: (error: unknown) => this.loadError.set(campaignErrorMessage(error)),
    });
  }

  protected replaceCampaign(updated: Campaign): void {
    this.campaigns.update((campaigns) => campaigns.map((c) => c.id === updated.id ? updated : c));
  }

  protected deleteCampaign(campaign: Campaign): void {
    if (this.deletingId()) return;
    const confirmed = confirm(
      `Delete "${campaign.name}"? It disappears for you and every player, and its invite code stops working.`);
    if (!confirmed) return;

    this.deletingId.set(campaign.id);
    this.deleteError.set('');
    this.api.delete(campaign.id).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.deletingId.set(null)),
    ).subscribe({
      next: () => this.campaigns.update((campaigns) => campaigns.filter((c) => c.id !== campaign.id)),
      error: () => this.deleteError.set(`"${campaign.name}" could not be deleted. Please try again.`),
    });
  }

  protected createCampaign(): void {
    if (this.saving() || this.loading()) return;

    const name = this.name.trim();
    const description = this.description.trim();
    this.saveError.set('');
    this.notice.set('');
    if (!name || name.length > 100 || description.length > 2000) {
      this.saveError.set('Enter a name of 1-100 characters and a description of up to 2000 characters.');
      return;
    }

    this.saving.set(true);
    this.api.create({ name, description }).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.saving.set(false)),
    ).subscribe({
      next: (campaign) => {
        this.name = '';
        this.description = '';
        this.notice.set(`Created "${campaign.name}".`);
        this.saving.set(false);
        this.reload();
      },
      error: (error: unknown) => this.saveError.set(campaignErrorMessage(error)),
    });
  }
}
