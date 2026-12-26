import { LockReset } from '@mui/icons-material';
import {
  Chip,
  IconButton,
  Link as MuiLink,
  Paper,
  Stack,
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
import type { EmployeeSummary } from '@/features/employees/employeesApi';
import { employeeRoute } from '@/shared/constants/appRoutes';
import { EmployeeMessages } from '@/shared/constants/employeeMessages';
import { ProfileMessages } from '@/shared/constants/profileMessages';

interface TableProps {
  people: EmployeeSummary[];
  currentUserId: string;
  onReset: (person: EmployeeSummary) => void;
}

function ResetButton({
  person,
  onReset,
}: {
  person: EmployeeSummary;
  onReset: TableProps['onReset'];
}): React.JSX.Element {
  const label = EmployeeMessages.resetFor(person.displayName);
  return (
    <Tooltip title={label}>
      <IconButton
        aria-label={label}
        onClick={() => {
          onReset(person);
        }}
      >
        <LockReset />
      </IconButton>
    </Tooltip>
  );
}

function PersonName({ person }: { person: EmployeeSummary }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
      <MuiLink component={Link} to={employeeRoute(person.id)} variant="subtitle2">
        {person.displayName}
      </MuiLink>
      {!person.isActive && <Chip size="small" label={EmployeeMessages.inactive} />}
    </Stack>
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
      <TableCell>
        <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {person.roles.map((name) => (
            <Chip key={name} size="small" label={name} />
          ))}
        </Stack>
      </TableCell>
      <TableCell align="right">
        {person.isActive && person.id !== props.currentUserId && (
          <ResetButton person={person} onReset={props.onReset} />
        )}
      </TableCell>
    </TableRow>
  );
}

export function EmployeesTable(props: TableProps): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={EmployeeMessages.title}>
        <TableHead>
          <TableRow>
            <TableCell>{EmployeeMessages.name}</TableCell>
            <TableCell>{EmployeeMessages.code}</TableCell>
            <TableCell>{ProfileMessages.team}</TableCell>
            <TableCell>{EmployeeMessages.roles}</TableCell>
            <TableCell align="right">{EmployeeMessages.actions}</TableCell>
          </TableRow>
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
