import { PersonRemove } from '@mui/icons-material';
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
import { RowAction } from '@/shared/components/RowAction';
import { TeamMessages } from '@/shared/constants/teamMessages';

const HEADINGS = [TeamMessages.name, TeamMessages.email, TeamMessages.joined, TeamMessages.actions];

function MemberRow(props: {
  member: TeamMember;
  onRemove: (member: TeamMember) => void;
}): React.JSX.Element {
  const { member } = props;
  return (
    <TableRow hover>
      <TableCell>{member.displayName}</TableCell>
      <TableCell>{member.email}</TableCell>
      <TableCell>{member.joiningDate}</TableCell>
      <TableCell>
        <RowAction
          label={TeamMessages.removeFor(member.displayName)}
          icon={<PersonRemove />}
          onClick={() => {
            props.onRemove(member);
          }}
        />
      </TableCell>
    </TableRow>
  );
}

export function MembersTable(props: {
  members: TeamMember[];
  onRemove: (member: TeamMember) => void;
}): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={TeamMessages.members}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell key={heading}>{heading}</TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {props.members.map((member) => (
            <MemberRow key={member.id} member={member} onRemove={props.onRemove} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
