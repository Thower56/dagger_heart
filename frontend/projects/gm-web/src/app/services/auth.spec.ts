import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthSession } from '@shared/models/auth';
import { safeReturnUrl } from '@shared/services/auth.guards';
import { authInterceptor } from '@shared/services/auth.interceptor';
import { AUTH_STORAGE_KEY, AuthService } from '@shared/services/auth.service';

const session = (expiresInMs = 3_600_000): AuthSession => ({
  token: 'test-token',
  expiresAt: new Date(Date.now() + expiresInMs).toISOString(),
  player: { id: 'p1', name: 'Gwen', email: 'gwen@example.com' },
});

function setup() {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
    ],
  });
  return {
    auth: TestBed.inject(AuthService),
    http: TestBed.inject(HttpClient),
    backend: TestBed.inject(HttpTestingController),
  };
}

describe('Auth service', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  it('stores the session after signing in and clears it on sign-out', () => {
    const { auth, backend } = setup();

    auth.login({ email: 'gwen@example.com', password: 'correct horse' }).subscribe();
    const request = backend.expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    request.flush(session());

    expect(auth.isSignedIn()).toBe(true);
    expect(auth.player()?.name).toBe('Gwen');
    expect(JSON.parse(localStorage.getItem(AUTH_STORAGE_KEY)!).token).toBe('test-token');

    auth.signOut();
    expect(auth.isSignedIn()).toBe(false);
    expect(localStorage.getItem(AUTH_STORAGE_KEY)).toBeNull();
  });

  it('restores a stored session but discards expired or malformed ones', () => {
    localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session(-1000)));
    expect(setup().auth.isSignedIn()).toBe(false);
    expect(localStorage.getItem(AUTH_STORAGE_KEY)).toBeNull();

    TestBed.resetTestingModule();
    localStorage.setItem(AUTH_STORAGE_KEY, '{not json');
    expect(setup().auth.isSignedIn()).toBe(false);

    TestBed.resetTestingModule();
    localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session()));
    expect(setup().auth.token()).toBe('test-token');
  });
});

describe('Auth interceptor', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  it('adds the bearer token to API requests only', () => {
    localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session()));
    const { http, backend } = setup();

    http.get('/api/campaigns').subscribe();
    http.get('https://elsewhere.example/data').subscribe();

    expect(backend.expectOne('/api/campaigns').request.headers.get('Authorization')).toBe('Bearer test-token');
    expect(backend.expectOne('https://elsewhere.example/data').request.headers.has('Authorization')).toBe(false);
    backend.verify();
  });

  it('signs out and returns to sign-in when the API rejects the token', async () => {
    localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session()));
    const { auth, http, backend } = setup();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    http.get('/api/campaigns').subscribe({ error: () => undefined });
    backend.expectOne('/api/campaigns').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isSignedIn()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/sign-in'], expect.anything());
  });

  it('leaves the session alone when a sign-in attempt is rejected', () => {
    const { auth, backend } = setup();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate');

    auth.login({ email: 'gwen@example.com', password: 'wrong password' }).subscribe({ error: () => undefined });
    backend.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(navigate).not.toHaveBeenCalled();
  });
});

describe('Return URLs', () => {
  it('only follows paths inside the app', () => {
    expect(safeReturnUrl('/campaigns')).toBe('/campaigns');
    expect(safeReturnUrl('//evil.example')).toBe('/');
    expect(safeReturnUrl('https://evil.example')).toBe('/');
    expect(safeReturnUrl('/sign-in')).toBe('/');
    expect(safeReturnUrl(null)).toBe('/');
  });
});
