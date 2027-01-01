import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { RowMenu, type RowChoice } from '@/shared/components/RowMenu';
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
import type { Office } from '@/features/offices/officesApi';
import { OfficeMessages } from '@/shared/constants/officeMessages';

interface TableProps {
  offices: Office[];
  onEdit: (office: Office) => void;
  onDeactivate: (office: Office) => void;
  onWeekOffs: (office: Office) => void;
}

function RowActions(props: TableProps & { office: Office }): React.JSX.Element {
  const { office } = props;
  const choices: RowChoice[] = [
    {
      label: 'Edit',
      onClick: () => {
        props.onEdit(office);
      },
    },
    {
      label: 'Week-offs',
      onClick: () => {
        props.onWeekOffs(office);
      },
    },
  ];
  if (office.isActive) {
    choices.push({
      label: 'Deactivate',
      onClick: () => {
        props.onDeactivate(office);
      },
    });
  }
  return <RowMenu name={office.name} choices={choices} />;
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
  const paged = usePaged(props.offices);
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
          {paged.shown.map((office) => (
            <OfficeRow key={office.id} office={office} {...props} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
