import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { renderHook, waitFor } from '@testing-library/react';
import { createElement, type ReactNode } from 'react';
import { useApiQuery, apiRequest, ApiError } from './apiClient';

function createQueryWrapper() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const wrapper = ({ children }: { children: ReactNode }) =>
    createElement(QueryClientProvider, { client }, children);
  return { client, wrapper };
}

describe('API client', () => {
  beforeEach(() => {
    vi.stubEnv('VITE_POKEDEXLITE_API_URL', 'https://example.test/api');
  });

  afterEach(() => {
    vi.unstubAllEnvs();
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it('resolves a path against the base URL and parses JSON', async () => {
    // Arrange
    const fetchMock = vi.fn().mockResolvedValue(new Response('{"name":"pikachu"}'));
    vi.stubGlobal('fetch', fetchMock);

    // Act
    const result = await apiRequest<{ name: string }>('/pokemon/25?lang=en');

    // Assert
    expect(result).toEqual({ name: 'pikachu' });
    const [url, init] = fetchMock.mock.calls[0] as [URL, RequestInit];
    expect(url.href).toBe('https://example.test/api/pokemon/25?lang=en');
    expect(new Headers(init.headers).get('Accept')).toBe('application/json');
  });

  it('resolves a path when the base URL already ends with a slash', async () => {
    // Arrange
    vi.stubEnv('VITE_POKEDEXLITE_API_URL', 'https://example.test/api/');
    const fetchMock = vi.fn().mockResolvedValue(new Response('{}'));
    vi.stubGlobal('fetch', fetchMock);

    // Act
    await apiRequest('pokemon');

    // Assert
    const [url] = fetchMock.mock.calls[0] as [URL, RequestInit];
    expect(url.href).toBe('https://example.test/api/pokemon');
  });

  it('preserves request options and caller-supplied headers', async () => {
    // Arrange
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 204 }));
    vi.stubGlobal('fetch', fetchMock);
    const controller = new AbortController();

    // Act
    const result = await apiRequest('pokemon', {
      method: 'POST',
      body: '{"name":"pikachu"}',
      headers: { Accept: 'application/custom', 'Content-Type': 'application/json' },
      signal: controller.signal,
    });

    // Assert
    expect(result).toBeUndefined();
    const init = fetchMock.mock.calls[0][1] as RequestInit;
    expect(init.method).toBe('POST');
    expect(init.body).toBe('{"name":"pikachu"}');
    expect(init.signal).toBe(controller.signal);
    expect(new Headers(init.headers).get('Accept')).toBe('application/custom');
    expect(new Headers(init.headers).get('Content-Type')).toBe('application/json');
  });

  it.each([
    { status: 404, statusText: 'Not Found', body: 'not found' },
    { status: 500, statusText: 'Internal Server Error', body: 'server error' },
  ])('exposes status and response body for HTTP $status', async ({ status, statusText, body }) => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(body, { status, statusText })));

    // Act
    const request = apiRequest('pokemon');

    // Assert
    await expect(request).rejects.toBeInstanceOf(ApiError);
    await expect(request).rejects.toMatchObject({ status, statusText, body });
  });

  it('propagates network and JSON parsing errors', async () => {
    // Arrange
    const networkError = new TypeError('Network failure');
    const fetchMock = vi.fn().mockRejectedValueOnce(networkError).mockResolvedValueOnce(new Response('invalid json'));
    vi.stubGlobal('fetch', fetchMock);

    // Act
    const networkRequest = apiRequest('pokemon');
    const invalidJsonRequest = apiRequest('pokemon');

    // Assert
    await expect(networkRequest).rejects.toBe(networkError);
    await expect(invalidJsonRequest).rejects.toBeInstanceOf(SyntaxError);
  });

  it.each(['https://other.test/data', '//other.test/data', '../outside', '\\other.test/data'])(
    'rejects a path outside the configured base: %s',
    async (path) => {
      // Arrange
      const fetchMock = vi.fn();
      vi.stubGlobal('fetch', fetchMock);

      // Act
      const request = apiRequest(path);

      // Assert
      await expect(request).rejects.toThrow('API path must be relative');
      expect(fetchMock).not.toHaveBeenCalled();
    },
  );

  it.each(['', 'not a URL'])(
    'rejects an invalid API base URL: %s',
    async (baseUrl) => {
      // Arrange
      vi.stubEnv('VITE_POKEDEXLITE_API_URL', baseUrl);

      // Act
      const request = apiRequest('pokemon');

      // Assert
      await expect(request).rejects.toThrow('VITE_POKEDEXLITE_API_URL');
    },
  );

  it('loads and caches query data, forwarding the endpoint and request options', async () => {
    // Arrange
    const fetchMock = vi.fn().mockResolvedValue(new Response('{"name":"pikachu"}'));
    vi.stubGlobal('fetch', fetchMock);
    const { client, wrapper } = createQueryWrapper();

    // Act
    const { result, unmount } = renderHook(
      () => useApiQuery<{ name: string }>(['pokemon', 25], 'pokemon/25', { headers: { 'X-Language': 'en' } }),
      { wrapper },
    );

    // Assert
    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(result.current.data).toEqual({ name: 'pikachu' });
    const [url, init] = fetchMock.mock.calls[0] as [URL, RequestInit];
    expect(url.href).toBe('https://example.test/api/pokemon/25');
    expect(init.method).toBe('GET');
    expect(init.signal).toBeInstanceOf(AbortSignal);
    expect(new Headers(init.headers).get('X-Language')).toBe('en');
    expect(client.getQueryData(['pokemon', 25])).toEqual({ name: 'pikachu' });
    unmount();
    client.clear();
  });

  it('aborts an in-flight fetch when the query is cancelled', async () => {
    // Arrange
    const fetchMock = vi.fn((_url: URL, init: RequestInit) => new Promise<Response>((_resolve, reject) => {
      init.signal?.addEventListener('abort', () => reject(new DOMException('Aborted', 'AbortError')));
    }));
    vi.stubGlobal('fetch', fetchMock);
    const { client, wrapper } = createQueryWrapper();
    const { unmount } = renderHook(() => useApiQuery(['pokemon'], 'pokemon'), { wrapper });
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));
    const signal = fetchMock.mock.calls[0][1].signal;

    // Act
    await client.cancelQueries({ queryKey: ['pokemon'] });

    // Assert
    expect(signal).toBeInstanceOf(AbortSignal);
    expect(signal?.aborted).toBe(true);
    unmount();
    client.clear();
  });

  it('exposes HTTP failures through the query', async () => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('server error', { status: 500 })));
    const { client, wrapper } = createQueryWrapper();

    // Act
    const { result, unmount } = renderHook(() => useApiQuery(['pokemon'], 'pokemon'), { wrapper });

    // Assert
    await waitFor(() => expect(result.current.isError).toBe(true));
    expect(result.current.error).toBeInstanceOf(ApiError);
    expect(result.current.error).toMatchObject({ status: 500, body: 'server error' });
    unmount();
    client.clear();
  });

  it('exposes network failures through the query', async () => {
    // Arrange
    const networkError = new TypeError('Network failure');
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(networkError));
    const { client, wrapper } = createQueryWrapper();

    // Act
    const { result, unmount } = renderHook(() => useApiQuery(['pokemon'], 'pokemon'), { wrapper });

    // Assert
    await waitFor(() => expect(result.current.isError).toBe(true));
    expect(result.current.error).toBe(networkError);
    unmount();
    client.clear();
  });

  it.each([
    { json: 'null', expected: null },
    { json: 'false', expected: false },
    { json: '0', expected: 0 },
  ])('returns and caches the valid falsy JSON value $json', async ({ json, expected }) => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(json)));
    const { client, wrapper } = createQueryWrapper();

    // Act
    const { result, unmount } = renderHook(() => useApiQuery(['value'], 'value'), { wrapper });

    // Assert
    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(result.current.data).toBe(expected);
    expect(client.getQueryData(['value'])).toBe(expected);
    unmount();
    client.clear();
  });

  it('reports empty query responses as errors rather than caching undefined', async () => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })));
    const { client, wrapper } = createQueryWrapper();

    // Act
    const { result, unmount } = renderHook(() => useApiQuery(['empty'], 'empty'), { wrapper });

    // Assert
    await waitFor(() => expect(result.current.isError).toBe(true));
    expect(result.current.error?.message).toBe('Api query returned an empty response!');
    expect(client.getQueryData(['empty'])).toBeUndefined();
    unmount();
    client.clear();
  });

  it.each(['ftp://example.test/api', 'https://user:pass@example.test/api', 'https://example.test/api#fragment'])(
    'rejects unsupported base URL configuration: %s',
    async (baseUrl) => {
      // Arrange
      vi.stubEnv('VITE_POKEDEXLITE_API_URL', baseUrl);
      const fetchMock = vi.fn();
      vi.stubGlobal('fetch', fetchMock);

      // Act
      const request = apiRequest('pokemon');

      // Assert
      await expect(request).rejects.toThrow('VITE_POKEDEXLITE_API_URL');
      expect(fetchMock).not.toHaveBeenCalled();
    },
  );

  it.each(['pokemon\\25', 'https://example.test/api/pokemon'])(
    'rejects an invalid relative endpoint: %s',
    async (endpoint) => {
      // Arrange
      const fetchMock = vi.fn();
      vi.stubGlobal('fetch', fetchMock);

      // Act
      const request = apiRequest(endpoint);

      // Assert
      await expect(request).rejects.toThrow('API path must be relative');
      expect(fetchMock).not.toHaveBeenCalled();
    },
  );

  it('propagates a successful response body read error', async () => {
    // Arrange
    const readError = new Error('Body read failed');
    const response = new Response('{}');
    vi.spyOn(response, 'text').mockRejectedValue(readError);
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(response));

    // Act
    const request = apiRequest('pokemon');

    // Assert
    await expect(request).rejects.toBe(readError);
  });

  it('preserves HTTP status and cause when an error body cannot be read', async () => {
    // Arrange
    const readError = new Error('Body read failed');
    const response = new Response(null, { status: 500, statusText: 'Server Error' });
    vi.spyOn(response, 'text').mockRejectedValue(readError);
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(response));

    // Act
    const request = apiRequest('pokemon');

    // Assert
    await expect(request).rejects.toBeInstanceOf(ApiError);
    await expect(request).rejects.toMatchObject({ status: 500, statusText: 'Server Error', body: undefined, cause: readError });
  });

  it('preserves cancellation while reading an error response', async () => {
    // Arrange
    const controller = new AbortController();
    const abortError = new DOMException('Aborted', 'AbortError');
    const response = new Response(null, { status: 500 });
    vi.spyOn(response, 'text').mockImplementation(() => {
      controller.abort();
      return Promise.reject(abortError);
    });
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(response));

    // Act
    const request = apiRequest('pokemon', { signal: controller.signal });

    // Assert
    await expect(request).rejects.toBe(abortError);
  });

  it('uses a supplied validator for parsed responses and propagates validation failures', async () => {
    // Arrange
    const fetchMock = vi.fn().mockImplementation(() => Promise.resolve(new Response('{"name":"pikachu"}')));
    vi.stubGlobal('fetch', fetchMock);
    const validate = vi.fn((data: unknown) => {
      if (typeof data !== 'object' || data === null || !('name' in data) || typeof data.name !== 'string') {
        throw new Error('Invalid Pokemon');
      }
      return { name: data.name };
    });
    const invalid = vi.fn((): { name: string } => { throw new Error('Invalid Pokemon'); });

    // Act
    const validRequest = apiRequest('pokemon', {}, validate);
    const invalidRequest = apiRequest('pokemon', {}, invalid);

    // Assert
    await expect(validRequest).resolves.toEqual({ name: 'pikachu' });
    expect(validate).toHaveBeenCalledWith({ name: 'pikachu' });
    await expect(invalidRequest).rejects.toThrow('Invalid Pokemon');
  });

  it('exposes invalid JSON through the query', async () => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('invalid json')));
    const { client, wrapper } = createQueryWrapper();

    // Act
    const { result, unmount } = renderHook(() => useApiQuery(['pokemon'], 'pokemon'), { wrapper });

    // Assert
    await waitFor(() => expect(result.current.isError).toBe(true));
    expect(result.current.error).toBeInstanceOf(SyntaxError);
    unmount();
    client.clear();
  });

  it('uses query validation and reports validation errors', async () => {
    // Arrange
    const validationError = new Error('Invalid Pokemon');
    const validate = vi.fn((): { name: string } => { throw validationError; });
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('{}')));
    const { client, wrapper } = createQueryWrapper();

    // Act
    const { result, unmount } = renderHook(
      () => useApiQuery(['pokemon'], 'pokemon', {}, { validate }),
      { wrapper },
    );

    // Assert
    await waitFor(() => expect(result.current.isError).toBe(true));
    expect(validate).toHaveBeenCalledWith({});
    expect(result.current.error).toBe(validationError);
    unmount();
    client.clear();
  });

  it('supports disabling and enabling a query through options', async () => {
    // Arrange
    const fetchMock = vi.fn().mockResolvedValue(new Response('{"name":"pikachu"}'));
    vi.stubGlobal('fetch', fetchMock);
    const { client, wrapper } = createQueryWrapper();
    const { result, rerender, unmount } = renderHook(
      ({ enabled }) => useApiQuery(['pokemon'], 'pokemon', {}, { enabled, staleTime: 60_000 }),
      { wrapper, initialProps: { enabled: false } },
    );
    expect(fetchMock).not.toHaveBeenCalled();
    expect(result.current.fetchStatus).toBe('idle');

    // Act
    rerender({ enabled: true });

    // Assert
    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(result.current.isStale).toBe(false);
    unmount();
    client.clear();
  });

  it('fetches and caches independently when a query key and path change', async () => {
    // Arrange
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(new Response('{"name":"pikachu"}'))
      .mockResolvedValueOnce(new Response('{"name":"bulbasaur"}'));
    vi.stubGlobal('fetch', fetchMock);
    const { client, wrapper } = createQueryWrapper();
    const { result, rerender, unmount } = renderHook(
      ({ id }) => useApiQuery<{ name: string }>(['pokemon', id], `pokemon/${id}`),
      { wrapper, initialProps: { id: 25 } },
    );
    await waitFor(() => expect(result.current.data).toEqual({ name: 'pikachu' }));

    // Act
    rerender({ id: 1 });

    // Assert
    await waitFor(() => expect(result.current.data).toEqual({ name: 'bulbasaur' }));
    expect(fetchMock).toHaveBeenCalledTimes(2);
    const [url] = fetchMock.mock.calls[1] as [URL, RequestInit];
    expect(url.href).toBe('https://example.test/api/pokemon/1');
    expect(client.getQueryData(['pokemon', 25])).toEqual({ name: 'pikachu' });
    expect(client.getQueryData(['pokemon', 1])).toEqual({ name: 'bulbasaur' });
    unmount();
    client.clear();
  });
});
