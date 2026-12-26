import { useMutation, useQueryClient } from '@tanstack/react-query';
import { deleteHoliday, type Holiday } from '@/features/holidays/holidaysApi';
import { ConfirmActionDialog } from '@/shared/components/ConfirmActionDialog';
import { CalendarMessages } from '@/shared/constants/calendarMessages';

export function DeleteHolidayDialog(props: {
  holiday: Holiday;
  onClose: () => void;
}): React.JSX.Element {
  const queries = useQueryClient();
  const remove = useMutation({
    mutationFn: async () => {
      await deleteHoliday(props.holiday);
      await queries.invalidateQueries();
      props.onClose();
    },
  });
  return (
    <ConfirmActionDialog
      title={`${CalendarMessages.deleteFor(props.holiday.name)}?`}
      detail={CalendarMessages.deleteDetail}
      confirmLabel={CalendarMessages.delete}
      isPending={remove.isPending}
      error={remove.error}
      onConfirm={() => {
        remove.mutate();
      }}
      onClose={props.onClose}
    />
  );
}
