import { saveTeam, type Team } from '@/features/teams/teamsApi';
import { StatusToggleDialog } from '@/shared/components/StatusToggleDialog';

export function TeamStatusDialog(props: { team: Team; onClose: () => void }): React.JSX.Element {
  const { team } = props;
  return (
    <StatusToggleDialog
      name={team.name}
      isActive={team.isActive}
      apply={(isActive) => saveTeam(team, { ...team, isActive })}
      onClose={props.onClose}
    />
  );
}
