import { Stack, Typography } from '@mui/material';
import { hours } from './data';
import type { Task } from './tasks';

function Section(props: { title: string; lines: string[] }): React.JSX.Element {
  return (
    <Stack spacing={0.5}>
      <Typography variant="h6">{props.title}</Typography>
      {props.lines.length === 0 && <Typography color="text.secondary">Nothing yet.</Typography>}
      {props.lines.map((line, index) => (
        <Typography key={index} variant="body2">
          {line}
        </Typography>
      ))}
    </Stack>
  );
}

export function TaskTrail({ task }: { task: Task }): React.JSX.Element {
  const logs = (task.logs ?? []).map(
    (log) => `${log.workDate} · ${log.person} · ${hours(log.minutes)} ${log.note ?? ''}`,
  );
  const history = (task.history ?? []).map(
    (entry) => `${new Date(`${entry.atUtc}Z`).toLocaleString()} · ${entry.actor} · ${entry.change}`,
  );
  return (
    <>
      <Section title="Time logged" lines={logs} />
      <Section title="History" lines={history} />
    </>
  );
}
