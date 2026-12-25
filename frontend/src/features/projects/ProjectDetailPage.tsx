import { ArrowBack, Edit } from '@mui/icons-material';
import { Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import { MembersSection } from '@/features/projects/MembersSection';
import { ProjectDialog } from '@/features/projects/ProjectDialog';
import { getProject, type Project } from '@/features/projects/projectsApi';
import { ProjectSummaryCard } from '@/features/projects/ProjectSummaryCard';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { ProjectMessages } from '@/shared/constants/projectMessages';

function Heading({ project }: { project: Project }): React.JSX.Element {
  const [isEditing, setIsEditing] = useState(false);
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Typography variant="h4" component="h1" sx={{ flexGrow: 1 }}>
        {project.name} ({project.code})
      </Typography>
      {project.canEdit && (
        <Button
          variant="contained"
          startIcon={<Edit />}
          onClick={() => {
            setIsEditing(true);
          }}
        >
          {ProjectMessages.edit}
        </Button>
      )}
      {isEditing && (
        <ProjectDialog
          project={project}
          canChooseOwner={false}
          onClose={() => {
            setIsEditing(false);
          }}
        />
      )}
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
      <ProjectSummaryCard project={project.data} />
      <MembersSection project={project.data} />
    </Stack>
  );
}
