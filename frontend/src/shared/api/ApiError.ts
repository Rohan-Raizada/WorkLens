import { ErrorCodes } from '@/shared/constants/errorCodes';

export type FieldErrors = Record<string, { code: string }[]>;

/** A failed API call, identified by the stable error code and never by server text. */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly fieldErrors: FieldErrors;

  constructor(status: number, code: string, fieldErrors: FieldErrors = {}) {
    super(code);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fieldErrors = fieldErrors;
  }
}

export const errorCodeOf = (error: unknown): string =>
  error instanceof ApiError ? error.code : ErrorCodes.Network;
