import { ErrorCodes } from '@/shared/constants/errorCodes';

export type FieldErrors = Record<string, { code: string }[]>;

export interface ErrorDetails {
  fieldErrors?: FieldErrors | undefined;
  retryAfterSeconds?: number;
}

/** A failed API call, identified by the stable error code and never by server text. */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly fieldErrors: FieldErrors;
  readonly retryAfterSeconds: number;

  constructor(status: number, code: string, details: ErrorDetails = {}) {
    super(code);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fieldErrors = details.fieldErrors ?? {};
    this.retryAfterSeconds = details.retryAfterSeconds ?? 0;
  }
}

export const errorCodeOf = (error: unknown): string =>
  error instanceof ApiError ? error.code : ErrorCodes.Network;
