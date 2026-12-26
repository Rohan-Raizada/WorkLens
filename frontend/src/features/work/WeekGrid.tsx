import {
  Button,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material';
import { useState } from 'react';
import { hours, today, useApi } from './data';
import { Loaded } from './kit';
import { LogDialog, type Log } from './LogDialog';
import { isMissing, rowKey, weekOf, type LogDay, type LogRange } from './logs';

interface Cell {
  date: string;
  row: Log;
  log?: Log;
}

const nameOf = (log: Log): string =>
  [log.projectName || 'Company events', log.taskKey, log.activityName].filter(Boolean).join(' · ');

function DayHead({ day }: { day: LogDay }): React.JSX.Element {
  return (
    <TableCell align="center">
      {day.date.slice(5)}
      <Typography variant="caption" sx={{ display: 'block' }} color="text.secondary">
        {isMissing(day, today()) ? 'missing' : hours(day.loggedMinutes)}
      </Typography>
    </TableCell>
  );
}

/** One cell per day; several entries or an event entry are edited in the day view. */
function DayCell(props: {
  logs: Log[];
  cell: Cell;
  onPick: (cell: Cell) => void;
}): React.JSX.Element {
  const { logs, cell } = props;
  const total = logs.reduce((sum, log) => sum + log.minutes, 0);
  const isFixed = logs.length > 1 || logs.some((log) => log.eventId !== null);
  const only = logs[0];
  return (
    <TableCell align="center">
      <Button
        size="small"
        disabled={isFixed || (only === undefined && cell.row.eventId !== null)}
        aria-label={`${nameOf(cell.row)} on ${cell.date}`}
        onClick={() => {
          props.onPick(only ? { ...cell, log: only } : cell);
        }}
      >
        {total === 0 ? '+' : hours(total)}
      </Button>
    </TableCell>
  );
}

function Grid(props: { range: LogRange; onPick: (cell: Cell) => void }): React.JSX.Element {
  const { logs, days } = props.range;
  const rows = [...new Map(logs.map((log) => [rowKey(log), log])).values()];
  if (rows.length === 0) return <Typography>Nothing logged this week yet.</Typography>;
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table size="small" aria-label="Week">
        <TableHead>
          <TableRow>
            <TableCell>Work</TableCell>
            {days.map((day) => (
              <DayHead key={day.date} day={day} />
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map((row) => (
            <GridRow key={rowKey(row)} row={row} range={props.range} onPick={props.onPick} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}

function GridRow(props: {
  row: Log;
  range: LogRange;
  onPick: (cell: Cell) => void;
}): React.JSX.Element {
  const { row, range } = props;
  const mine = range.logs.filter((log) => rowKey(log) === rowKey(row));
  return (
    <TableRow>
      <TableCell>{nameOf(row)}</TableCell>
      {range.days.map((day) => (
        <DayCell
          key={day.date}
          logs={mine.filter((log) => log.workDate === day.date)}
          cell={{ date: day.date, row }}
          onPick={props.onPick}
        />
      ))}
    </TableRow>
  );
}

const presetOf = (row: Log): Record<string, string> => ({
  projectId: row.projectId ?? '',
  taskId: row.taskId ?? '',
  activityTypeId: row.activityTypeId,
});

export function WeekGrid({ date }: { date: string }): React.JSX.Element {
  const [picked, setPicked] = useState<Cell | null>(null);
  const { from, to } = weekOf(date);
  const week = useApi<LogRange>(`/worklogs?from=${from}&to=${to}`);
  const close = (): void => {
    setPicked(null);
  };
  return (
    <>
      <Loaded query={week}>{(range) => <Grid range={range} onPick={setPicked} />}</Loaded>
      {picked !== null && (
        <LogDialog
          date={picked.date}
          preset={presetOf(picked.row)}
          {...(picked.log ? { log: picked.log } : {})}
          onClose={close}
        />
      )}
    </>
  );
}
