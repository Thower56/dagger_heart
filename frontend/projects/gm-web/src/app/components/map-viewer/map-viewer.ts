import { afterNextRender, Component, effect, ElementRef, input, OnDestroy, viewChild } from '@angular/core';
import * as L from 'leaflet';

/**
 * Shows one uploaded map image with pan and zoom. Fantasy maps are flat pictures, so the map uses
 * Leaflet's simple pixel coordinate system instead of real-world latitude and longitude.
 */
@Component({
  selector: 'app-map-viewer',
  template: `<div #host class="map-host" role="application" aria-label="Campaign map. Drag to pan, scroll or pinch to zoom."></div>`,
  styles: `
    :host { display: block; }
    .map-host { height: 100%; min-height: 420px; background: var(--bs-secondary-bg); }
  `,
})
export class MapViewer implements OnDestroy {
  /** An object URL (or any URL) for the map image. */
  readonly imageUrl = input.required<string>();

  private readonly host = viewChild.required<ElementRef<HTMLElement>>('host');
  private map?: L.Map;
  private overlay?: L.ImageOverlay;

  constructor() {
    loadLeafletStylesheet();
    afterNextRender(() => {
      this.map = L.map(this.host().nativeElement, {
        crs: L.CRS.Simple,
        minZoom: -5,
        maxZoom: 3,
        zoomSnap: 0.25,
        attributionControl: false,
      });
      this.show(this.imageUrl());
    });
    effect(() => {
      const url = this.imageUrl();
      if (this.map) this.show(url);
    });
  }

  ngOnDestroy(): void {
    this.map?.remove();
  }

  private show(url: string): void {
    // The image's real size defines the map's coordinate space, so load it before placing it.
    const image = new Image();
    image.onload = () => {
      if (!this.map || this.imageUrl() !== url) return;
      const bounds = L.latLngBounds([0, 0], [image.naturalHeight, image.naturalWidth]);
      this.overlay?.remove();
      this.overlay = L.imageOverlay(url, bounds).addTo(this.map);
      this.map.setMaxBounds(bounds.pad(0.5));
      this.map.fitBounds(bounds);
    };
    image.src = url;
  }
}

/** leaflet.css is built as a separate, non-injected bundle (angular.json) and loaded only when a map is shown. */
function loadLeafletStylesheet(): void {
  if (document.head.querySelector('link[data-leaflet]')) return;
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = 'leaflet.css';
  link.dataset['leaflet'] = '';
  document.head.appendChild(link);
}
