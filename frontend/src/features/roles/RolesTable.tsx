import { ContentCopy, DeleteOutlined, EditOutlined, VisibilityOutlined } from '@mui/icons-material';
import {
  Chip,
  IconButton,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tooltip,
  Typography,
} from '@mui/material';
import { Link } from 'react-router';
import type { RoleSummary } from '@/features/roles/rolesApi';
import { roleCopyRoute, roleRoute } from '@/shared/constants/appRoutes';
import { RoleMessages } from '@/shared/constants/roleMessages';

interface RowProps {
  role: RoleSummary;
  onDelete: (role: RoleSummary) => void;
}

function OpenAndCopy({ role }: { role: RoleSummary }): React.JSX.Element {
  const openLabel = role.isSystem ? RoleMessages.view(role.name) : RoleMessages.edit(role.name);
  return (
    <>
      <Tooltip title={openLabel}>
        <IconButton component={Link} to={roleRoute(role.id)} aria-label={openLabel}>
          {role.isSystem ? <VisibilityOutlined /> : <EditOutlined />}
        </IconButton>
      </Tooltip>
      <Tooltip title={RoleMessages.clone(role.name)}>
        <IconButton
          component={Link}
          to={roleCopyRoute(role.id)}
          aria-label={RoleMessages.clone(role.name)}
        >
          <ContentCopy />
        </IconButton>
      </Tooltip>
    </>
  );
}

function RoleActions({ role, onDelete }: RowProps): React.JSX.Element {
  return (
    <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
      <OpenAndCopy role={role} />
      {!role.isSystem && (
        <Tooltip title={RoleMessages.remove(role.name)}>
          <IconButton
            aria-label={RoleMessages.remove(role.name)}
            onClick={() => {
              onDelete(role);
            }}
          >
            <DeleteOutlined />
          </IconButton>
        </Tooltip>
      )}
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
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={RoleMessages.title}>
        <Header />
        <TableBody>
          {roles.map((role) => (
            <RoleRow key={role.id} role={role} onDelete={onDelete} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
