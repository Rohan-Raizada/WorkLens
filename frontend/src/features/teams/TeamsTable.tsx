import { Pager } from '@/shared/components/Pager';
import { usePaged } from '@/shared/usePaged';
import { RowMenu } from '@/shared/components/RowMenu';
import {
  Chip,
  Link,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import { Link as RouterLink } from 'react-router';
import type { Team } from '@/features/teams/teamsApi';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { TeamMessages } from '@/shared/constants/teamMessages';

interface TableProps {
  teams: Team[];
  onEdit: (team: Team) => void;
  onToggle: (team: Team) => void;
}

const HEADINGS = [
  TeamMessages.name,
  TeamMessages.lead,
  TeamMessages.members,
  TeamMessages.status,
  TeamMessages.actions,
];

function Actions(props: TableProps & { team: Team }): React.JSX.Element {
  const { team } = props;
  return (
    <RowMenu
      name={team.name}
      choices={[
        {
          label: 'Edit',
          onClick: () => {
            props.onEdit(team);
          },
        },
        {
          label: team.isActive ? 'Deactivate' : 'Activate',
          onClick: () => {
            props.onToggle(team);
          },
        },
      ]}
    />
  );
}

function TeamRow(props: TableProps & { team: Team }): React.JSX.Element {
  const { team } = props;
  return (
    <TableRow hover>
      <TableCell>
        <Link component={RouterLink} to={`${AppRoutes.Teams}/${team.id}`}>
          {team.name}
        </Link>
      </TableCell>
      <TableCell>{team.leadName ?? TeamMessages.noLead}</TableCell>
      <TableCell>{team.memberCount}</TableCell>
      <TableCell>
        <Chip label={team.isActive ? TeamMessages.active : TeamMessages.inactive} />
      </TableCell>
      <TableCell align="right">
        <Actions {...props} />
      </TableCell>
    </TableRow>
  );
}

export function TeamsTable(props: TableProps): React.JSX.Element {
  const paged = usePaged(props.teams);
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={TeamMessages.teams}>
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
          {paged.shown.map((team) => (
            <TeamRow key={team.id} team={team} {...props} />
          ))}
        </TableBody>
      </Table>
      <Pager {...paged.pager} />
    </TableContainer>
  );
}
