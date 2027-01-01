import { useMutation, useQueryClient } from '@tanstack/react-query';
import { removeMember, type Team, type TeamMember } from '@/features/teams/teamsApi';
import { ConfirmActionDialog } from '@/shared/components/ConfirmActionDialog';
import { TeamMessages } from '@/shared/constants/teamMessages';

export function RemoveMemberDialog(props: {
  team: Team;
  member: TeamMember;
  onClose: () => void;
}): React.JSX.Element {
  const { team, member } = props;
  const queries = useQueryClient();
  const remove = useMutation({
    mutationFn: async () => {
      await removeMember(team.id, member.id);
      await queries.invalidateQueries();
      props.onClose();
    },
  });
  return (
    <ConfirmActionDialog
      title={`${TeamMessages.removeFor(member.displayName)}?`}
      detail={team.leadId === member.id ? TeamMessages.removeLeadDetail : TeamMessages.removeDetail}
      confirmLabel={TeamMessages.remove}
      isPending={remove.isPending}
      error={remove.error}
      onConfirm={() => {
        remove.mutate();
      }}
      onClose={props.onClose}
    />
  );
}
