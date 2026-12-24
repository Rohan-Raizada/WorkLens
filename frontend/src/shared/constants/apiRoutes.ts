export const API_BASE = '/api/v1';

export const ApiRoutes = {
  Login: '/auth/login',
  Refresh: '/auth/refresh',
  Logout: '/auth/logout',
  Me: '/auth/me',
  PasswordChange: '/auth/change-password',
  PasswordPolicy: '/auth/password-policy',
} as const;
