import { Add } from '@mui/icons-material';
import { Button, Checkbox, FormControlLabel, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { ProjectDialog } from '@/features/projects/ProjectDialog';
import { ProjectResults } from '@/features/projects/ProjectResults';
import type { ProjectFilter } from '@/features/projects/projectsApi';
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

function Filters(props: {
  filter: ProjectFilter;
  onChange: (patch: Partial<ProjectFilter>) => void;
}): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2}>
      <TextField
        size="small"
        fullWidth
        label={ProjectMessages.search}
        value={props.filter.search}
        onChange={(event) => {
          props.onChange({ search: event.target.value, page: 1 });
        }}
      />
      <FormControlLabel
        sx={{ whiteSpace: 'nowrap' }}
        label={ProjectMessages.showArchived}
        control={
          <Checkbox
            checked={props.filter.showArchived}
            onChange={(event) => {
              props.onChange({ showArchived: event.target.checked, page: 1 });
            }}
          />
        }
      />
    </Stack>
  );
}

function NewProject(props: { canChooseOwner: boolean; onClose: () => void }): React.JSX.Element {
  return <ProjectDialog project={null} {...props} />;
}

export function ProjectsPage({ canCreate, canChooseOwner }: PageProps): React.JSX.Element {
  const [filter, setFilter] = useState<ProjectFilter>({ page: 1, search: '', showArchived: false });
  const [isCreating, setIsCreating] = useState(false);
  const open = (): void => {
    setIsCreating(true);
  };
  const change = (patch: Partial<ProjectFilter>): void => {
    setFilter((current) => ({ ...current, ...patch }));
  };
  return (
    <Stack spacing={3}>
      <Heading onNew={canCreate ? open : null} />
      <Filters filter={filter} onChange={change} />
      <ProjectResults
        filter={filter}
        onPage={(page) => {
          change({ page });
        }}
      />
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
