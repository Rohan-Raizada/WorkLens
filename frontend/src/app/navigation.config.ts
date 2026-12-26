import { isAllowed } from '@/features/auth/access';
import { AppRoutes, type AppRoute } from '@/shared/constants/appRoutes';
import { Permissions as P } from '@/shared/constants/permissions';

export interface NavigationItem {
  label: string;
  route: AppRoute;
  /** The item is shown, and the page opens, with any one of these. None means signed in. */
  any?: readonly string[];
  group?: 'People' | 'Admin';
}

const setupPermissions = [
  P.OfficesManage,
  P.CategoriesManage,
  P.ActivityTypesManage,
  P.LeaveTypesManage,
  P.BlockerTypesManage,
  P.HolidaysManage,
  P.SettingsManage,
  P.RolesManage,
  P.EmployeesManage,
];

const reportPermissions = [P.ReportsViewSelf, P.ReportsViewTeam, P.ReportsViewAll];

export const navigationItems: readonly NavigationItem[] = [
  { label: 'Home', route: AppRoutes.Dashboard },
  { label: 'My Day', route: AppRoutes.MyDay, any: [P.WorklogsCreate] },
  { label: 'Tasks', route: AppRoutes.Tasks, any: [P.TasksView] },
  { label: 'Projects', route: AppRoutes.Projects, any: [P.ProjectsView] },
  { label: 'Blockers', route: AppRoutes.Blockers, any: [P.BlockersView, P.BlockersRaise] },
  {
    label: 'Timesheets',
    route: AppRoutes.Timesheets,
    any: [P.TimesheetsSubmit, P.TimesheetsApprove],
  },
  { label: 'Leave', route: AppRoutes.Leave, any: [P.LeavesApply, P.LeavesApprove] },
  { label: 'Events', route: AppRoutes.Events, any: [P.EventsView] },
  { label: 'Reports', route: AppRoutes.Reports, any: reportPermissions },
  { label: 'Notifications', route: AppRoutes.Notifications },
  {
    label: 'Import CSV',
    route: AppRoutes.EmployeeImport,
    any: [P.EmployeesManage],
    group: 'People',
  },
  {
    label: 'Employees',
    route: AppRoutes.Employees,
    any: [P.EmployeesView, P.EmployeesManage],
    group: 'People',
  },
  { label: 'Teams', route: AppRoutes.Teams, any: [P.TeamsManage], group: 'People' },
  { label: 'Roles', route: AppRoutes.Roles, any: [P.RolesManage], group: 'Admin' },
  {
    label: 'Setup checklist',
    route: AppRoutes.SetupChecklist,
    any: setupPermissions,
    group: 'Admin',
  },
  { label: 'Categories', route: AppRoutes.Categories, any: [P.CategoriesManage], group: 'Admin' },
  {
    label: 'Activity types',
    route: AppRoutes.ActivityTypes,
    any: [P.ActivityTypesManage],
    group: 'Admin',
  },
  {
    label: 'Leave types',
    route: AppRoutes.LeaveTypes,
    any: [P.LeaveTypesManage],
    group: 'Admin',
  },
  {
    label: 'Blocker types',
    route: AppRoutes.BlockerTypes,
    any: [P.BlockerTypesManage],
    group: 'Admin',
  },
  {
    label: 'Application settings',
    route: AppRoutes.Settings,
    any: [P.SettingsManage],
    group: 'Admin',
  },
  {
    label: 'Offices',
    route: AppRoutes.Offices,
    any: [P.OfficesManage],
    group: 'Admin',
  },
  { label: 'Holidays', route: AppRoutes.Holidays, any: [P.HolidaysManage], group: 'Admin' },
  { label: 'Audit log', route: AppRoutes.AuditLog, any: [P.AuditView], group: 'Admin' },
];

export const visibleItems = (permissions: readonly string[]): NavigationItem[] =>
  navigationItems.filter((item) =>
    isAllowed(permissions, item.any === undefined ? {} : { any: item.any }),
  );
