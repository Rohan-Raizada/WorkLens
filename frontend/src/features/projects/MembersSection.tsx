import { Section } from '@/shared/components/Section';
import { PersonAdd } from '@mui/icons-material';
import { Button } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { AddMembersDialog } from '@/features/projects/AddMembersDialog';
import { MemberActionDialog, type MemberAction } from '@/features/projects/MemberActionDialog';
import { MembersTable } from '@/features/projects/MembersTable';
import {
  listMembers,
  listPeople,
  type Member,
  type Person,
  type Project,
} from '@/features/projects/projectsApi';
import { ProjectMessages } from '@/shared/constants/projectMessages';

function AddButton({ onClick }: { onClick: () => void }): React.JSX.Element {
  return (
    <Button variant="outlined" startIcon={<PersonAdd />} onClick={onClick}>
      {ProjectMessages.addMembers}
    </Button>
  );
}

type Open = MemberAction | { kind: 'add' };

function useMembers({ id, canManageMembers }: Project): { members: Member[]; people: Person[] } {
  const members = useQuery({
    queryKey: ['projects', id, 'members'],
    queryFn: () => listMembers(id),
  });
  const people = useQuery({
    queryKey: ['projects', 'people'],
    queryFn: listPeople,
    enabled: canManageMembers,
  });
  return { members: members.data ?? [], people: people.data ?? [] };
}

function Dialogs(props: {
  projectId: string;
  open: Open | null;
  candidates: Person[];
  onClose: () => void;
}): React.JSX.Element | null {
  const { projectId, open, onClose } = props;
  if (open === null) return null;
  return open.kind === 'add' ? (
    <AddMembersDialog projectId={projectId} candidates={props.candidates} onClose={onClose} />
  ) : (
    <MemberActionDialog projectId={projectId} action={open} onClose={onClose} />
  );
}

export function MembersSection({ project }: { project: Project }): React.JSX.Element {
  const { members, people } = useMembers(project);
  const [open, setOpen] = useState<Open | null>(null);
  const joined = new Set(members.map((member) => member.employeeId));
  const add = (): void => {
    setOpen({ kind: 'add' });
  };
  return (
    <Section
      title={ProjectMessages.members}
      action={project.canManageMembers && <AddButton onClick={add} />}
    >
      <MembersTable
        members={members}
        canManage={project.canManageMembers}
        ownerIds={new Set(people.filter((person) => person.canOwn).map((person) => person.id))}
        onAction={setOpen}
      />
      <Dialogs
        projectId={project.id}
        open={open}
        candidates={people.filter((person) => !joined.has(person.id))}
        onClose={() => {
          setOpen(null);
        }}
      />
    </Section>
  );
}
