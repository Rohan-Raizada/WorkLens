import { useMutation, useQueryClient } from '@tanstack/react-query';
import {
  setActivityTypeActive,
  type ActivityType,
} from '@/features/activityTypes/activityTypesApi';
import { ConfirmActionDialog } from '@/shared/components/ConfirmActionDialog';
import { ActivityTypeMessages } from '@/shared/constants/activityTypeMessages';

export function ActivityTypeStatusDialog(props: {
  type: ActivityType;
  onClose: () => void;
}): React.JSX.Element {
  const { type } = props;
  const queries = useQueryClient();
  const action = useMutation({
    mutationFn: async () => {
      await setActivityTypeActive(type, !type.isActive);
      await queries.invalidateQueries();
      props.onClose();
    },
  });
  const verb = type.isActive ? 'deactivate' : 'activate';
  return (
    <ConfirmActionDialog
      title={`${ActivityTypeMessages[verb]} ${type.name}?`}
      detail={ActivityTypeMessages[`${verb}Detail`]}
      confirmLabel={ActivityTypeMessages[verb]}
      isPending={action.isPending}
      error={action.error}
      onConfirm={() => {
        action.mutate();
      }}
      onClose={props.onClose}
    />
  );
}
