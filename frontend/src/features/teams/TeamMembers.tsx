import { Add } from '@mui/icons-material';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { AddMembersDialog } from '@/features/teams/AddMembersDialog';
import { MembersTable } from '@/features/teams/MembersTable';
import { RemoveMemberDialog } from '@/features/teams/RemoveMemberDialog';
import { listMembers, type Team, type TeamMember } from '@/features/teams/teamsApi';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { TeamMessages } from '@/shared/constants/teamMessages';

type Open = { kind: 'add' } | { kind: 'remove'; member: TeamMember } | null;

function Dialogs(props: { team: Team; open: Open; onClose: () => void }): React.JSX.Element | null {
  const { team, open, onClose } = props;
  if (open === null) return null;
  return open.kind === 'add' ? (
    <AddMembersDialog teamId={team.id} onClose={onClose} />
  ) : (
    <RemoveMemberDialog team={team} member={open.member} onClose={onClose} />
  );
}

function Heading(props: { team: Team; onAdd: () => void }): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Typography variant="h6" component="h2" sx={{ flexGrow: 1 }}>
        {TeamMessages.members}
      </Typography>
      {props.team.isActive && (
        <Button variant="contained" startIcon={<Add />} onClick={props.onAdd}>
          {TeamMessages.addMembers}
        </Button>
      )}
    </Stack>
  );
}

function Members(props: {
  members: TeamMember[];
  onRemove: (member: TeamMember) => void;
}): React.JSX.Element {
  return props.members.length === 0 ? (
    <Alert severity="info">{TeamMessages.noMembers}</Alert>
  ) : (
    <MembersTable members={props.members} onRemove={props.onRemove} />
  );
}

export function TeamMembers({ team }: { team: Team }): React.JSX.Element {
  const [open, setOpen] = useState<Open>(null);
  const members = useQuery({
    queryKey: ['teamMembers', team.id],
    queryFn: () => listMembers(team.id),
  });
  if (members.isError) return <LoadFailed onRetry={() => void members.refetch()} />;
  if (members.data === undefined) return <FullPageSpinner />;
  const add = (): void => {
    setOpen({ kind: 'add' });
  };
  const remove = (member: TeamMember): void => {
    setOpen({ kind: 'remove', member });
  };
  const close = (): void => {
    setOpen(null);
  };
  return (
    <Stack spacing={2}>
      <Heading team={team} onAdd={add} />
      <Members members={members.data} onRemove={remove} />
      <Dialogs team={team} open={open} onClose={close} />
    </Stack>
  );
}
