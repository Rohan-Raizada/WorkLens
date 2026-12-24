/** Mirrors the backend ErrorCodes the frontend reacts to. */
export const ErrorCodes = {
  Network: 'NETWORK_ERROR',
  InvalidCredentials: 'AUTH_INVALID_CREDENTIALS',
  RefreshRace: 'AUTH_REFRESH_RACE',
  CurrentPasswordInvalid: 'AUTH_CURRENT_PASSWORD_INVALID',
  PasswordUnchanged: 'AUTH_PASSWORD_UNCHANGED',
  PasswordPolicyViolation: 'AUTH_PASSWORD_POLICY_VIOLATION',
  RateLimited: 'AUTH_RATE_LIMITED',
  ValidationFailed: 'VALIDATION_FAILED',
} as const;
