/** Every client route path lives here; string literals for routes are banned elsewhere. */
export const AppRoutes = {
  Login: '/login',
  SessionExpired: '/session-expired',
  PasswordChange: '/change-password',
  Dashboard: '/',
  MyDay: '/logs',
  Tasks: '/tasks',
  Projects: '/projects',
  Blockers: '/blockers',
  Timesheets: '/timesheets',
  Leave: '/leave',
  Events: '/events',
  Reports: '/reports',
  Employees: '/employees',
  Teams: '/teams',
  Roles: '/admin/roles',
  SetupChecklist: '/admin/setup',
  Categories: '/admin/categories',
  ActivityTypes: '/admin/activity-types',
  Settings: '/admin/settings',
  Offices: '/admin/offices',
  Holidays: '/admin/holidays',
  AuditLog: '/admin/audit',
} as const;

export type AppRoute = (typeof AppRoutes)[keyof typeof AppRoutes];
