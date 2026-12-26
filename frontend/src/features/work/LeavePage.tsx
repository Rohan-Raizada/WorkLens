import { Chip, Stack, Typography } from '@mui/material';
import { useApi } from './data';
import { Page } from './kit';
import { ApplyLeave, RequestCompOff } from './LeaveActions';
import { CompOffs, Requests } from './LeaveLists';

interface Balance {
  leaveTypeId: string;
  typeName: string;
  allowed: number;
  used: number;
  available: number;
}

function Balances(): React.JSX.Element {
  const balances = useApi<Balance[]>('/leave/balances');
  return (
    <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
      {balances.data?.map((entry) => (
        <Chip
          key={entry.leaveTypeId}
          variant="outlined"
          label={`${entry.typeName}: ${String(entry.available)} of ${String(entry.allowed)} left`}
        />
      ))}
    </Stack>
  );
}

function Section(props: { title: string; children: React.ReactNode }): React.JSX.Element {
  return (
    <>
      <Typography variant="h6">{props.title}</Typography>
      {props.children}
    </>
  );
}

function TeamSections(): React.JSX.Element {
  return (
    <>
      <Section title="Team requests">
        <Requests team />
      </Section>
      <Section title="Team comp-off">
        <CompOffs team />
      </Section>
    </>
  );
}

export function LeavePage({ canApprove }: { canApprove: boolean }): React.JSX.Element {
  const actions = (
    <>
      <RequestCompOff />
      <ApplyLeave />
    </>
  );
  return (
    <Page title="Leave" actions={actions}>
      <Balances />
      <Section title="My requests">
        <Requests team={false} />
      </Section>
      <Section title="My comp-off">
        <CompOffs team={false} />
      </Section>
      {canApprove && <TeamSections />}
    </Page>
  );
}
