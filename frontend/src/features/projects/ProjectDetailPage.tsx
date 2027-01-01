import { ArrowBack, Edit } from '@mui/icons-material';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import { MembersSection } from '@/features/projects/MembersSection';
import { ProjectDialog } from '@/features/projects/ProjectDialog';
import { getProject, type Project } from '@/features/projects/projectsApi';
import { ProjectSummaryCard } from '@/features/projects/ProjectSummaryCard';
import { StatusControls } from '@/features/projects/StatusControls';
import { StatusHistory } from '@/features/projects/StatusHistory';
import { ProjectProgress } from '@/features/work/ProjectProgress';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { ProjectMessages } from '@/shared/constants/projectMessages';

function EditProject({ project }: { project: Project }): React.JSX.Element {
  const [isEditing, setIsEditing] = useState(false);
  return (
    <>
      <Button
        variant="contained"
        startIcon={<Edit />}
        onClick={() => {
          setIsEditing(true);
        }}
      >
        {ProjectMessages.edit}
      </Button>
      {isEditing && (
        <ProjectDialog
          project={project}
          canChooseOwner={project.canManageMembers}
          onClose={() => {
            setIsEditing(false);
          }}
        />
      )}
    </>
  );
}

function Heading({ project }: { project: Project }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Typography variant="h4" component="h1" sx={{ flexGrow: 1 }}>
        {project.name} ({project.code})
      </Typography>
      <StatusControls project={project} />
      {project.canEdit && <EditProject project={project} />}
    </Stack>
  );
}

export function ProjectDetailPage({ projectId }: { projectId: string }): React.JSX.Element {
  const project = useQuery({
    queryKey: ['projects', projectId],
    queryFn: () => getProject(projectId),
  });
  if (project.isError) return <LoadFailed onRetry={() => void project.refetch()} />;
  if (project.data === undefined) return <FullPageSpinner />;
  return (
    <Stack spacing={3}>
      <Button
        component={Link}
        to={AppRoutes.Projects}
        startIcon={<ArrowBack />}
        sx={{ alignSelf: 'flex-start' }}
      >
        {ProjectMessages.back}
      </Button>
      <Heading project={project.data} />
      {project.data.status === 'Archived' && (
        <Alert severity="info">{ProjectMessages.archivedNotice}</Alert>
      )}
      <ProjectSummaryCard project={project.data} />
      <ProjectProgress projectId={projectId} />
      <MembersSection project={project.data} />
      <StatusHistory projectId={projectId} />
    </Stack>
  );
}
