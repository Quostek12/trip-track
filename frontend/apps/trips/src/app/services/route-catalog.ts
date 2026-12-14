export interface Worker {
  id: string;
  firstName: string;
  lastName: string;
}

export interface Resource {
  id: string;
  name: string;
  serialNumber?: string | null;
  type: 'Tool' | 'Consumable' | 'Car';
}

export async function fetchCatalog<T>(
  catalog: 'workers' | 'resources',
  signal: AbortSignal,
): Promise<T[]> {
  const { accessToken } =
    JSON.parse(sessionStorage.getItem('triptrack.auth') ?? '{}') ?? {};
  if (!accessToken) {
    throw new Error('Zaloguj się, aby wczytać listę.');
  }

  const unavailable = 'Nie udało się wczytać listy.';
  const response = await fetch('/api/' + catalog, {
    headers: { Authorization: 'Bearer ' + accessToken },
    signal,
  }).catch(() => {
    throw new Error(unavailable);
  });
  if (response.status === 401) {
    throw new Error('Sesja wygasła. Zaloguj się ponownie.');
  }
  if (!response.ok) {
    throw new Error(unavailable);
  }

  return response.json();
}
