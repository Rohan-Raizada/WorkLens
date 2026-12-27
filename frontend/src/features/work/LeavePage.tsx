import { Alert, Chip, Stack, Typography } from '@mui/material';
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

/** Leads and above have no balances or comp-off of their own. */
function MyLeave({ counted }: { counted: boolean }): React.JSX.Element {
  return (
    <>
      {counted ? (
        <Balances />
      ) : (
        <Alert severity="info">
          Your leave is not counted against a balance. Your manager still approves it.
        </Alert>
      )}
      <Section title="My requests">
        <Requests team={false} />
      </Section>
      {counted && (
        <Section title="My comp-off">
          <CompOffs team={false} />
        </Section>
      )}
    </>
  );
}

export function LeavePage({ canApprove }: { canApprove: boolean }): React.JSX.Element {
  const policy = useApi<{ counted: boolean }>('/leave/policy');
  const counted = policy.data?.counted !== false;
  const actions = (
    <>
      {counted && <RequestCompOff />}
      <ApplyLeave />
    </>
  );
  return (
    <Page title="Leave" actions={actions}>
      <MyLeave counted={counted} />
      {canApprove && <TeamSections />}
    </Page>
  );
}
