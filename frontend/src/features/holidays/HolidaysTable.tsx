import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { RowMenu } from '@/shared/components/RowMenu';
import {
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import type { Holiday } from '@/features/holidays/holidaysApi';
import { CalendarMessages } from '@/shared/constants/calendarMessages';
import { dayName, isWeekOff, type WeekOffRule } from '@/shared/weekOffs';

interface TableProps {
  holidays: Holiday[];
  rulesOn: (date: string) => WeekOffRule[];
  onEdit: (holiday: Holiday) => void;
  onDelete: (holiday: Holiday) => void;
}

const HEADINGS = [
  CalendarMessages.date,
  CalendarMessages.day,
  CalendarMessages.name,
  CalendarMessages.kind,
  CalendarMessages.note,
  CalendarMessages.actions,
];

function HolidayMenu(props: TableProps & { holiday: Holiday }): React.JSX.Element {
  const { holiday } = props;
  return (
    <RowMenu
      name={holiday.name}
      choices={[
        {
          label: 'Edit',
          onClick: () => {
            props.onEdit(holiday);
          },
        },
        {
          label: 'Delete',
          tone: 'error.main',
          onClick: () => {
            props.onDelete(holiday);
          },
        },
      ]}
    />
  );
}

function HolidayRow(props: TableProps & { holiday: Holiday }): React.JSX.Element {
  const { holiday } = props;
  const off = isWeekOff(props.rulesOn(holiday.date), holiday.date);
  return (
    <TableRow hover>
      <TableCell>{holiday.date}</TableCell>
      <TableCell>{dayName(holiday.date)}</TableCell>
      <TableCell>{holiday.name}</TableCell>
      <TableCell>{CalendarMessages.kinds[holiday.kind]}</TableCell>
      <TableCell>{off ? CalendarMessages.onWeekOff : ''}</TableCell>
      <TableCell align="right">
        <HolidayMenu {...props} />
      </TableCell>
    </TableRow>
  );
}

export function HolidaysTable(props: TableProps): React.JSX.Element {
  const paged = usePaged(props.holidays);
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={CalendarMessages.holidays}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell
                key={heading}
                align={heading === CalendarMessages.actions ? 'right' : 'left'}
              >
                {heading}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {paged.shown.map((holiday) => (
            <HolidayRow key={holiday.id} holiday={holiday} {...props} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
