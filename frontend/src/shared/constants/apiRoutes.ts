export const API_BASE = '/api/v1';

export const ApiRoutes = {
  Login: '/auth/login',
  Refresh: '/auth/refresh',
  Logout: '/auth/logout',
  Me: '/auth/me',
  PasswordChange: '/auth/change-password',
  PasswordPolicy: '/auth/password-policy',
  Roles: '/roles',
  Employees: '/employees',
  Permissions: '/permissions',
  Offices: '/offices',
  Categories: '/categories',
  ActivityTypes: '/activity-types',
  LeaveTypes: '/leave-types',
  BlockerTypes: '/blocker-types',
  Holidays: '/holidays',
  Teams: '/teams',
  Settings: '/settings',
  Projects: '/projects',
} as const;
