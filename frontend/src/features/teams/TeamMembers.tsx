import { Section } from '@/shared/components/Section';
import { EmptyState } from '@/shared/components/EmptyState';
import { Add } from '@mui/icons-material';
import { Button } from '@mui/material';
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

function AddButton({ onClick }: { onClick: () => void }): React.JSX.Element {
  return (
    <Button variant="outlined" startIcon={<Add />} onClick={onClick}>
      {TeamMessages.addMembers}
    </Button>
  );
}

function Members(props: {
  members: TeamMember[];
  onRemove: (member: TeamMember) => void;
}): React.JSX.Element {
  return props.members.length === 0 ? (
    <EmptyState text={TeamMessages.noMembers} />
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
    <Section title={TeamMessages.members} action={team.isActive && <AddButton onClick={add} />}>
      <Members members={members.data} onRemove={remove} />
      <Dialogs team={team} open={open} onClose={close} />
    </Section>
  );
}
