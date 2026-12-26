import { Alert, Stack } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { DeleteHolidayDialog } from '@/features/holidays/DeleteHolidayDialog';
import { HolidayDialog } from '@/features/holidays/HolidayDialog';
import { HolidayFilters } from '@/features/holidays/HolidayFilters';
import { HolidayList } from '@/features/holidays/HolidayList';
import {
  listOfficeOptions,
  type Calendar,
  type Holiday,
  type OfficeOption,
} from '@/features/holidays/holidaysApi';
import { ListHeading } from '@/shared/components/ListHeading';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { CalendarMessages } from '@/shared/constants/calendarMessages';

type Open = { kind: 'edit'; holiday: Holiday | null } | { kind: 'delete'; holiday: Holiday };

function Dialogs(props: {
  calendar: Calendar;
  open: Open | null;
  onClose: () => void;
}): React.JSX.Element | null {
  const { open, onClose } = props;
  if (open === null) return null;
  return open.kind === 'edit' ? (
    <HolidayDialog calendar={props.calendar} holiday={open.holiday} onClose={onClose} />
  ) : (
    <DeleteHolidayDialog holiday={open.holiday} onClose={onClose} />
  );
}

interface HolidaysState {
  calendar: Calendar;
  setCalendar: (calendar: Calendar) => void;
  open: Open | null;
  setOpen: (open: Open | null) => void;
}

function useHolidaysState(offices: OfficeOption[]): HolidaysState {
  const [calendar, setCalendar] = useState<Calendar>(() => ({
    officeId: offices[0]?.id ?? '',
    year: new Date().getFullYear(),
  }));
  const [open, setOpen] = useState<Open | null>(null);
  return { calendar, setCalendar, open, setOpen };
}

function Heading({ onNew }: { onNew: (holiday: null) => void }): React.JSX.Element {
  return (
    <ListHeading
      title={CalendarMessages.holidays}
      newLabel={CalendarMessages.addHoliday}
      onNew={() => {
        onNew(null);
      }}
    />
  );
}

function Holidays({ offices }: { offices: OfficeOption[] }): React.JSX.Element {
  const { calendar, setCalendar, open, setOpen } = useHolidaysState(offices);
  const edit = (holiday: Holiday | null): void => {
    setOpen({ kind: 'edit', holiday });
  };
  return (
    <Stack spacing={3}>
      <Heading onNew={edit} />
      <HolidayFilters offices={offices} calendar={calendar} onChange={setCalendar} />
      <HolidayList
        calendar={calendar}
        onEdit={edit}
        onDelete={(holiday) => {
          setOpen({ kind: 'delete', holiday });
        }}
      />
      <Dialogs
        calendar={calendar}
        open={open}
        onClose={() => {
          setOpen(null);
        }}
      />
    </Stack>
  );
}

export function HolidaysPage(): React.JSX.Element {
  const offices = useQuery({ queryKey: ['offices', 'options'], queryFn: listOfficeOptions });
  if (offices.isError) return <LoadFailed onRetry={() => void offices.refetch()} />;
  if (offices.data === undefined) return <FullPageSpinner />;
  const active = offices.data.filter((office) => office.isActive);
  if (active.length === 0) return <Alert severity="info">{CalendarMessages.noOffice}</Alert>;
  return <Holidays offices={active} />;
}
