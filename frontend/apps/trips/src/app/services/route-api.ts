import type { LineString } from 'geojson';

export type Coordinates = [longitude: number, latitude: number];

interface Route {
  geometry: LineString;
  distance: number;
  duration: number;
}

type RouteResult = { route: Route } | { error: string };

export async function fetchRoute(
  locations: readonly Coordinates[],
  signal: AbortSignal,
): Promise<RouteResult> {
  const response = await fetch('/routing/route', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    signal,
    body: JSON.stringify({
      locations: locations.map(([lon, lat]) => ({ lon, lat })),
      costing: 'auto',
      format: 'osrm',
      shape_format: 'geojson',
      directions_type: 'none',
    }),
  });
  if (response.status >= 500) {
    return {
      error:
        'Silnik tras jest chwilowo niedostępny. Spróbuj ponownie za chwilę.',
    };
  }

  const result = await response.json();

  if (result.code === 'NoSegment' || result.code === 'NoRoute') {
    return { error: 'Nie znaleziono trasy samochodowej między tymi punktami.' };
  }

  const route: Route | undefined = result.routes?.[0];
  if (
    !response.ok ||
    route?.geometry?.type !== 'LineString' ||
    route.geometry.coordinates.length < 2
  ) {
    throw new Error('Nie udało się wyznaczyć trasy. Spróbuj ponownie.');
  }

  return { route };
}
