import { useMutation, useQueryClient } from '@tanstack/react-query';
import { deactivateOffice, type Office } from '@/features/offices/officesApi';
import { ConfirmActionDialog } from '@/shared/components/ConfirmActionDialog';
import { OfficeMessages } from '@/shared/constants/officeMessages';

export function DeactivateOfficeDialog(props: {
  office: Office;
  onClose: () => void;
}): React.JSX.Element {
  const queries = useQueryClient();
  const action = useMutation({
    mutationFn: async () => {
      await deactivateOffice(props.office);
      await queries.invalidateQueries();
      props.onClose();
    },
  });
  return (
    <ConfirmActionDialog
      title={OfficeMessages.deactivateTitle(props.office.name)}
      detail={OfficeMessages.deactivateDetail}
      confirmLabel={OfficeMessages.deactivate}
      isPending={action.isPending}
      error={action.error}
      onConfirm={() => {
        action.mutate();
      }}
      onClose={props.onClose}
    />
  );
}
