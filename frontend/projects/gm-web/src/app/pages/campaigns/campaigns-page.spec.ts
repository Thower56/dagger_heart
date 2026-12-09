import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Campaign } from '@shared/models/campaign';
import { CampaignsPage } from './campaigns-page';

const campaign: Campaign = {
  id: '32eced51-2c2d-4c0f-b7aa-6e8f20bd2878',
  name: 'The Ashen Coast',
  description: 'A story by the sea.',
  createdAt: '2026-12-01T12:00:00Z',
  archivedAt: null,
  role: 'gm',
  inviteCode: 'ABCDE23456',
};

describe('GM workspace', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [CampaignsPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  function render(campaigns: Campaign[] = []) {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').flush(campaigns);
    fixture.detectChanges();
    return fixture;
  }

  it('loads campaigns from the API', () => {
    const fixture = render([campaign]);
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('h1')?.textContent).toContain('Your next story');
    expect(element.querySelector('.campaign-card')?.textContent).toContain(campaign.name);
    expect(element.querySelector('.campaign-card')?.textContent).toContain(campaign.description);
    expect(element.querySelector('.campaign-card a')?.getAttribute('href')).toBe(`/campaigns/${campaign.id}`);
  });

  it('lists only campaigns the signed-in user runs as GM', () => {
    const playing: Campaign = { ...campaign, id: 'f0e1d2c3-0000-4000-8000-000000000000', name: 'A game I play in', role: 'player', inviteCode: null };
    const fixture = render([campaign, playing]);
    const cards = fixture.nativeElement.querySelectorAll('.campaign-card');

    expect(cards.length).toBe(1);
    expect(cards[0].textContent).toContain(campaign.name);
  });

  it('shows the invite code and replaces it on request', () => {
    const fixture = render([campaign]);
    const element: HTMLElement = fixture.nativeElement;
    expect(element.querySelector('.invite-code')?.textContent).toContain('ABCDE-23456');

    vi.spyOn(window, 'confirm').mockReturnValue(true);
    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('New code'))!.click();
    const request = http.expectOne(`/api/campaigns/${campaign.id}/invite-code`);
    expect(request.request.method).toBe('POST');
    request.flush({ ...campaign, inviteCode: 'ZZZZZ99999' });
    fixture.detectChanges();

    expect(element.querySelector('.invite-code')?.textContent).toContain('ZZZZZ-99999');
    expect(element.querySelector('.invite-status')?.textContent).toContain('old code no longer works');
  });

  it('soft-deletes a campaign after confirmation', () => {
    const fixture = render([campaign]);
    const element: HTMLElement = fixture.nativeElement;
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true);

    element.querySelector<HTMLButtonElement>('button.delete')!.click();
    http.expectNone(`/api/campaigns/${campaign.id}`);

    element.querySelector<HTMLButtonElement>('button.delete')!.click();
    const request = http.expectOne(`/api/campaigns/${campaign.id}`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });
    fixture.detectChanges();

    expect(confirmSpy).toHaveBeenCalledTimes(2);
    expect(element.querySelector('.campaign-card')).toBeNull();
  });

  it('shows an honest empty state', () => {
    const fixture = render();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('.empty-state')?.textContent).toContain('Create your first campaign');
    expect(element.querySelector('.alert-warning')).toBeNull();
    expect(element.querySelector('.campaign-card')).toBeNull();
  });

  it('creates a campaign and refreshes the persisted directory', async () => {
    const fixture = render();
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const name = element.querySelector('input')!;
    const description = element.querySelector('textarea')!;
    name.value = '  The Ashen Coast  ';
    name.dispatchEvent(new Event('input'));
    description.value = '  A story by the sea.  ';
    description.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    element.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));

    const request = http.expectOne('/api/campaigns');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ name: campaign.name, description: campaign.description });
    request.flush(campaign, { status: 201, statusText: 'Created' });
    http.expectOne('/api/campaigns').flush([campaign]);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(element.querySelector('.campaign-card')?.textContent).toContain(campaign.name);
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Created');
    expect(name.value).toBe('');
  });

  it('shows connection errors and allows retrying', () => {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').error(new ProgressEvent('error'));
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Cannot reach');
    expect(element.querySelector('.empty-state')).toBeNull();
    element.querySelector<HTMLButtonElement>('.secondary')!.click();
    http.expectOne('/api/campaigns').flush([campaign]);
    fixture.detectChanges();
    expect(element.querySelector('[role="alert"]')).toBeNull();
    expect(element.querySelector('.campaign-card')?.textContent).toContain(campaign.name);
  });

  it('preserves form input when creation fails', async () => {
    const fixture = render();
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const name = element.querySelector('input')!;
    name.value = campaign.name;
    name.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    element.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    http.expectOne('/api/campaigns').flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('request failed');
    expect(name.value).toBe(campaign.name);
    expect(element.querySelector('.campaign-card')).toBeNull();
    expect(element.querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBe(false);
  });
});
