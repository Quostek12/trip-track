import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';
import type { FeatureCollection, LineString, Point } from 'geojson';
import {
  addProtocol,
  type GeoJSONSource,
  LngLatBounds,
  Map,
  NavigationControl,
  setWorkerUrl,
} from 'maplibre-gl';
import { PMTiles, Protocol } from 'pmtiles';
import {
  fetchCatalog,
  type Resource,
  type Worker,
} from '../services/route-catalog';
import { type Coordinates, fetchRoute } from '../services/route-api';
import { routeSource, tripMapStyle } from './trip-map-style';

interface Trip {
  city: string;
  coordinates: Coordinates;
  date: string;
  day: number;
  month: string;
  description: string;
  planned: boolean;
}

const archive = new PMTiles(
  new URL('./maps/poland.pmtiles', import.meta.url).href,
);
const protocol = new Protocol();
protocol.add(archive);
addProtocol('pmtiles', protocol.tile);

type Endpoint = 'A' | 'B';
interface Stop {
  id: number;
  coordinates?: Coordinates;
}

const polandBounds = new LngLatBounds([14.12, 49.0], [24.16, 54.85]);
const coordinatesFormat = new Intl.NumberFormat('pl', {
  minimumFractionDigits: 4,
  maximumFractionDigits: 4,
});
const distanceFormat = new Intl.NumberFormat('pl', {
  style: 'unit',
  unit: 'kilometer',
  maximumFractionDigits: 1,
});
const durationFormat = new Intl.NumberFormat('pl', {
  style: 'unit',
  unit: 'minute',
  maximumFractionDigits: 0,
});

@Component({
  selector: 'tt-trips-main-page',
  imports: [],
  templateUrl: './main-page.html',
  styleUrl: './main-page.scss',
})
export class MainPage {
  private readonly destroyRef = inject(DestroyRef);
  private readonly mapContainer =
    viewChild.required<ElementRef<HTMLDivElement>>('mapContainer');
  private map?: Map;
  private routeRequest?: AbortController;
  private routeLine?: LineString;
  private nextStopId = 0;
  private readonly catalogRequest = new AbortController();

  protected readonly mapStyles = inject(
    DomSanitizer,
  ).bypassSecurityTrustResourceUrl(
    new URL('./maps/maplibre-gl.css', import.meta.url).href,
  );
  protected readonly mapReady = signal(false);
  protected readonly mapError = signal('');
  protected readonly selecting = signal<Endpoint | number | null>(null);
  protected readonly points = signal<Partial<Record<Endpoint, Coordinates>>>(
    {},
  );
  protected readonly stops = signal<Stop[]>([]);
  protected readonly workers = signal<Worker[] | null>(null);
  protected readonly resources = signal<Resource[] | null>(null);
  protected readonly equipment = computed(() =>
    this.resources()?.filter((resource) => resource.type !== 'Car'),
  );
  protected readonly cars = computed(() =>
    this.resources()?.filter((resource) => resource.type === 'Car'),
  );
  protected readonly workerError = signal('');
  protected readonly resourceError = signal('');
  protected readonly canCalculate = computed(
    () =>
      this.mapReady() &&
      !!this.points().A &&
      !!this.points().B &&
      this.stops().every((stop) => !!stop.coordinates) &&
      !this.routing(),
  );
  protected readonly routing = signal(false);
  protected readonly routeStatus = signal('');
  protected readonly trips: readonly Trip[] = [
    {
      city: 'Kraków',
      coordinates: [19.94498, 50.06465],
      date: '2026-12-14',
      day: 14,
      month: 'gru',
      description: 'Delegacja służbowa · 14–16 grudnia 2026',
      planned: true,
    },
    {
      city: 'Gdańsk',
      coordinates: [18.64664, 54.35203],
      date: '2026-12-21',
      day: 21,
      month: 'gru',
      description: 'Spotkanie zespołu · 21 grudnia 2026',
      planned: true,
    },
    {
      city: 'Wrocław',
      coordinates: [17.03854, 51.10789],
      date: '2026-11-26',
      day: 26,
      month: 'lis',
      description: 'Warsztaty · 26–27 listopada 2026',
      planned: false,
    },
  ];

  constructor() {
    afterNextRender(() => {
      void this.initializeMap();
      void this.loadCatalog();
    });
    this.destroyRef.onDestroy(() => {
      this.catalogRequest.abort();
      this.routeRequest?.abort();
      this.map?.remove();
    });
  }

  protected showOnMap(trip: Trip): void {
    this.mapContainer().nativeElement.scrollIntoView({ block: 'nearest' });
    this.map?.flyTo({ center: trip.coordinates, zoom: 11 });
  }

  protected selectPoint(point: Endpoint | number): void {
    this.selecting.set(this.selecting() === point ? null : point);
    this.updateCursor();
  }

  protected addStop(): void {
    const id = ++this.nextStopId;
    this.stops.update((stops) => [...stops, { id }]);
    this.selectPoint(id);
    this.resetRoute();
  }

  protected removeStop(id: number): void {
    this.stops.update((stops) => stops.filter((stop) => stop.id !== id));
    if (this.selecting() === id) {
      this.selectPoint(id);
    }
    this.resetRoute();
  }

  protected formatPoint(point: Coordinates | undefined): string {
    return point
      ? point.map((value) => coordinatesFormat.format(value)).join(' / ')
      : 'Wybierz na mapie';
  }

  protected clearRoute(): void {
    this.points.set({});
    this.stops.set([]);
    this.selecting.set(null);
    this.updateCursor();
    this.resetRoute();
  }

  protected setPointAtCenter(event: Event): void {
    const map = this.map;
    if (map && event.target === map.getCanvas() && this.selecting() !== null) {
      event.preventDefault();
      const { lng, lat } = map.getCenter().wrap();
      this.setRoutePoint([lng, lat]);
    }
  }

  protected async calculateRoute(): Promise<void> {
    const { A, B } = this.points();
    if (!A || !B || !this.canCalculate()) {
      return;
    }

    const waypoints = this.stops().flatMap(({ coordinates }) =>
      coordinates ? [coordinates] : [],
    );
    this.selecting.set(null);
    this.updateCursor();
    this.resetRoute();
    const request = new AbortController();
    this.routeRequest = request;
    this.routing.set(true);

    try {
      const result = await fetchRoute([A, ...waypoints, B], request.signal);
      if (request.signal.aborted) {
        return;
      }

      if ('error' in result) {
        this.routeStatus.set(result.error);
        return;
      }

      const { route } = result;
      this.routeLine = route.geometry;
      this.drawRoute();
      const bounds = new LngLatBounds(A, B);
      for (const [longitude, latitude] of route.geometry.coordinates) {
        bounds.extend([longitude, latitude]);
      }
      this.map?.fitBounds(bounds, { padding: 48, maxZoom: 15 });
      this.routeStatus.set(
        `${distanceFormat.format(route.distance / 1000)} · ${durationFormat.format(route.duration / 60)}`,
      );
    } catch {
      if (!request.signal.aborted) {
        this.routeStatus.set(
          'Nie udało się wyznaczyć trasy. Sprawdź punkty i spróbuj ponownie.',
        );
      }
    } finally {
      if (this.routeRequest === request) {
        this.routeRequest = undefined;
        this.routing.set(false);
      }
    }
  }

  private setRoutePoint(coordinates: Coordinates): void {
    const point = this.selecting();
    if (point === null) {
      return;
    }
    if (typeof point === 'number') {
      this.stops.update((stops) =>
        stops.map((stop) =>
          stop.id === point ? { ...stop, coordinates } : stop,
        ),
      );
    } else {
      this.points.update((points) => ({ ...points, [point]: coordinates }));
    }
    this.selecting.set(point === 'A' && !this.points().B ? 'B' : null);
    this.updateCursor();
    this.resetRoute();
  }

  private async loadCatalog(): Promise<void> {
    const signal = this.catalogRequest.signal;
    await Promise.all([
      fetchCatalog<Worker>('workers', signal)
        .then((workers) => this.workers.set(workers))
        .catch((error: Error) => {
          if (!signal.aborted) this.workerError.set(error.message);
        }),
      fetchCatalog<Resource>('resources', signal)
        .then((resources) => this.resources.set(resources))
        .catch((error: Error) => {
          if (!signal.aborted) this.resourceError.set(error.message);
        }),
    ]);
  }

  private resetRoute(): void {
    this.routeRequest?.abort();
    this.routeRequest = undefined;
    this.routing.set(false);
    this.routeStatus.set('');
    this.routeLine = undefined;
    this.drawRoute();
  }

  private updateCursor(): void {
    const canvas = this.map?.getCanvas();
    if (canvas) {
      canvas.style.cursor = this.selecting() ? 'crosshair' : '';
    }
  }

  private drawRoute(): void {
    const data: FeatureCollection<LineString | Point> = {
      type: 'FeatureCollection',
      features: [],
    };
    if (this.routeLine) {
      data.features.push({
        type: 'Feature',
        geometry: this.routeLine,
        properties: {},
      });
    }
    for (const [label, coordinates] of Object.entries(this.points())) {
      data.features.push({
        type: 'Feature',
        geometry: { type: 'Point', coordinates },
        properties: { label },
      });
    }
    this.map?.getSource<GeoJSONSource>(routeSource)?.setData(data);
  }

  private async initializeMap(): Promise<void> {
    try {
      await archive.getHeader();
      if (this.destroyRef.destroyed) {
        return;
      }

      setWorkerUrl(
        new URL('./maps/maplibre-gl-worker.mjs', import.meta.url).href,
      );
      const map = new Map({
        container: this.mapContainer().nativeElement,
        bounds: polandBounds,
        fitBoundsOptions: { padding: 24 },
        renderWorldCopies: false,
        scrollZoom: false,
        style: tripMapStyle(archive.source.getKey()),
      });
      this.map = map;
      map.on('click', ({ lngLat }) => {
        const { lng, lat } = lngLat.wrap();
        this.setRoutePoint([lng, lat]);
      });
      map.addControl(
        new NavigationControl({ showCompass: false }),
        'top-right',
      );
      const limitZoom = () => {
        const countryView = map.cameraForBounds(polandBounds, { padding: 24 });
        if (countryView?.zoom !== undefined) {
          map.setMinZoom(Math.max(0, countryView.zoom));
        }
      };
      limitZoom();
      map.on('resize', limitZoom);
      map.once('load', () => {
        this.mapError.set('');
        this.mapReady.set(true);
      });
      map.on('error', () => {
        if (!this.mapReady()) {
          this.mapError.set('Nie udało się wczytać mapy wyjazdów.');
        }
      });
    } catch {
      if (!this.destroyRef.destroyed) {
        this.mapError.set('Nie udało się uruchomić mapy wyjazdów.');
      }
    }
  }
}
