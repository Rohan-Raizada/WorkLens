import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { RowMenu, type RowChoice } from '@/shared/components/RowMenu';
import {
  Chip,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material';
import type { RoleSummary } from '@/features/roles/rolesApi';
import { roleCopyRoute, roleRoute } from '@/shared/constants/appRoutes';
import { RoleMessages } from '@/shared/constants/roleMessages';

interface RowProps {
  role: RoleSummary;
  onDelete: (role: RoleSummary) => void;
}

function RoleActions({ role, onDelete }: RowProps): React.JSX.Element {
  const choices: RowChoice[] = [
    { label: role.isSystem ? 'View' : 'Edit', to: roleRoute(role.id) },
    { label: 'Clone', to: roleCopyRoute(role.id) },
  ];
  if (!role.isSystem) {
    choices.push({
      label: 'Delete',
      tone: 'error.main',
      onClick: () => {
        onDelete(role);
      },
    });
  }
  return (
    <TableCell align="right">
      <RowMenu name={role.name} choices={choices} />
    </TableCell>
  );
}

function RoleRow({ role, onDelete }: RowProps): React.JSX.Element {
  return (
    <TableRow hover>
      <TableCell>
        <Typography variant="subtitle2">{role.name}</Typography>
        <Typography variant="body2" color="text.secondary">
          {role.description}
        </Typography>
      </TableCell>
      <TableCell align="right">{role.permissionCount}</TableCell>
      <TableCell align="right">{role.employeeCount}</TableCell>
      <TableCell>
        <Chip size="small" label={role.isSystem ? RoleMessages.system : RoleMessages.editable} />
      </TableCell>
      <RoleActions role={role} onDelete={onDelete} />
    </TableRow>
  );
}

function Header(): React.JSX.Element {
  return (
    <TableHead>
      <TableRow>
        <TableCell>{RoleMessages.name}</TableCell>
        <TableCell align="right">{RoleMessages.permissions}</TableCell>
        <TableCell align="right">{RoleMessages.people}</TableCell>
        <TableCell>{RoleMessages.type}</TableCell>
        <TableCell align="right">{RoleMessages.actions}</TableCell>
      </TableRow>
    </TableHead>
  );
}

export function RolesTable({
  roles,
  onDelete,
}: {
  roles: RoleSummary[];
  onDelete: RowProps['onDelete'];
}): React.JSX.Element {
  const paged = usePaged(roles);
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={RoleMessages.title}>
        <Header />
        <TableBody>
          {paged.shown.map((role) => (
            <RoleRow key={role.id} role={role} onDelete={onDelete} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
