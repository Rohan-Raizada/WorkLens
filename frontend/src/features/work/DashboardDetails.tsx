import { Button, Stack } from '@mui/material';
import { Link } from 'react-router';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { SectionCard } from '@/shared/components/SectionCard';
import { hours, useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { MissingDays } from './MissingDays';
import { NextTasks, type DueTask } from './NextTasks';
import { useTracksWork } from './useTracksWork';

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

const teamColumns: Column<Member>[] = [
  ['Person', (row) => row.name],
  ['This week', (row) => `${hours(row.loggedMinutes)} of ${hours(row.expectedMinutes)}`],
  ['Missing days', (row) => row.missingDays],
  ['Open tasks', (row) => row.openTasks],
  ['Open blockers', (row) => row.openBlockers],
];

function Lists({ details }: { details: Details }): React.JSX.Element {
  const allTasks = (
    <Button size="small" component={Link} to={AppRoutes.Tasks}>
      All tasks
    </Button>
  );
  const tracksWork = useTracksWork();
  return (
    <Stack spacing={3}>
      {tracksWork && <MissingDays dates={details.missingDays} />}
      {tracksWork && (
        <SectionCard title="My next tasks" action={allTasks}>
          <NextTasks tasks={details.tasks} />
        </SectionCard>
      )}
      {details.team.length > 0 && (
        <SectionCard title="My team">
          <DataTable label="My team" rows={details.team} columns={teamColumns} />
        </SectionCard>
      )}
    </Stack>
  );
}

export function DashboardDetails(): React.JSX.Element | null {
  const details = useApi<Details>('/insights/dashboard');
  const data = details.data;
  return data && Array.isArray(data.tasks) ? <Lists details={data} /> : null;
}
