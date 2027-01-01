import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ConfirmActionDialog } from '@/shared/components/ConfirmActionDialog';
import { ReferenceMessages } from '@/shared/constants/referenceMessages';

/** Confirms activating or deactivating a piece of reference data. */
export function StatusToggleDialog(props: {
  name: string;
  isActive: boolean;
  apply: (isActive: boolean) => Promise<unknown>;
  onClose: () => void;
}): React.JSX.Element {
  const queries = useQueryClient();
  const action = useMutation({
    mutationFn: async () => {
      await props.apply(!props.isActive);
      await queries.invalidateQueries();
      props.onClose();
    },
  });
  const verb = props.isActive ? 'deactivate' : 'activate';
  return (
    <ConfirmActionDialog
      title={`${ReferenceMessages[verb]} ${props.name}?`}
      detail={ReferenceMessages[`${verb}Detail`]}
      confirmLabel={ReferenceMessages[verb]}
      isPending={action.isPending}
      error={action.error}
      onConfirm={() => {
        action.mutate();
      }}
      onClose={props.onClose}
    />
  );
}
