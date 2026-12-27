import {
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
} from '@mui/material';
import { useState } from 'react';
import { EmptyState } from '@/shared/components/EmptyState';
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
}

function Row<T>(props: Props<T> & { row: T }): React.JSX.Element {
  return (
    <TableRow hover>
      {props.columns.map(([title, cell]) => (
        <TableCell key={title}>{cell(props.row)}</TableCell>
      ))}
      {props.actions && <TableCell align="right">{props.actions(props.row)}</TableCell>}
    </TableRow>
  );
}

const PAGE_SIZE = 25;
const SHORT_HEIGHT = 160;

function Pages(props: {
  count: number;
  page: number;
  onChange: (page: number) => void;
}): React.JSX.Element | null {
  if (props.count <= PAGE_SIZE) return null;
  return (
    <TablePagination
      component="div"
      count={props.count}
      page={props.page}
      rowsPerPage={PAGE_SIZE}
      rowsPerPageOptions={[PAGE_SIZE]}
      onPageChange={(_, next) => {
        props.onChange(next);
      }}
    />
  );
}

const heightOf = (isShort: boolean | undefined): object =>
  isShort === true ? { maxHeight: SHORT_HEIGHT } : {};

/** One page of rows on screen; all of them on paper. */
function useShown<T>(rows: T[], page: number): T[] {
  const isPrinting = usePrinting();
  return isPrinting ? rows : rows.slice(page * PAGE_SIZE, (page + 1) * PAGE_SIZE);
}

export function DataTable<T>(props: Props<T>): React.JSX.Element {
  const [wanted, setPage] = useState(0);
  const page = Math.min(wanted, Math.max(0, Math.ceil(props.rows.length / PAGE_SIZE) - 1));
  const shown = useShown(props.rows, page);
  if (props.rows.length === 0) {
    return <EmptyState text={props.emptyText ?? 'Nothing here yet.'} />;
  }
  return (
    <TableContainer component={Paper} variant="outlined" sx={heightOf(props.isShort)}>
      <Table size="small" aria-label={props.label} stickyHeader={props.isShort === true}>
        <TableHead>
          <TableRow>
            {props.columns.map(([title]) => (
              <TableCell key={title}>{title}</TableCell>
            ))}
            {props.actions && <TableCell align="right">Action</TableCell>}
          </TableRow>
        </TableHead>
        <TableBody>
          {shown.map((row, index) => (
            <Row key={index} {...props} row={row} />
          ))}
        </TableBody>
      </Table>
      <Pages count={props.rows.length} page={page} onChange={setPage} />
    </TableContainer>
  );
}
