import { GRAYSCALE, layers } from '@protomaps/basemaps';
import type { StyleSpecification } from 'maplibre-gl';

export const routeSource = 'trip-route';
const basemapLayers = new Set([
  'background',
  'earth',
  'water',
  'boundaries_country',
  'buildings',
  'roads_minor',
  'roads_major',
  'roads_highway',
  'roads_bridges_highway',
  'places_locality',
  'places_country',
]);
const basemap = {
  ...GRAYSCALE,
  background: '#e1e8ed',
  earth: '#f1f3f4',
  water: '#e1e8ed',
  buildings: '#e3e7ea',
  minor_a: '#d9dfe4',
  minor_b: '#d9dfe4',
  major: '#c4cdd5',
  highway: '#a7b5c3',
  bridges_highway: '#a7b5c3',
  boundaries: '#bac5cf',
  city_label: '#475569',
  city_label_halo: '#f1f3f4',
};

export function tripMapStyle(archiveUrl: string): StyleSpecification {
  const source = 'protomaps';
  const assets = 'https://protomaps.github.io/basemaps-assets';
  return {
    version: 8,
    glyphs: `${assets}/fonts/{fontstack}/{range}.pbf`,
    sprite: `${assets}/sprites/v4/grayscale`,
    sources: {
      [source]: {
        type: 'vector',
        url: `pmtiles://${archiveUrl}`,
        attribution:
          '© <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
      },
      [routeSource]: {
        type: 'geojson',
        data: { type: 'FeatureCollection', features: [] },
      },
    },
    layers: [
      ...layers(source, basemap, { lang: 'pl' }).filter(({ id }) =>
        basemapLayers.has(id),
      ),
      {
        id: 'trip-route-outline',
        type: 'line',
        source: routeSource,
        filter: ['==', ['geometry-type'], 'LineString'],
        layout: { 'line-cap': 'round', 'line-join': 'round' },
        paint: { 'line-color': '#fff', 'line-width': 8 },
      },
      {
        id: 'trip-route-line',
        type: 'line',
        source: routeSource,
        filter: ['==', ['geometry-type'], 'LineString'],
        layout: { 'line-cap': 'round', 'line-join': 'round' },
        paint: { 'line-color': '#155ecc', 'line-width': 5 },
      },
      {
        id: 'trip-route-endpoints',
        type: 'circle',
        source: routeSource,
        filter: ['==', ['geometry-type'], 'Point'],
        paint: {
          'circle-radius': 11,
          'circle-color': '#155ecc',
          'circle-stroke-width': 2,
          'circle-stroke-color': '#fff',
        },
      },
      {
        id: 'trip-route-labels',
        type: 'symbol',
        source: routeSource,
        filter: ['==', ['geometry-type'], 'Point'],
        layout: {
          'text-field': ['get', 'label'],
          'text-font': ['Noto Sans Medium'],
          'text-size': 12,
          'text-allow-overlap': true,
        },
        paint: { 'text-color': '#fff' },
      },
    ],
  };
}
