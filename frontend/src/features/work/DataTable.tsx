import {
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import { EmptyState } from '@/shared/components/EmptyState';
import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { usePrinting } from './usePrinting';

export type Column<T> = [string, (row: T) => React.ReactNode];

interface Props<T> {
  label: string;
  columns: Column<T>[];
  rows: T[];
  actions?: (row: T) => React.ReactNode;
  /** Keeps about three rows on screen and scrolls to the rest, under a fixed header. */
  isShort?: boolean;
  emptyText?: string;
  /** The rows are already one page; the screen shows its own pager. */
  isPagedByServer?: boolean;
}

function Row<T>(props: Props<T> & { row: T; hasActions: boolean }): React.JSX.Element {
  return (
    <TableRow hover>
      {props.columns.map(([title, cell]) => (
        <TableCell key={title}>{cell(props.row)}</TableCell>
      ))}
      {props.hasActions && <TableCell align="right">{props.actions?.(props.row)}</TableCell>}
    </TableRow>
  );
}

const SHORT_HEIGHT = 160;

const heightOf = (isShort: boolean | undefined): object =>
  isShort === true ? { maxHeight: SHORT_HEIGHT } : {};

/** One page of rows on screen; all of them on paper. */
function useShown<T>(props: Props<T>): { shown: T[]; pager: React.ReactNode } {
  const isPrinting = usePrinting();
  const paged = usePaged(props.rows);
  if (isPrinting || props.isPagedByServer === true) return { shown: props.rows, pager: null };
  return { shown: paged.shown, pager: <Pager {...paged.pager} /> };
}

export function DataTable<T>(props: Props<T>): React.JSX.Element {
  const { shown, pager } = useShown(props);
  // No column when there is nothing to do on any row.
  const hasActions = props.rows.some((row) => Boolean(props.actions?.(row)));
  if (props.rows.length === 0) {
    return <EmptyState text={props.emptyText ?? 'Nothing here yet.'} />;
  }
  return (
    <Paper variant="outlined">
      <TableContainer sx={heightOf(props.isShort)}>
        <Table size="small" aria-label={props.label} stickyHeader={props.isShort === true}>
          <TableHead>
            <TableRow>
              {props.columns.map(([title]) => (
                <TableCell key={title}>{title}</TableCell>
              ))}
              {hasActions && <TableCell align="right">Action</TableCell>}
            </TableRow>
          </TableHead>
          <TableBody>
            {shown.map((row, index) => (
              <Row key={index} {...props} row={row} hasActions={hasActions} />
            ))}
          </TableBody>
        </Table>
      </TableContainer>
      {pager}
    </Paper>
  );
}
