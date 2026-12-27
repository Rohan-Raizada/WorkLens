import { Stack, Typography } from '@mui/material';
import { hours } from './data';
import { DataTable, type Column } from './DataTable';
import type { Task } from './tasks';

type Log = NonNullable<Task['logs']>[number];
type Change = NonNullable<Task['history']>[number];

const LOG_COLUMNS: Column<Log>[] = [
  ['Date', (log) => log.workDate],
  ['Person', (log) => log.person],
  ['Time', (log) => hours(log.minutes)],
  ['Note', (log) => log.note ?? '—'],
];

const CHANGE_COLUMNS: Column<Change>[] = [
  ['When', (entry) => new Date(`${entry.atUtc}Z`).toLocaleString()],
  ['Changed by', (entry) => entry.actor],
  ['Change', (entry) => entry.change],
];

function Section<T>(props: { title: string; columns: Column<T>[]; rows: T[] }): React.JSX.Element {
  return (
    <Stack spacing={1}>
      <Typography variant="h6">{props.title}</Typography>
      <DataTable label={props.title} columns={props.columns} rows={props.rows} isShort />
    </Stack>
  );
}

export function TaskTrail({ task }: { task: Task }): React.JSX.Element {
  return (
    <>
      <Section title="Time logged" columns={LOG_COLUMNS} rows={task.logs ?? []} />
      <Section title="History" columns={CHANGE_COLUMNS} rows={task.history ?? []} />
    </>
  );
}
