import { Alert, Stack } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { TeamDialog } from '@/features/teams/TeamDialog';
import { TeamFilters, type TeamFilter } from '@/features/teams/TeamFilters';
import { listTeams, type Team } from '@/features/teams/teamsApi';
import { TeamsTable } from '@/features/teams/TeamsTable';
import { TeamStatusDialog } from '@/features/teams/TeamStatusDialog';
import { ListHeading } from '@/shared/components/ListHeading';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { TeamMessages } from '@/shared/constants/teamMessages';

type Open = { kind: 'edit'; team: Team | null } | { kind: 'toggle'; team: Team } | null;

function Dialogs({ open, onClose }: { open: Open; onClose: () => void }): React.JSX.Element | null {
  if (open === null) return null;
  return open.kind === 'edit' ? (
    <TeamDialog team={open.team} onClose={onClose} />
  ) : (
    <TeamStatusDialog team={open.team} onClose={onClose} />
  );
}

const shown = (teams: Team[], filter: TeamFilter): Team[] =>
  teams.filter(
    (team) =>
      (filter.showInactive || team.isActive) &&
      team.name.toLowerCase().includes(filter.search.trim().toLowerCase()),
  );

function Heading({ onNew }: { onNew: (team: null) => void }): React.JSX.Element {
  return (
    <ListHeading
      title={TeamMessages.teams}
      newLabel={TeamMessages.newTeam}
      onNew={() => {
        onNew(null);
      }}
    />
  );
}

function Results(props: {
  teams: Team[];
  onEdit: (team: Team) => void;
  onToggle: (team: Team) => void;
}): React.JSX.Element {
  return props.teams.length === 0 ? (
    <Alert severity="info">{TeamMessages.noTeams}</Alert>
  ) : (
    <TeamsTable {...props} />
  );
}

function Teams({ teams }: { teams: Team[] }): React.JSX.Element {
  const [filter, setFilter] = useState<TeamFilter>({ search: '', showInactive: false });
  const [open, setOpen] = useState<Open>(null);
  const edit = (team: Team | null): void => {
    setOpen({ kind: 'edit', team });
  };
  const toggle = (team: Team): void => {
    setOpen({ kind: 'toggle', team });
  };
  const close = (): void => {
    setOpen(null);
  };
  return (
    <Stack spacing={3}>
      <Heading onNew={edit} />
      <TeamFilters filter={filter} onChange={setFilter} />
      <Results teams={shown(teams, filter)} onEdit={edit} onToggle={toggle} />
      <Dialogs open={open} onClose={close} />
    </Stack>
  );
}

export function TeamsPage(): React.JSX.Element {
  const teams = useQuery({ queryKey: ['teams'], queryFn: listTeams });
  if (teams.isError) return <LoadFailed onRetry={() => void teams.refetch()} />;
  if (teams.data === undefined) return <FullPageSpinner />;
  return <Teams teams={teams.data} />;
}
