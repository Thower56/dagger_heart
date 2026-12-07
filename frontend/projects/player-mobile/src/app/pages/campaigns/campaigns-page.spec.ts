import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CampaignsPage } from './campaigns-page';

describe('Player companion', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [CampaignsPage],
      providers: [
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

    expect(element.querySelector('.card-title')?.textContent).toContain('The Ashen Coast');
    expect(element.querySelector('.card-body')?.textContent).toContain('A story by the sea.');
  });

  it('explains how to populate an empty directory', () => {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').flush([]);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('.card-body')?.textContent).toContain('Ask your GM');
  });

  it('shows failed requests rather than presenting an empty directory', () => {
    const fixture = TestBed.createComponent(CampaignsPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns').error(new ProgressEvent('error'));
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Cannot reach');
    expect(element.querySelector('.card')).toBeNull();

    element.querySelector<HTMLButtonElement>('button')!.click();
    http.expectOne('/api/campaigns').flush([]);
    fixture.detectChanges();
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });
});
