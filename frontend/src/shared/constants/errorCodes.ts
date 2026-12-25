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
  ConcurrencyConflict: 'CONCURRENCY_CONFLICT',
  RoleNotFound: 'ROLE_NOT_FOUND',
  RoleNameDuplicate: 'ROLE_NAME_DUPLICATE',
  RoleCannotGrantUnheld: 'ROLE_CANNOT_GRANT_UNHELD',
  RoleSystemProtected: 'ROLE_SYSTEM_PROTECTED',
  RoleInUse: 'ROLE_IN_USE',
  RoleLastRoleManager: 'ROLE_LAST_ROLE_MANAGER',
  RoleLimitReached: 'ROLE_LIMIT_REACHED',
} as const;
