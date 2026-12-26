import { Stack, Typography } from '@mui/material';
import { Link } from 'react-router';
import { hours, useApi } from './data';
import { DataTable, type Column } from './DataTable';

interface DueTask {
  id: string;
  key: string;
  title: string;
  dueDate: string | null;
  overdue: boolean;
}

interface Member {
  name: string;
  loggedMinutes: number;
  expectedMinutes: number;
  openTasks: number;
  openBlockers: number;
  missingDays: number;
}

interface Details {
  tasks: DueTask[];
  missingDays: string[];
  team: Member[];
}

const taskColumns: Column<DueTask>[] = [
  ['Task', (row) => <Link to={`/tasks/${row.id}`}>{`${row.key} ${row.title}`}</Link>],
  ['Due', (row) => `${row.dueDate ?? '—'}${row.overdue ? ' · overdue' : ''}`],
];

const teamColumns: Column<Member>[] = [
  ['Person', (row) => row.name],
  ['This week', (row) => `${hours(row.loggedMinutes)} of ${hours(row.expectedMinutes)}`],
  ['Missing days', (row) => row.missingDays],
  ['Open tasks', (row) => row.openTasks],
  ['Open blockers', (row) => row.openBlockers],
];

function Lists({ details }: { details: Details }): React.JSX.Element {
  return (
    <Stack spacing={2}>
      {details.missingDays.length > 0 && (
        <Typography color="warning.main">
          {`No time logged on: ${details.missingDays.join(', ')}`}
        </Typography>
      )}
      <Typography variant="h6">My next tasks</Typography>
      <DataTable label="My next tasks" rows={details.tasks} columns={taskColumns} />
      {details.team.length > 0 && (
        <>
          <Typography variant="h6">My team</Typography>
          <DataTable label="My team" rows={details.team} columns={teamColumns} />
        </>
      )}
    </Stack>
  );
}

export function DashboardDetails(): React.JSX.Element | null {
  const details = useApi<Details>('/insights/dashboard');
  const data = details.data;
  return data && Array.isArray(data.tasks) ? <Lists details={data} /> : null;
}
