import { Section } from '@/shared/components/Section';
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

function Trail<T>(props: {
  title: string;
  emptyText: string;
  columns: Column<T>[];
  rows: T[];
}): React.JSX.Element {
  return (
    <Section title={props.title}>
      <DataTable
        label={props.title}
        columns={props.columns}
        rows={props.rows}
        emptyText={props.emptyText}
        isShort
      />
    </Section>
  );
}

export function TaskTrail({ task }: { task: Task }): React.JSX.Element {
  return (
    <>
      <Trail
        title="Time logged"
        emptyText="No time logged yet."
        columns={LOG_COLUMNS}
        rows={task.logs ?? []}
      />
      <Trail
        title="History"
        emptyText="No changes yet."
        columns={CHANGE_COLUMNS}
        rows={task.history ?? []}
      />
    </>
  );
}
