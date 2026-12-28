import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { RowMenu } from '@/shared/components/RowMenu';
import {
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import type { TeamMember } from '@/features/teams/teamsApi';
import { TeamMessages } from '@/shared/constants/teamMessages';

const HEADINGS = [
  TeamMessages.name,
  TeamMessages.role,
  TeamMessages.email,
  TeamMessages.joined,
  TeamMessages.actions,
];

function MemberRow(props: {
  member: TeamMember;
  onRemove: (member: TeamMember) => void;
}): React.JSX.Element {
  const { member } = props;
  return (
    <TableRow hover>
      <TableCell>{member.displayName}</TableCell>
      <TableCell>{member.role}</TableCell>
      <TableCell>{member.email}</TableCell>
      <TableCell>{member.joiningDate}</TableCell>
      <TableCell align="right">
        <RowMenu
          name={member.displayName}
          choices={[
            {
              label: 'Remove',
              tone: 'error.main',
              onClick: () => {
                props.onRemove(member);
              },
            },
          ]}
        />
      </TableCell>
    </TableRow>
  );
}

export function MembersTable(props: {
  members: TeamMember[];
  onRemove: (member: TeamMember) => void;
}): React.JSX.Element {
  const paged = usePaged(props.members);
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={TeamMessages.members}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell key={heading} align={heading === TeamMessages.actions ? 'right' : 'left'}>
                {heading}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {paged.shown.map((member) => (
            <MemberRow key={member.id} member={member} onRemove={props.onRemove} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
