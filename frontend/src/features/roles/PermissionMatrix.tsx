import { Box, Checkbox, FormControlLabel, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { neededBy, togglePermission } from '@/features/roles/permissionSelection';
import type { PermissionGroup, PermissionItem } from '@/features/roles/rolesApi';
import { RoleMessages } from '@/shared/constants/roleMessages';

export interface MatrixProps {
  groups: PermissionGroup[];
  selected: string[];
  held: readonly string[];
  readOnly: boolean;
  onChange: (selected: string[]) => void;
}

/** Why a box cannot be changed, or an empty string when it can. */
function lockReason(item: PermissionItem, matrix: MatrixProps): string {
  const catalog = matrix.groups.flatMap((group) => group.permissions);
  const dependants = neededBy(item.code, matrix.selected, catalog);
  if (dependants.length > 0) return RoleMessages.neededBy(dependants.join(', '));
  const isUnheld = [item.code, ...item.requires].some((code) => !matrix.held.includes(code));
  return isUnheld && !matrix.selected.includes(item.code) ? RoleMessages.notHeld : '';
}

function PermissionRow({
  item,
  matrix,
}: {
  item: PermissionItem;
  matrix: MatrixProps;
}): React.JSX.Element {
  const catalog = matrix.groups.flatMap((group) => group.permissions);
  const reason = matrix.readOnly ? '' : lockReason(item, matrix);
  const label = (
    <Box>
      <Typography variant="body2">{item.description}</Typography>
      <Typography variant="caption" color="text.secondary">
        {reason === '' ? item.code : `${item.code} · ${reason}`}
      </Typography>
    </Box>
  );
  const toggle = (): void => {
    matrix.onChange(togglePermission(matrix.selected, item.code, catalog));
  };
  const control = <Checkbox checked={matrix.selected.includes(item.code)} onChange={toggle} />;
  const disabled = matrix.readOnly || reason !== '';
  return <FormControlLabel control={control} label={label} disabled={disabled} />;
}

const matches = (item: PermissionItem, search: string): boolean =>
  `${item.code} ${item.description}`.toLowerCase().includes(search.trim().toLowerCase());

function Group({
  group,
  matrix,
}: {
  group: PermissionGroup;
  matrix: MatrixProps;
}): React.JSX.Element {
  return (
    <Box
      component="fieldset"
      sx={{ border: 1, borderColor: 'divider', borderRadius: 2, p: 2, m: 0 }}
    >
      <Typography component="legend" variant="subtitle2" sx={{ px: 1 }}>
        {group.module}
      </Typography>
      <Box
        sx={{
          display: 'grid',
          gap: 1,
          gridTemplateColumns: 'repeat(auto-fill, minmax(280px, 1fr))',
        }}
      >
        {group.permissions.map((item) => (
          <PermissionRow key={item.code} item={item} matrix={matrix} />
        ))}
      </Box>
    </Box>
  );
}

export function PermissionMatrix(props: MatrixProps): React.JSX.Element {
  const [search, setSearch] = useState('');
  const total = props.groups.reduce((count, group) => count + group.permissions.length, 0);
  const shown = props.groups
    .map((group) => ({
      ...group,
      permissions: group.permissions.filter((item) => matches(item, search)),
    }))
    .filter((group) => group.permissions.length > 0);
  return (
    <Box sx={{ display: 'grid', gap: 2 }}>
      <TextField
        label={RoleMessages.searchPermissions}
        value={search}
        size="small"
        onChange={(event) => {
          setSearch(event.target.value);
        }}
      />
      <Typography variant="body2" role="status">
        {RoleMessages.selectedCount(props.selected.length, total)}
      </Typography>
      {shown.map((group) => (
        <Group key={group.module} group={group} matrix={props} />
      ))}
    </Box>
  );
}
