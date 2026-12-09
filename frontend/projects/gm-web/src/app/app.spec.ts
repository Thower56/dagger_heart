import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AUTH_STORAGE_KEY } from '@shared/services/auth.service';
import { routes } from './app.routes';

function storeSession(): void {
  localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify({
    token: 'test-token',
    expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
    player: { id: 'p1', name: 'Gwen', email: 'gwen@example.com' },
  }));
}

describe('GM routing', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => localStorage.clear());

  it('sends signed-out visitors to the sign-in landing page', async () => {
    const harness = await RouterTestingHarness.create('/campaigns');

    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toContain('Run your world');
    expect(TestBed.inject(Router).url).toBe('/sign-in?returnUrl=%2Fcampaigns');
    TestBed.inject(HttpTestingController).verify();
  });

  it('redirects the root and unknown paths to the lazy campaign page when signed in', async () => {
    storeSession();
    const http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create('/');
    http.expectOne('/api/campaigns').flush([]);
    harness.detectChanges();

    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toContain('Your next story');
    await harness.navigateByUrl('/not-a-page');
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toContain('Your next story');
    http.verify();
  });

  it('keeps signed-in players off the sign-in page', async () => {
    storeSession();
    const http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create('/sign-in');
    http.expectOne('/api/campaigns').flush([]);
    harness.detectChanges();

    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toContain('Your next story');
  });
});
