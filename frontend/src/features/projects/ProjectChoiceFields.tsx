import { MenuItem, TextField } from '@mui/material';
import type { ProjectType } from '@/features/projects/projectsApi';
import type { FieldsProps } from '@/features/projects/projectForm';
import { useOwners } from '@/features/projects/useOwners';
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

/** The first entry leaves things as they are: the current owner, or "Me" for a new project. */
export function OwnerField({
  values,
  change,
  currentOwner,
}: FieldsProps & { currentOwner: string | null }): React.JSX.Element {
  const { owners, includesMe } = useOwners(true);
  const keeps = currentOwner ?? (includesMe ? ProjectMessages.ownerSelf : null);
  return (
    <TextField
      select
      required={keeps === null}
      label={ProjectMessages.owner}
      value={values.ownerId ?? ''}
      slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
      onChange={(event) => {
        change({ ownerId: event.target.value || null });
      }}
    >
      {keeps !== null && <MenuItem value="">{keeps}</MenuItem>}
      {owners.map((person) => (
        <MenuItem key={person.id} value={person.id}>
          {person.name}
        </MenuItem>
      ))}
    </TextField>
  );
}
