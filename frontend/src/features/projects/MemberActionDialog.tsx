import { useMutation, useQueryClient } from '@tanstack/react-query';
import { makeOwner, removeMember, type Member } from '@/features/projects/projectsApi';
import { ConfirmActionDialog } from '@/shared/components/ConfirmActionDialog';
import { ProjectMessages } from '@/shared/constants/projectMessages';

export interface MemberAction {
  kind: 'remove' | 'makeOwner';
  member: Member;
}

export function MemberActionDialog(props: {
  projectId: string;
  action: MemberAction;
  onClose: () => void;
}): React.JSX.Element {
  const { kind, member } = props.action;
  const queries = useQueryClient();
  const run = useMutation({
    mutationFn: async () => {
      const send = kind === 'remove' ? removeMember : makeOwner;
      await send(props.projectId, member.employeeId);
      await queries.invalidateQueries();
      props.onClose();
    },
  });
  return (
    <ConfirmActionDialog
      title={`${ProjectMessages[kind]}: ${member.name}`}
      detail={ProjectMessages[`${kind}Detail`]}
      confirmLabel={ProjectMessages[kind]}
      isPending={run.isPending}
      error={run.error}
      onConfirm={() => {
        run.mutate();
      }}
      onClose={props.onClose}
    />
  );
}
