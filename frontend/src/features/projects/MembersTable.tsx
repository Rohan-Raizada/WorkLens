import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { RowMenu, type RowChoice } from '@/shared/components/RowMenu';
import {
  Chip,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import type { MemberAction } from '@/features/projects/MemberActionDialog';
import type { Member } from '@/features/projects/projectsApi';
import { ProjectMessages } from '@/shared/constants/projectMessages';

interface TableProps {
  members: Member[];
  canManage: boolean;
  ownerIds: ReadonlySet<string>;
  onAction: (action: MemberAction) => void;
}

const hasMenu = (props: TableProps, member: Member): boolean => props.canManage && !member.isOwner;

function RowActions(props: TableProps & { member: Member }): React.JSX.Element | null {
  const { member, onAction } = props;
  if (!hasMenu(props, member)) return null;
  const choices: RowChoice[] = [];
  if (props.ownerIds.has(member.employeeId)) {
    choices.push({
      label: 'Make owner',
      onClick: () => {
        onAction({ kind: 'makeOwner', member });
      },
    });
  }
  choices.push({
    label: 'Remove',
    tone: 'error.main',
    onClick: () => {
      onAction({ kind: 'remove', member });
    },
  });
  return <RowMenu name={member.name} choices={choices} />;
}

function MemberRow(props: TableProps & { member: Member }): React.JSX.Element {
  const { member } = props;
  return (
    <TableRow hover>
      <TableCell>
        {member.name} {member.isOwner && <Chip size="small" label={ProjectMessages.owner} />}
      </TableCell>
      <TableCell>{member.role}</TableCell>
      <TableCell>{member.joinedOn}</TableCell>
      {props.members.some((other) => hasMenu(props, other)) && (
        <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
          <RowActions {...props} />
        </TableCell>
      )}
    </TableRow>
  );
}

export function MembersTable(props: TableProps): React.JSX.Element {
  const paged = usePaged(props.members);
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={ProjectMessages.members}>
        <TableHead>
          <TableRow>
            <TableCell>{ProjectMessages.name}</TableCell>
            <TableCell>{ProjectMessages.role}</TableCell>
            <TableCell>{ProjectMessages.joined}</TableCell>
            {props.members.some((member) => hasMenu(props, member)) && (
              <TableCell align="right">{ProjectMessages.actions}</TableCell>
            )}
          </TableRow>
        </TableHead>
        <TableBody>
          {paged.shown.map((member) => (
            <MemberRow key={member.employeeId} member={member} {...props} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
