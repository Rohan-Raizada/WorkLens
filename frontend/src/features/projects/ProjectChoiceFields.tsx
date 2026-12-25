import { MenuItem, TextField } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { listPeople, type ProjectType } from '@/features/projects/projectsApi';
import type { FieldsProps } from '@/features/projects/projectForm';
import { ProjectMessages } from '@/shared/constants/projectMessages';

export function TypeField({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <TextField
      select
      label={ProjectMessages.type}
      value={values.type}
      onChange={(event) => {
        change({ type: event.target.value as ProjectType });
      }}
    >
      {Object.entries(ProjectMessages.types).map(([value, label]) => (
        <MenuItem key={value} value={value}>
          {label}
        </MenuItem>
      ))}
    </TextField>
  );
}

export function OwnerField({ values, change }: FieldsProps): React.JSX.Element {
  const people = useQuery({ queryKey: ['projects', 'people'], queryFn: listPeople });
  const owners = (people.data ?? []).filter((person) => person.canOwn);
  return (
    <TextField
      select
      label={ProjectMessages.owner}
      value={values.ownerId ?? ''}
      slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
      onChange={(event) => {
        change({ ownerId: event.target.value || null });
      }}
    >
      <MenuItem value="">{ProjectMessages.ownerSelf}</MenuItem>
      {owners.map((person) => (
        <MenuItem key={person.id} value={person.id}>
          {person.name}
        </MenuItem>
      ))}
    </TextField>
  );
}
