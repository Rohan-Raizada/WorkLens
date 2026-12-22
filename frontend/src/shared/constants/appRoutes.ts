/** Every client route path lives here; string literals for routes are banned elsewhere. */
export const AppRoutes = {
  Login: '/login',
  Dashboard: '/',
  Employees: '/employees',
} as const;

export type AppRoute = (typeof AppRoutes)[keyof typeof AppRoutes];
