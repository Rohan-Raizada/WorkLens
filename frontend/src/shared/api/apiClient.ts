import { ApiError, type FieldErrors } from '@/shared/api/ApiError';
import { API_BASE, ApiRoutes } from '@/shared/constants/apiRoutes';
import { ErrorCodes } from '@/shared/constants/errorCodes';

const UNAUTHORIZED = 401;
const NO_CONTENT = 204;

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE';
  body?: unknown;
  /** The version being replaced, so that someone else's change is not overwritten. */
  ifMatch?: string;
}

// The access token is kept in memory only, never in web storage (AUTH-01 rule 9).
let accessToken: string | null = null;
let pendingRefresh: Promise<boolean> | null = null;
let notifyExpired: () => void = () => undefined;

export const setAccessToken = (token: string | null): void => {
  accessToken = token;
};

export const onSessionExpired = (listener: () => void): void => {
  notifyExpired = listener;
};

export const resetApiClient = (): void => {
  accessToken = null;
  pendingRefresh = null;
  notifyExpired = () => undefined;
};

function headersFor({ body, ifMatch }: RequestOptions): Record<string, string> {
  const headers: Record<string, string> = { 'X-WL-Client': 'web' };
  if (accessToken !== null) headers['Authorization'] = `Bearer ${accessToken}`;
  if (body !== undefined && !(body instanceof FormData)) {
    headers['Content-Type'] = 'application/json';
  }
  if (ifMatch !== undefined) headers['If-Match'] = `"${ifMatch}"`;
  return headers;
}

function send(path: string, options: RequestOptions): Promise<Response> {
  const { method = 'GET', body } = options;
  const init: RequestInit = { method, headers: headersFor(options), credentials: 'same-origin' };
  if (body !== undefined) init.body = body instanceof FormData ? body : JSON.stringify(body);
  return fetch(`${API_BASE}${path}`, init);
}

async function toError(response: Response): Promise<ApiError> {
  const problem = (await response.json().catch(() => ({}))) as {
    errorCode?: string;
    errors?: FieldErrors;
  };
  return new ApiError(response.status, problem.errorCode ?? ErrorCodes.Network, {
    fieldErrors: problem.errors,
    retryAfterSeconds: Number(response.headers.get('Retry-After')) || 0,
  });
}

async function requestNewToken(canRetry: boolean): Promise<boolean> {
  const response = await send(ApiRoutes.Refresh, { method: 'POST' });
  if (response.ok) {
    const { accessToken: token } = (await response.json()) as { accessToken: string };
    setAccessToken(token);
    return true;
  }

  // Only a 401 means the session is over. A server fault must not sign anyone out.
  if (response.status === UNAUTHORIZED) return false;

  // Another tab rotated the cookie a moment ago; the new cookie is already in place.
  const error = await toError(response);
  if (error.code === ErrorCodes.RefreshRace && canRetry) return requestNewToken(false);
  throw error;
}

/** Concurrent callers share one refresh, so a rotating cookie is never used twice. */
export function refreshSession(): Promise<boolean> {
  pendingRefresh ??= requestNewToken(true).finally(() => {
    pendingRefresh = null;
  });
  return pendingRefresh;
}

async function sendWithRefresh(path: string, options: RequestOptions): Promise<Response> {
  const hadToken = accessToken !== null;
  const response = await send(path, options);
  if (response.status !== UNAUTHORIZED || !hadToken) return response;

  const replay = (await refreshSession()) ? await send(path, options) : response;
  if (replay.status === UNAUTHORIZED) {
    setAccessToken(null);
    notifyExpired();
  }
  return replay;
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const response = await sendWithRefresh(path, options);
  if (!response.ok) throw await toError(response);
  return (response.status === NO_CONTENT ? undefined : await response.json()) as T;
}

/** A file download, such as a CSV export or a photo. */
export async function apiBlob(path: string): Promise<Blob> {
  const response = await sendWithRefresh(path, {});
  if (!response.ok) throw await toError(response);
  return response.blob();
}
