import { Add } from '@mui/icons-material';
import { Button, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { ProjectDialog } from '@/features/projects/ProjectDialog';
import { ProjectResults } from '@/features/projects/ProjectResults';
import { ProjectMessages } from '@/shared/constants/projectMessages';

interface PageProps {
  canCreate: boolean;
  canChooseOwner: boolean;
}

function Heading({ onNew }: { onNew: (() => void) | null }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Typography variant="h4" component="h1" sx={{ flexGrow: 1 }}>
        {ProjectMessages.title}
      </Typography>
      {onNew !== null && (
        <Button variant="contained" startIcon={<Add />} onClick={onNew}>
          {ProjectMessages.newProject}
        </Button>
      )}
    </Stack>
  );
}

function Search(props: { value: string; onChange: (value: string) => void }): React.JSX.Element {
  return (
    <TextField
      size="small"
      label={ProjectMessages.search}
      value={props.value}
      onChange={(event) => {
        props.onChange(event.target.value);
      }}
    />
  );
}

function NewProject(props: { canChooseOwner: boolean; onClose: () => void }): React.JSX.Element {
  return <ProjectDialog project={null} {...props} />;
}

export function ProjectsPage({ canCreate, canChooseOwner }: PageProps): React.JSX.Element {
  const [filter, setFilter] = useState({ page: 1, search: '' });
  const [isCreating, setIsCreating] = useState(false);
  const open = (): void => {
    setIsCreating(true);
  };
  const showPage = (page: number): void => {
    setFilter((current) => ({ ...current, page }));
  };
  return (
    <Stack spacing={3}>
      <Heading onNew={canCreate ? open : null} />
      <Search
        value={filter.search}
        onChange={(search) => {
          setFilter({ page: 1, search });
        }}
      />
      <ProjectResults page={filter.page} search={filter.search} onPage={showPage} />
      {isCreating && (
        <NewProject
          canChooseOwner={canChooseOwner}
          onClose={() => {
            setIsCreating(false);
          }}
        />
      )}
    </Stack>
  );
}
