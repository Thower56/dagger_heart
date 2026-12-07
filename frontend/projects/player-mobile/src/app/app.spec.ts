import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';

describe('Player routing', () => {
  it('redirects the root and unknown paths to the lazy campaign page', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create('/');
    http.expectOne('/api/campaigns').flush([]);
    harness.detectChanges();

    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toContain('Adventure awaits');
    await harness.navigateByUrl('/not-a-page');
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toContain('Adventure awaits');
    http.verify();
  });
});
