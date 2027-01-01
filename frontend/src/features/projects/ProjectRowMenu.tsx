import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useAuth } from '@/features/auth/AuthContext';
import { ProjectDialog } from '@/features/projects/ProjectDialog';
import { getProject, type ProjectSummary } from '@/features/projects/projectsApi';
import { RowMenu, type RowChoice } from '@/shared/components/RowMenu';
import { projectRoute } from '@/shared/constants/appRoutes';
import { Permissions } from '@/shared/constants/permissions';

/** Loads the whole project, then shows the edit dialog if this person may change it. */
function EditFromList({ id, onClose }: { id: string; onClose: () => void }): React.ReactNode {
  const project = useQuery({ queryKey: ['projects', id], queryFn: () => getProject(id) });
  if (project.data?.canEdit !== true) return null;
  return (
    <ProjectDialog
      project={project.data}
      canChooseOwner={project.data.canManageMembers}
      onClose={onClose}
    />
  );
}

export function ProjectRowMenu({ project }: { project: ProjectSummary }): React.JSX.Element {
  const { state } = useAuth();
  const [isEditing, setIsEditing] = useState(false);
  const choices: RowChoice[] = [{ label: 'Open', to: projectRoute(project.id) }];
  const manages =
    state.status === 'authenticated' && state.user.permissions.includes(Permissions.ProjectsManage);
  if (manages && project.status !== 'Archived') {
    choices.push({
      label: 'Edit',
      onClick: () => {
        setIsEditing(true);
      },
    });
  }
  return (
    <>
      <RowMenu name={project.name} choices={choices} />
      {isEditing && (
        <EditFromList
          id={project.id}
          onClose={() => {
            setIsEditing(false);
          }}
        />
      )}
    </>
  );
}
