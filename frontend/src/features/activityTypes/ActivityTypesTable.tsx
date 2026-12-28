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
import type { ActivityType } from '@/features/activityTypes/activityTypesApi';
import { ActivityTypeMessages } from '@/shared/constants/activityTypeMessages';

interface TableProps {
  types: ActivityType[];
  onEdit: (type: ActivityType) => void;
  onToggle: (type: ActivityType) => void;
}

function RowActions(props: TableProps & { type: ActivityType }): React.JSX.Element {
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
  const paged = usePaged(props.types);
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
          {paged.shown.map((type) => (
            <TypeRow key={type.id} type={type} {...props} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
