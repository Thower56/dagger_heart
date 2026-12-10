import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, input } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { Campaign } from '@shared/models/campaign';
import { CampaignMap } from '@shared/models/campaign-map';
import { MapViewer } from '../../components/map-viewer/map-viewer';
import { CampaignPage } from './campaign-page';

// jsdom cannot load images or lay out a Leaflet map, so the viewer is replaced by a stub.
@Component({ selector: 'app-map-viewer', template: '<div class="map-stub">{{ imageUrl() }}</div>' })
class MapViewerStub {
  readonly imageUrl = input.required<string>();
}

const campaign: Campaign = {
  id: 'c1',
  name: 'The Ashen Coast',
  description: 'A story by the sea.',
  createdAt: '2026-12-01T12:00:00Z',
  archivedAt: null,
  role: 'gm',
  inviteCode: 'ABCDE23456',
};
const worldMap: CampaignMap = { id: 'm1', name: 'World', isRevealed: false, createdAt: '2026-12-02T12:00:00Z' };

describe('GM campaign map page', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    let next = 0;
    vi.spyOn(URL, 'createObjectURL').mockImplementation(() => `blob:map-${++next}`);
    vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);
    TestBed.configureTestingModule({
      imports: [CampaignPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'c1' }) } } },
      ],
    }).overrideComponent(CampaignPage, { remove: { imports: [MapViewer] }, add: { imports: [MapViewerStub] } });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify({ ignoreCancelled: true });
    vi.restoreAllMocks();
  });

  function render(maps: CampaignMap[]) {
    const fixture = TestBed.createComponent(CampaignPage);
    fixture.detectChanges();
    http.expectOne('/api/campaigns/c1').flush(campaign);
    http.expectOne('/api/campaigns/c1/maps').flush(maps);
    fixture.detectChanges();
    return fixture;
  }

  it('opens on the first map, fetched privately with the token', () => {
    const fixture = render([worldMap]);
    const image = http.expectOne('/api/campaigns/c1/maps/m1/image');
    expect(image.request.responseType).toBe('blob');
    image.flush(new Blob(['png']));
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('h1')?.textContent).toContain('The Ashen Coast');
    expect(element.querySelector('.map-stub')?.textContent).toContain('blob:map-1');
    expect(element.querySelector('.list-group-item.active')?.textContent).toContain('World');
    expect(element.querySelector('.invite-code')?.textContent).toContain('ABCDE-23456');
  });

  it('invites the GM to upload a first map, then shows it', async () => {
    const fixture = render([]);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    expect(element.querySelector('.empty-map')?.textContent).toContain('No map yet');

    const file = new File(['png'], 'world.png', { type: 'image/png' });
    const input = element.querySelector<HTMLInputElement>('#map-file')!;
    Object.defineProperty(input, 'files', { value: [file] });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    element.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));

    const upload = http.expectOne('/api/campaigns/c1/maps');
    expect(upload.request.method).toBe('POST');
    expect(((upload.request.body as FormData).get('file') as File).name).toBe('world.png');
    upload.flush(worldMap, { status: 201, statusText: 'Created' });
    http.expectOne('/api/campaigns/c1/maps/m1/image').flush(new Blob(['png']));
    fixture.detectChanges();

    expect(element.querySelector('.map-stub')).not.toBeNull();
    expect(element.querySelector('.empty-map')).toBeNull();
  });

  it('rejects files that are not map images before uploading', () => {
    const fixture = render([]);
    const element: HTMLElement = fixture.nativeElement;
    const input = element.querySelector<HTMLInputElement>('#map-file')!;
    Object.defineProperty(input, 'files', { value: [new File(['<svg/>'], 'map.svg', { type: 'image/svg+xml' })] });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(element.querySelector('.upload-error')?.textContent).toContain('PNG, JPEG, or WebP');
    expect(element.querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBe(true);
  });

  it('explains when the campaign is missing or not run by this GM', () => {
    const fixture = TestBed.createComponent(CampaignPage);
    fixture.detectChanges();
    // The first failure cancels the paired maps request, as forkJoin does.
    http.expectOne('/api/campaigns/c1').flush(null, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain('not its GM');
  });
});
