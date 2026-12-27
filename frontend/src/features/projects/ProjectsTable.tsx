import {
  Chip,
  Link as MuiLink,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
} from '@mui/material';
import { Link } from 'react-router';
import { ProjectRowMenu } from '@/features/projects/ProjectRowMenu';
import type { ProjectSummary } from '@/features/projects/projectsApi';
import { projectRoute } from '@/shared/constants/appRoutes';
import { ProjectMessages } from '@/shared/constants/projectMessages';

const HEADINGS = [
  ProjectMessages.code,
  ProjectMessages.name,
  ProjectMessages.type,
  ProjectMessages.status,
  ProjectMessages.owner,
  ProjectMessages.members,
];

function ProjectRow({ project }: { project: ProjectSummary }): React.JSX.Element {
  return (
    <TableRow hover>
      <TableCell>{project.code}</TableCell>
      <TableCell>
        <MuiLink component={Link} to={projectRoute(project.id)}>
          {project.name}
        </MuiLink>
      </TableCell>
      <TableCell>{ProjectMessages.types[project.type]}</TableCell>
      <TableCell>
        <Chip size="small" label={ProjectMessages.statuses[project.status]} />
      </TableCell>
      <TableCell>{project.ownerName}</TableCell>
      <TableCell>{project.memberCount}</TableCell>
      <TableCell align="right">
        <ProjectRowMenu project={project} />
      </TableCell>
    </TableRow>
  );
}

export function ProjectsTable({ projects }: { projects: ProjectSummary[] }): React.JSX.Element {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label={ProjectMessages.title}>
        <TableHead>
          <TableRow>
            {HEADINGS.map((heading) => (
              <TableCell key={heading}>{heading}</TableCell>
            ))}
            <TableCell align="right">{ProjectMessages.actions}</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {projects.map((project) => (
            <ProjectRow key={project.id} project={project} />
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
