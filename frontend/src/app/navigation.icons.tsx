import * as Icons from '@mui/icons-material';
import { AppRoutes, type AppRoute } from '@/shared/constants/appRoutes';

/** One icon per destination. Kept beside the menu config so the config stays plain data. */
export const navigationIcons: Partial<Record<AppRoute, typeof Icons.HomeOutlined>> = {
  [AppRoutes.Dashboard]: Icons.HomeOutlined,
  [AppRoutes.MyDay]: Icons.TodayOutlined,
  [AppRoutes.Tasks]: Icons.TaskAltOutlined,
  [AppRoutes.Projects]: Icons.FolderOpenOutlined,
  [AppRoutes.Blockers]: Icons.ReportProblemOutlined,
  [AppRoutes.Timesheets]: Icons.ScheduleOutlined,
  [AppRoutes.Leave]: Icons.BeachAccessOutlined,
  [AppRoutes.Events]: Icons.EventOutlined,
  [AppRoutes.Reports]: Icons.BarChartOutlined,
  [AppRoutes.Employees]: Icons.PeopleAltOutlined,
  [AppRoutes.Teams]: Icons.GroupsOutlined,
  [AppRoutes.Roles]: Icons.AdminPanelSettingsOutlined,
  [AppRoutes.SetupChecklist]: Icons.ChecklistOutlined,
  [AppRoutes.Categories]: Icons.CategoryOutlined,
  [AppRoutes.ActivityTypes]: Icons.LocalActivityOutlined,
  [AppRoutes.LeaveTypes]: Icons.BeachAccessOutlined,
  [AppRoutes.BlockerTypes]: Icons.ReportProblemOutlined,
  [AppRoutes.Settings]: Icons.TuneOutlined,
  [AppRoutes.Offices]: Icons.ApartmentOutlined,
  [AppRoutes.Holidays]: Icons.CelebrationOutlined,
  [AppRoutes.AuditLog]: Icons.HistoryOutlined,
  [AppRoutes.Notifications]: Icons.NotificationsOutlined,
  [AppRoutes.EmployeeImport]: Icons.UploadFileOutlined,
};
