/** Every client route path lives here; string literals for routes are banned elsewhere. */
export const AppRoutes = {
  Login: '/login',
  SessionExpired: '/session-expired',
  PasswordForgot: '/forgot-password',
  PasswordReset: '/reset-password',
  PasswordChange: '/change-password',
  Dashboard: '/',
  MyDay: '/logs',
  Tasks: '/tasks',
  Projects: '/projects',
  ProjectDetail: '/projects/:projectId',
  Blockers: '/blockers',
  Timesheets: '/timesheets',
  Leave: '/leave',
  Events: '/events',
  Reports: '/reports',
  ReviewPack: '/reports/review',
  Employees: '/employees',
  EmployeeNew: '/employees/new',
  EmployeeDetail: '/employees/:employeeId',
  Teams: '/teams',
  Profile: '/profile',
  Roles: '/admin/roles',
  RoleNew: '/admin/roles/new',
  RoleDetail: '/admin/roles/:roleId',
  SetupChecklist: '/admin/setup',
  Categories: '/admin/categories',
  ActivityTypes: '/admin/activity-types',
  LeaveTypes: '/admin/leave-types',
  BlockerTypes: '/admin/blocker-types',
  Settings: '/admin/settings',
  Offices: '/admin/offices',
  Holidays: '/admin/holidays',
  AuditLog: '/admin/audit',
  Notifications: '/notifications',
  EmployeeImport: '/employees/import',
} as const;

export const roleRoute = (id: string): string => `${AppRoutes.Roles}/${encodeURIComponent(id)}`;

export const roleCopyRoute = (id: string): string =>
  `${AppRoutes.RoleNew}?from=${encodeURIComponent(id)}`;

export const employeeRoute = (id: string): string =>
  `${AppRoutes.Employees}/${encodeURIComponent(id)}`;

export const projectRoute = (id: string): string =>
  `${AppRoutes.Projects}/${encodeURIComponent(id)}`;

export type AppRoute = (typeof AppRoutes)[keyof typeof AppRoutes];
