import { PersonRemove, Star } from '@mui/icons-material';
import {
  Chip,
  IconButton,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tooltip,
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

function Action(props: {
  label: string;
  icon: React.JSX.Element;
  onClick: () => void;
}): React.JSX.Element {
  return (
    <Tooltip title={props.label}>
      <IconButton aria-label={props.label} onClick={props.onClick}>
        {props.icon}
      </IconButton>
    </Tooltip>
  );
}

function RowActions(props: TableProps & { member: Member }): React.JSX.Element | null {
  const { member, onAction } = props;
  if (!props.canManage || member.isOwner) return null;
  return (
    <>
      {props.ownerIds.has(member.employeeId) && (
        <Action
          label={ProjectMessages.makeOwnerFor(member.name)}
          icon={<Star />}
          onClick={() => {
            onAction({ kind: 'makeOwner', member });
          }}
        />
      )}
      <Action
        label={ProjectMessages.removeFor(member.name)}
        icon={<PersonRemove />}
        onClick={() => {
          onAction({ kind: 'remove', member });
        }}
      />
    </>
  );
}

function MemberRow(props: TableProps & { member: Member }): React.JSX.Element {
  const { member } = props;
  return (
    <TableRow hover>
      <TableCell>
        {member.name} {member.isOwner && <Chip size="small" label={ProjectMessages.owner} />}
      </TableCell>
      <TableCell>{member.joinedOn}</TableCell>
      <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
        <RowActions {...props} />
      </TableCell>
    </TableRow>
  );
}

export function MembersTable(props: TableProps): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={ProjectMessages.members}>
        <TableHead>
          <TableRow>
            <TableCell>{ProjectMessages.name}</TableCell>
            <TableCell>{ProjectMessages.joined}</TableCell>
            <TableCell align="right">{ProjectMessages.actions}</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {props.members.map((member) => (
            <MemberRow key={member.employeeId} member={member} {...props} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
