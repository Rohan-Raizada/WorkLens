import { useParams } from 'react-router';
import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { ProjectDetailPage } from '@/features/projects/ProjectDetailPage';
import { ProjectsPage } from '@/features/projects/ProjectsPage';
import { Permissions } from '@/shared/constants/permissions';

function useProjectAccess(): (permission: string) => boolean {
  const { state } = useAuth();
  const held = state.status === 'authenticated' ? state.user.permissions : [];
  return (permission) => isAllowed(held, { any: [permission] });
}

export function ProjectListRoute(): React.JSX.Element {
  const has = useProjectAccess();
  if (!has(Permissions.ProjectsView)) return <ForbiddenPage />;
  return (
    <ProjectsPage
      canCreate={has(Permissions.ProjectsManage)}
      canChooseOwner={has(Permissions.ReportsViewAll) && has(Permissions.ProjectsMembersManage)}
    />
  );
}

export function ProjectDetailRoute(): React.JSX.Element {
  const has = useProjectAccess();
  const { projectId = '' } = useParams();
  if (!has(Permissions.ProjectsView)) return <ForbiddenPage />;
  return <ProjectDetailPage projectId={projectId} />;
}
