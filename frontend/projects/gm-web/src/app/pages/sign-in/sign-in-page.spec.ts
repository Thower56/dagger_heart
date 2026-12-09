import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { AUTH_STORAGE_KEY } from '@shared/services/auth.service';
import { SignInPage } from './sign-in-page';

const session = {
  token: 'test-token',
  expiresAt: '2999-01-01T00:00:00Z',
  player: { id: 'p1', name: 'Gwen', email: 'gwen@example.com' },
};

describe('GM sign-in landing page', () => {
  let http: HttpTestingController;
  let navigate: ReturnType<typeof vi.spyOn>;

  function render(returnUrl: string | null = null) {
    TestBed.configureTestingModule({
      imports: [SignInPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}) } },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(SignInPage);
    fixture.detectChanges();
    return fixture;
  }

  function type(element: HTMLElement, selector: string, value: string) {
    const input = element.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  function submit(element: HTMLElement) {
    element.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
  }

  beforeEach(() => localStorage.clear());
  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  it('signs in and continues to the page the GM was trying to reach', async () => {
    const fixture = render('/campaigns');
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('h1')?.textContent).toContain('Run your world');
    type(element, '#auth-email', ' gwen@example.com ');
    type(element, '#auth-password', 'correct horse');
    submit(element);

    const request = http.expectOne('/api/auth/login');
    expect(request.request.body).toEqual({ email: 'gwen@example.com', password: 'correct horse' });
    request.flush(session);

    expect(navigate).toHaveBeenCalledWith('/campaigns');
    expect(JSON.parse(localStorage.getItem(AUTH_STORAGE_KEY)!).player.name).toBe('Gwen');
  });

  it('creates an account from the register tab', async () => {
    const fixture = render();
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    element.querySelectorAll<HTMLButtonElement>('[role="tab"]')[1].click();
    fixture.detectChanges();
    await fixture.whenStable();
    type(element, '#auth-name', 'Gwen');
    type(element, '#auth-email', 'gwen@example.com');
    type(element, '#auth-password', 'correct horse');
    submit(element);

    const request = http.expectOne('/api/auth/register');
    expect(request.request.body).toEqual({ name: 'Gwen', email: 'gwen@example.com', password: 'correct horse' });
    request.flush(session, { status: 201, statusText: 'Created' });

    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('explains wrong credentials and keeps the GM on the page', async () => {
    const fixture = render();
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    type(element, '#auth-email', 'gwen@example.com');
    type(element, '#auth-password', 'wrong password');
    submit(element);
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });
    fixture.detectChanges();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('do not match');
    expect(navigate).not.toHaveBeenCalled();
  });

  it('rejects a short password without calling the API', async () => {
    const fixture = render();
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    type(element, '#auth-email', 'gwen@example.com');
    type(element, '#auth-password', 'short');
    submit(element);
    fixture.detectChanges();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('password of 8-128');
  });
});
