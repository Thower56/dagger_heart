import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AUTH_STORAGE_KEY } from '@shared/services/auth.service';
import { routes } from './app.routes';

describe('Player routing', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => localStorage.clear());

  it('sends signed-out players to the sign-in landing page', async () => {
    const harness = await RouterTestingHarness.create('/');

    expect(harness.routeNativeElement?.querySelector('app-sign-in-form')).not.toBeNull();
    expect(TestBed.inject(Router).url).toBe('/sign-in?returnUrl=%2Fcampaigns');
    TestBed.inject(HttpTestingController).verify();
  });

  it('redirects the root and unknown paths to the lazy campaign page when signed in', async () => {
    localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify({
      token: 'test-token',
      expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
      player: { id: 'p1', name: 'Pip', email: 'pip@example.com' },
    }));
    const http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create('/');
    http.expectOne('/api/campaigns').flush([]);
    harness.detectChanges();

    expect(harness.routeNativeElement?.querySelector('#join-heading')).not.toBeNull();
    await harness.navigateByUrl('/not-a-page');
    expect(harness.routeNativeElement?.querySelector('#join-heading')).not.toBeNull();
    http.verify();
  });
});
