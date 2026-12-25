import { Block, CheckCircle, Edit } from '@mui/icons-material';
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
import type { ActivityType } from '@/features/activityTypes/activityTypesApi';
import { ActivityTypeMessages } from '@/shared/constants/activityTypeMessages';

interface TableProps {
  types: ActivityType[];
  onEdit: (type: ActivityType) => void;
  onToggle: (type: ActivityType) => void;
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

function RowActions(props: TableProps & { type: ActivityType }): React.JSX.Element {
  const { type } = props;
  const label = type.isActive
    ? ActivityTypeMessages.deactivateFor(type.name)
    : ActivityTypeMessages.activateFor(type.name);
  return (
    <>
      <Action
        label={ActivityTypeMessages.editFor(type.name)}
        icon={<Edit />}
        onClick={() => {
          props.onEdit(type);
        }}
      />
      <Action
        label={label}
        icon={type.isActive ? <Block /> : <CheckCircle />}
        onClick={() => {
          props.onToggle(type);
        }}
      />
    </>
  );
}

const yesNo = (value: boolean): string =>
  value ? ActivityTypeMessages.yes : ActivityTypeMessages.no;

function TypeRow(props: TableProps & { type: ActivityType }): React.JSX.Element {
  const { type } = props;
  const status = type.isActive ? ActivityTypeMessages.active : ActivityTypeMessages.inactive;
  return (
    <TableRow hover>
      <TableCell>{type.code}</TableCell>
      <TableCell>{type.name}</TableCell>
      <TableCell>{ActivityTypeMessages.buckets[type.bucket]}</TableCell>
      <TableCell>{yesNo(type.countsAsWork)}</TableCell>
      <TableCell>{yesNo(type.mandatory)}</TableCell>
      <TableCell>{yesNo(type.nonBillable)}</TableCell>
      <TableCell>
        <Chip size="small" label={status} />
      </TableCell>
      <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
        <RowActions {...props} />
      </TableCell>
    </TableRow>
  );
}

const HEADINGS = [
  ActivityTypeMessages.code,
  ActivityTypeMessages.name,
  ActivityTypeMessages.bucket,
  ActivityTypeMessages.countsAsWork,
  ActivityTypeMessages.mandatory,
  ActivityTypeMessages.nonBillable,
  ActivityTypeMessages.status,
];

export function ActivityTypesTable(props: TableProps): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={ActivityTypeMessages.title}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell key={heading}>{heading}</TableCell>
            ))}
            <TableCell align="right">{ActivityTypeMessages.actions}</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {props.types.map((type) => (
            <TypeRow key={type.id} type={type} {...props} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
