import { CheckCircleOutlined, RemoveCircleOutlined } from '@mui/icons-material';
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

/** Whether ticking or unticking would do anything. */
function isChangeable(item: PermissionItem, matrix: MatrixProps): boolean {
  const catalog = matrix.groups.flatMap((group) => group.permissions);
  // Another selected permission relies on it, so it stays on.
  if (neededBy(item.code, matrix.selected, catalog).length > 0) return false;
  const isHeld = [item.code, ...item.requires].every((code) => matrix.held.includes(code));
  return isHeld || matrix.selected.includes(item.code);
}

function PermissionRow({
  item,
  matrix,
}: {
  item: PermissionItem;
  matrix: MatrixProps;
}): React.JSX.Element {
  const label = <Typography variant="body2">{item.description}</Typography>;
  const granted = matrix.selected.includes(item.code);
  if (matrix.readOnly) return <FixedPermission granted={granted} label={label} />;
  const catalog = matrix.groups.flatMap((group) => group.permissions);
  const toggle = (): void => {
    matrix.onChange(togglePermission(matrix.selected, item.code, catalog));
  };
  const control = <Checkbox checked={granted} onChange={toggle} />;
  return <FormControlLabel control={control} label={label} />;
}

/** On a role that cannot be edited, each permission is only shown. */
function FixedPermission({
  granted,
  label,
}: {
  granted: boolean;
  label: React.JSX.Element;
}): React.JSX.Element {
  const state = granted ? RoleMessages.granted : RoleMessages.notGranted;
  const Icon = granted ? CheckCircleOutlined : RemoveCircleOutlined;
  return (
    <Box sx={{ display: 'flex', gap: 1.5, alignItems: 'center', py: 0.5 }}>
      <Icon titleAccess={state} fontSize="small" color={granted ? 'success' : 'disabled'} />
      {label}
    </Box>
  );
}

const matches = (item: PermissionItem, search: string): boolean =>
  item.description.toLowerCase().includes(search.trim().toLowerCase());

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

/** Only what can be changed is offered; a read-only role lists everything. */
function offeredGroups(matrix: MatrixProps): PermissionGroup[] {
  return matrix.groups.map((group) => ({
    ...group,
    permissions: group.permissions.filter((item) => matrix.readOnly || isChangeable(item, matrix)),
  }));
}

export function PermissionMatrix(props: MatrixProps): React.JSX.Element {
  const [search, setSearch] = useState('');
  const offered = offeredGroups(props);
  const choices = offered.flatMap((group) => group.permissions);
  const chosen = choices.filter((item) => props.selected.includes(item.code)).length;
  const shown = offered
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
        {RoleMessages.selectedCount(chosen, choices.length)}
      </Typography>
      {shown.map((group) => (
        <Group key={group.module} group={group} matrix={props} />
      ))}
    </Box>
  );
}
