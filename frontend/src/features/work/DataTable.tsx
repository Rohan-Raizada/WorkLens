import {
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material';

export type Column<T> = [string, (row: T) => React.ReactNode];

interface Props<T> {
  label: string;
  columns: Column<T>[];
  rows: T[];
  actions?: (row: T) => React.ReactNode;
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

export function DataTable<T>(props: Props<T>): React.JSX.Element {
  if (props.rows.length === 0) {
    return <Typography color="text.secondary">Nothing here yet.</Typography>;
  }
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table size="small" aria-label={props.label}>
        <TableHead>
          <TableRow>
            {props.columns.map(([title]) => (
              <TableCell key={title}>{title}</TableCell>
            ))}
            {props.actions && <TableCell align="right">Actions</TableCell>}
          </TableRow>
        </TableHead>
        <TableBody>
          {props.rows.map((row, index) => (
            <Row key={index} {...props} row={row} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
