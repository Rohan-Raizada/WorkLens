import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { RowMenu } from '@/shared/components/RowMenu';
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
  return (
    <RowMenu
      name={type.name}
      choices={[
        {
          label: 'Edit',
          onClick: () => {
            props.onEdit(type);
          },
        },
        {
          label: type.isActive ? 'Deactivate' : 'Activate',
          onClick: () => {
            props.onToggle(type);
          },
        },
      ]}
    />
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
      <TableCell align="right">
        <RowActions {...props} />
      </TableCell>
    </TableRow>
  );
}

export function LeaveTypesTable(props: TableProps): React.JSX.Element {
  const paged = usePaged(props.types);
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={LeaveTypeMessages.title}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell
                key={heading}
                align={heading === ReferenceMessages.actions ? 'right' : 'left'}
              >
                {heading}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {paged.shown.map((type) => (
            <TypeRow key={type.id} type={type} {...props} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
