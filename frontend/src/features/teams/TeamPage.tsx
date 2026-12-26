import { Edit } from '@mui/icons-material';
import { Button, Link, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link as RouterLink, useParams } from 'react-router';
import { TeamDialog } from '@/features/teams/TeamDialog';
import { TeamMembers } from '@/features/teams/TeamMembers';
import { getTeam, type Team } from '@/features/teams/teamsApi';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { TeamMessages } from '@/shared/constants/teamMessages';

function Summary({ team, onEdit }: { team: Team; onEdit: () => void }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Stack sx={{ flexGrow: 1 }}>
        <Typography variant="h4" component="h1">
          {team.name}
        </Typography>
        <Typography variant="body2">
          {`${TeamMessages.lead}: ${team.leadName ?? TeamMessages.noLead}`}
        </Typography>
        {team.description !== null && <Typography>{team.description}</Typography>}
      </Stack>
      <Button variant="outlined" startIcon={<Edit />} onClick={onEdit}>
        {TeamMessages.editTeam}
      </Button>
    </Stack>
  );
}

function Detail({ team }: { team: Team }): React.JSX.Element {
  const [isEditing, setEditing] = useState(false);
  return (
    <Stack spacing={3}>
      <Link component={RouterLink} to={AppRoutes.Teams}>
        {TeamMessages.back}
      </Link>
      <Summary
        team={team}
        onEdit={() => {
          setEditing(true);
        }}
      />
      <TeamMembers team={team} />
      {isEditing && (
        <TeamDialog
          team={team}
          onClose={() => {
            setEditing(false);
          }}
        />
      )}
    </Stack>
  );
}

export function TeamPage(): React.JSX.Element {
  const { teamId = '' } = useParams();
  const team = useQuery({ queryKey: ['team', teamId], queryFn: () => getTeam(teamId) });
  if (team.isError) return <LoadFailed onRetry={() => void team.refetch()} />;
  if (team.data === undefined) return <FullPageSpinner />;
  return <Detail team={team.data} />;
}
