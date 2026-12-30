import { useQuery, type QueryKey, type UseQueryOptions } from '@tanstack/react-query';

/*
 * The generic response validator.
 */
export type ResponseValidator<T> = (data: unknown) => T;

/*
 * The options for the useApiQuery hook, excluding queryKey and queryFn which are provided by the hook itself.
 */
export type ApiQueryOptions<T> = Omit<UseQueryOptions<T, Error, T, QueryKey>, 'queryKey' | 'queryFn'> & {
  validate?: ResponseValidator<T>;
};

/*
 * A custom error class for Api request failures, containing the HTTP status, status text, and response body.
 */
export class ApiError extends Error {
  readonly status: number;
  readonly statusText: string;
  readonly body: string | undefined;

  constructor(response: Response, body: string | undefined, cause?: unknown) {
    super(`Api request failed with status ${response.status}.`, { cause });

    this.name = 'ApiError';
    this.status = response.status;
    this.statusText = response.statusText;
    this.body = body;
  }
}

/*
 * Constructs a full Url for the given Api endpoint, validating the base Url, and ensuring the endpoint is relative.
 */
function getApiUrl(endpoint: string): URL {
  const configuredUrl = import.meta.env.VITE_POKEDEXLITE_API_URL;

  if (!configuredUrl) {
    throw new Error('VITE_POKEDEXLITE_API_URL must be configured');
  }

  let baseUrl: URL;
  try {
    baseUrl = new URL(configuredUrl);
  } catch {
    throw new Error('VITE_POKEDEXLITE_API_URL must be an absolute HTTP(S) URL');
  }

  if (!['http:', 'https:'].includes(baseUrl.protocol) || baseUrl.username || baseUrl.password || baseUrl.search || baseUrl.hash) {
    throw new Error('VITE_POKEDEXLITE_API_URL must be an HTTP(S) URL without credentials, a query, or a fragment');
  }

  if (!baseUrl.pathname.endsWith('/')) {
    baseUrl.pathname += '/';
  }

  if (endpoint.startsWith('//') || endpoint.includes('\\') || /^[a-z][a-z\d+.-]*:/i.test(endpoint)) {
    throw new Error('API path must be relative to the configured base URL');
  }

  const url = new URL(endpoint.replace(/^\//, ''), baseUrl);
  if (url.origin !== baseUrl.origin || !url.pathname.startsWith(baseUrl.pathname)) {
    throw new Error('API path must be relative to the configured base URL');
  }

  return url;
}

/*
 * Makes an Api request to the given endpoint, returning the parsed JSON response, or throwing an ApiError if the request fails.
 */
export async function apiRequest<T>(
  endpoint: string,
  init: RequestInit = {},
  validate?: ResponseValidator<T>,
): Promise<T | undefined> {
  const headers = new Headers(init.headers);
  if (!headers.has('Accept')) {
    headers.set('Accept', 'application/json');
  }

  const response = await fetch(getApiUrl(endpoint), { ...init, headers });

  if (!response.ok) {
    let body: string;
    try {
      body = await response.text();
    } catch (error) {
      if (init.signal?.aborted) {
        throw error;
      }
      throw new ApiError(response, undefined, error);
    }
    throw new ApiError(response, body);
  }

  const body = await response.text();
  if (body === '') {
    return undefined;
  }

  const data: unknown = JSON.parse(body);
  return validate ? validate(data) : data as T;
}

/*
 * A React hook that wraps the useQuery hook from react-query, making an Api request to the given endpoint, and returning the parsed JSON response.  
 */
export function useApiQuery<T>(
  queryKey: QueryKey,
  path: string,
  init: Omit<RequestInit, 'method' | 'body' | 'signal'> = {},
  options: ApiQueryOptions<T> = {},
) {
  const { validate, ...queryOptions } = options;

  return useQuery({
    ...queryOptions,
    queryKey,
    queryFn: async ({ signal }) => {
      const data = await apiRequest<T>(path, { ...init, method: 'GET', signal }, validate);

      if (data === undefined) {
        throw new Error('Api query returned an empty response!');
      }

      return data;
    },
  });
}
