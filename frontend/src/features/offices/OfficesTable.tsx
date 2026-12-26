import { Block, Edit, EventBusy } from '@mui/icons-material';
import {
  Chip,
  IconButton,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tooltip,
} from '@mui/material';
import type { Office } from '@/features/offices/officesApi';
import { CalendarMessages } from '@/shared/constants/calendarMessages';
import { OfficeMessages } from '@/shared/constants/officeMessages';

interface TableProps {
  offices: Office[];
  onEdit: (office: Office) => void;
  onDeactivate: (office: Office) => void;
  onWeekOffs: (office: Office) => void;
}

function Action(props: {
  label: string;
  icon: React.JSX.Element;
  onClick: () => void;
}): React.JSX.Element {
  return (
    <Tooltip title={props.label}>
      <IconButton aria-label={props.label} onClick={props.onClick}>
        {props.icon}
      </IconButton>
    </Tooltip>
  );
}

function RowActions(props: TableProps & { office: Office }): React.JSX.Element {
  const { office } = props;
  return (
    <>
      <Action
        label={OfficeMessages.editFor(office.name)}
        icon={<Edit />}
        onClick={() => {
          props.onEdit(office);
        }}
      />
      <Action
        label={CalendarMessages.weekOffsFor(office.name)}
        icon={<EventBusy />}
        onClick={() => {
          props.onWeekOffs(office);
        }}
      />
      {office.isActive && (
        <Action
          label={OfficeMessages.deactivateFor(office.name)}
          icon={<Block />}
          onClick={() => {
            props.onDeactivate(office);
          }}
        />
      )}
    </>
  );
}

function OfficeRow(props: TableProps & { office: Office }): React.JSX.Element {
  const { office } = props;
  return (
    <TableRow hover>
      <TableCell>{office.code}</TableCell>
      <TableCell>{office.name}</TableCell>
      <TableCell>{office.timeZoneId}</TableCell>
      <TableCell>{office.staffCount}</TableCell>
      <TableCell>
        <Chip
          size="small"
          label={office.isActive ? OfficeMessages.active : OfficeMessages.inactive}
        />
      </TableCell>
      <TableCell align="right">
        <RowActions {...props} />
      </TableCell>
    </TableRow>
  );
}

const HEADINGS = [
  OfficeMessages.code,
  OfficeMessages.name,
  OfficeMessages.timeZone,
  OfficeMessages.staff,
  OfficeMessages.status,
];

export function OfficesTable(props: TableProps): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={OfficeMessages.title}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell key={heading}>{heading}</TableCell>
            ))}
            <TableCell align="right">{OfficeMessages.actions}</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {props.offices.map((office) => (
            <OfficeRow key={office.id} office={office} {...props} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
