import { Alert, TablePagination } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { listProjects, PROJECT_PAGE_SIZE } from '@/features/projects/projectsApi';
import { ProjectsTable } from '@/features/projects/ProjectsTable';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { ProjectMessages } from '@/shared/constants/projectMessages';

interface ResultsProps {
  page: number;
  search: string;
  onPage: (page: number) => void;
}

export function ProjectResults({ page, search, onPage }: ResultsProps): React.JSX.Element {
  const projects = useQuery({
    queryKey: ['projects', 'list', page, search],
    queryFn: () => listProjects(page, search),
  });
  if (projects.isError) return <LoadFailed onRetry={() => void projects.refetch()} />;
  if (projects.data === undefined) return <FullPageSpinner />;
  const { items, totalCount } = projects.data;
  if (items.length === 0) return <Alert severity="info">{ProjectMessages.empty}</Alert>;
  return (
    <>
      <ProjectsTable projects={items} />
      <TablePagination
        component="div"
        count={totalCount}
        page={page - 1}
        rowsPerPage={PROJECT_PAGE_SIZE}
        rowsPerPageOptions={[PROJECT_PAGE_SIZE]}
        onPageChange={(_event, index) => {
          onPage(index + 1);
        }}
      />
    </>
  );
}
