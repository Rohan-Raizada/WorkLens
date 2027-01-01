import { RowMenu } from '@/shared/components/RowMenu';
import { Key } from '@mui/icons-material';
import {
  Chip,
  Link as MuiLink,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TableSortLabel,
  Tooltip,
  Typography,
} from '@mui/material';
import { Link } from 'react-router';
import type { EmployeeSummary } from '@/features/employees/employeesApi';
import { employeeRoute } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ProfileMessages } from '@/shared/constants/profileMessages';

interface TableProps {
  people: EmployeeSummary[];
  currentUserId: string;
  onReset: (person: EmployeeSummary) => void;
  canManage: boolean;
  sort: string;
  onSort: (sort: string) => void;
}

function PersonName({ person }: { person: EmployeeSummary }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={1} sx={{ alignItems: 'center', whiteSpace: 'nowrap' }}>
      <MuiLink component={Link} to={employeeRoute(person.id)} variant="subtitle2">
        {person.displayName}
      </MuiLink>
      {!person.isActive && <Chip size="small" label={EmployeeMessages.inactive} />}
      {person.isActive && person.passwordChangePending === true && (
        <Tooltip title={ProfileMessages.passwordPending}>
          <Key color="warning" fontSize="small" titleAccess={ProfileMessages.passwordPending} />
        </Tooltip>
      )}
    </Stack>
  );
}

const hasMenu = (props: TableProps, person: EmployeeSummary): boolean =>
  props.canManage && person.isActive && person.id !== props.currentUserId;

function PersonMenu(props: TableProps & { person: EmployeeSummary }): React.JSX.Element | null {
  const { person } = props;
  if (!hasMenu(props, person)) return null;
  return (
    <RowMenu
      name={person.displayName}
      choices={[
        {
          label: 'Reset password',
          onClick: () => {
            props.onReset(person);
          },
        },
      ]}
    />
  );
}

function PersonRow(props: TableProps & { person: EmployeeSummary }): React.JSX.Element {
  const { person } = props;
  return (
    <TableRow hover>
      <TableCell>
        <PersonName person={person} />
        <Typography variant="body2" color="text.secondary">
          {person.email}
        </Typography>
      </TableCell>
      <TableCell>{person.employeeCode}</TableCell>
      <TableCell>{person.teamName}</TableCell>
      <TableCell>{person.managerName}</TableCell>
      <TableCell>
        <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {person.roles.map((name) => (
            <Chip key={name} size="small" label={name} />
          ))}
        </Stack>
      </TableCell>
      {props.people.some((other) => hasMenu(props, other)) && (
        <TableCell align="right">
          <PersonMenu {...props} />
        </TableCell>
      )}
    </TableRow>
  );
}

function SortableHead(props: TableProps & { field: string; label: string }): React.JSX.Element {
  const [field, direction] = (props.sort || 'name:asc').split(':');
  const isCurrent = field === props.field;
  return (
    <TableCell sortDirection={isCurrent && direction === 'desc' ? 'desc' : false}>
      <TableSortLabel
        active={isCurrent}
        direction={isCurrent && direction === 'desc' ? 'desc' : 'asc'}
        onClick={() => {
          props.onSort(`${props.field}:${isCurrent && direction !== 'desc' ? 'desc' : 'asc'}`);
        }}
      >
        {props.label}
      </TableSortLabel>
    </TableCell>
  );
}

function Headings(props: TableProps): React.JSX.Element {
  return (
    <TableRow>
      <SortableHead {...props} field="name" label={EmployeeMessages.name} />
      <SortableHead {...props} field="employeeCode" label={EmployeeMessages.code} />
      <SortableHead {...props} field="team" label={ProfileMessages.team} />
      <TableCell>{ProfileMessages.manager}</TableCell>
      <TableCell>{EmployeeMessages.roles}</TableCell>
      {props.people.some((person) => hasMenu(props, person)) && (
        <TableCell align="right">{EmployeeMessages.actions}</TableCell>
      )}
    </TableRow>
  );
}

export function EmployeesTable(props: TableProps): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={EmployeeMessages.title}>
        <TableHead>
          <Headings {...props} />
        </TableHead>
        <TableBody>
          {props.people.map((person) => (
            <PersonRow key={person.id} person={person} {...props} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
