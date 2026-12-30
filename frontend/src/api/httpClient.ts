import { ApiError } from './errors';
import type { ProblemDetails } from './types';

const DEFAULT_API_BASE_URL = 'http://localhost:8080';

export const getApiBaseUrl = (): string => {
  const configured = import.meta.env.VITE_API_BASE_URL as string | undefined;

  if (configured && configured.trim().length > 0) {
    return configured.replace(/\/+$/, '');
  }

  return DEFAULT_API_BASE_URL;
}

const createCorrelationId = (): string => {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }

  return `${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

const parseErrorResponse = async (response: Response): Promise<ApiError> => {
  const contentType = response.headers.get('content-type') ?? '';

  if (contentType.includes('json')) {
    try {
      const problem = (await response.json()) as ProblemDetails;

      return new ApiError(response.status, problem);
    } catch {
      return new ApiError(response.status, { status: response.status });
    }
  }

  return new ApiError(response.status, {
    status: response.status,
    title: response.statusText || undefined,
  });
}

export const requestJson = async <T,>(path: string, init: RequestInit = {}): Promise<T> => {
  const url = `${getApiBaseUrl()}${path}`;
  const headers = new Headers(init.headers);

  if (!headers.has('Accept')) {
    headers.set('Accept', 'application/json');
  }

  if (init.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  if (!headers.has('X-Correlation-Id')) {
    headers.set('X-Correlation-Id', createCorrelationId());
  }

  const response = await fetch(url, {
    ...init,
    headers,
  });

  if (!response.ok) {
    throw await parseErrorResponse(response);
  }

  return (await response.json()) as T;
}
