import { Block, CheckCircle, Edit } from '@mui/icons-material';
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
import { RowAction } from '@/shared/components/RowAction';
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
  const label = team.isActive ? TeamMessages.deactivateFor : TeamMessages.activateFor;
  return (
    <>
      <RowAction
        label={TeamMessages.editFor(team.name)}
        icon={<Edit />}
        onClick={() => {
          props.onEdit(team);
        }}
      />
      <RowAction
        label={label(team.name)}
        icon={team.isActive ? <Block /> : <CheckCircle />}
        onClick={() => {
          props.onToggle(team);
        }}
      />
    </>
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
      <TableCell sx={{ whiteSpace: 'nowrap' }}>
        <Actions {...props} />
      </TableCell>
    </TableRow>
  );
}

export function TeamsTable(props: TableProps): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={TeamMessages.teams}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell key={heading}>{heading}</TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {props.teams.map((team) => (
            <TeamRow key={team.id} team={team} {...props} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
