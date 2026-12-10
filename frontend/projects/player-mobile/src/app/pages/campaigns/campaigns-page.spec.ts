import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CampaignsPage } from './campaigns-page';

describe('Player companion', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [CampaignsPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shows campaigns returned by the same API as the GM app', () => {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').flush([{
      id: '32eced51-2c2d-4c0f-b7aa-6e8f20bd2878',
      name: 'The Ashen Coast',
      description: 'A story by the sea.',
      createdAt: '2026-12-01T12:00:00Z',
    }]);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('.campaign-card .card-title')?.textContent).toContain('The Ashen Coast');
    expect(element.querySelector('.campaign-card .card-body')?.textContent).toContain('A story by the sea.');
  });

  it('explains how to populate an empty directory', () => {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').flush([]);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('.empty-state')?.textContent).toContain('Ask your GM');
  });

  it('shows failed requests rather than presenting an empty directory', () => {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').error(new ProgressEvent('error'));
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Cannot reach');
    expect(element.querySelector('.campaign-card')).toBeNull();
    expect(element.querySelector('.empty-state')).toBeNull();

    element.querySelector<HTMLButtonElement>('button.refresh')!.click();
    http.expectOne('/api/campaigns').flush([]);
    fixture.detectChanges();
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

  async function typeCodeAndJoin(fixture: ReturnType<typeof TestBed.createComponent<CampaignsPage>>, code: string) {
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const input = element.querySelector<HTMLInputElement>('#invite-code')!;
    input.value = code;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    element.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    return element;
  }

  it('joins a campaign with an invite code and refreshes the list', async () => {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').flush([]);
    const element = await typeCodeAndJoin(fixture, ' abcde-23456 ');

    const request = http.expectOne('/api/campaigns/join');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ inviteCode: 'abcde-23456' });
    request.flush({ id: 'c1', name: 'The Ashen Coast', description: '', createdAt: '2026-12-01T12:00:00Z',
      archivedAt: null, role: 'player', inviteCode: null });
    http.expectOne('/api/campaigns').flush([]);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(element.querySelector('.join-notice')?.textContent).toContain('You joined "The Ashen Coast"');
    expect(element.querySelector<HTMLInputElement>('#invite-code')!.value).toBe('');
  });

  it('explains an unknown invite code', async () => {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').flush([]);
    const element = await typeCodeAndJoin(fixture, 'WRONGCODE1');

    http.expectOne('/api/campaigns/join').flush(null, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();

    expect(element.querySelector('.join-error')?.textContent).toContain('does not match');
  });
});
