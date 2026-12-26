import { Block, CheckCircle, Edit } from '@mui/icons-material';
import {
  Chip,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import { currentDays } from '@/features/leaveTypes/leaveTypeForm';
import type { LeaveType } from '@/features/leaveTypes/leaveTypesApi';
import { RowAction } from '@/shared/components/RowAction';
import { LeaveTypeMessages, ReferenceMessages } from '@/shared/constants/referenceMessages';

interface TableProps {
  types: LeaveType[];
  onEdit: (type: LeaveType) => void;
  onToggle: (type: LeaveType) => void;
}

const HEADINGS = [
  ReferenceMessages.name,
  ReferenceMessages.code,
  LeaveTypeMessages.behavior,
  LeaveTypeMessages.requiresApproval,
  LeaveTypeMessages.entitlement,
  ReferenceMessages.status,
  ReferenceMessages.actions,
];

const cellsOf = (type: LeaveType): string[] => [
  type.name,
  type.code,
  LeaveTypeMessages.behaviors[type.behavior],
  type.requiresApproval ? ReferenceMessages.yes : ReferenceMessages.no,
  currentDays(type, new Date().getFullYear())?.toString() ?? '-',
];

function RowActions(props: TableProps & { type: LeaveType }): React.JSX.Element {
  const { type } = props;
  const toggle = type.isActive ? 'deactivateFor' : 'activateFor';
  return (
    <>
      <RowAction
        label={ReferenceMessages.editFor(type.name)}
        icon={<Edit />}
        onClick={() => {
          props.onEdit(type);
        }}
      />
      <RowAction
        label={ReferenceMessages[toggle](type.name)}
        icon={type.isActive ? <Block /> : <CheckCircle />}
        onClick={() => {
          props.onToggle(type);
        }}
      />
    </>
  );
}

function TypeRow(props: TableProps & { type: LeaveType }): React.JSX.Element {
  const { type } = props;
  return (
    <TableRow hover>
      {cellsOf(type).map((cell, index) => (
        <TableCell key={HEADINGS[index]}>{cell}</TableCell>
      ))}
      <TableCell>
        <Chip
          size="small"
          label={type.isActive ? ReferenceMessages.active : ReferenceMessages.inactive}
        />
      </TableCell>
      <TableCell sx={{ whiteSpace: 'nowrap' }}>
        <RowActions {...props} />
      </TableCell>
    </TableRow>
  );
}

export function LeaveTypesTable(props: TableProps): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={LeaveTypeMessages.title}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell key={heading}>{heading}</TableCell>
            ))}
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
