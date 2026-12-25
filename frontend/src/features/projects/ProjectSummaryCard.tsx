import { Paper, Stack, Typography } from '@mui/material';
import type { Project } from '@/features/projects/projectsApi';
import { ProjectMessages } from '@/shared/constants/projectMessages';

const factsOf = (project: Project): [string, string][] => [
  [ProjectMessages.type, ProjectMessages.types[project.type]],
  [ProjectMessages.status, ProjectMessages.statuses[project.status]],
  [ProjectMessages.owner, project.ownerName],
  [ProjectMessages.startDate, project.startDate],
  [ProjectMessages.endDate, project.endDate ?? '-'],
  [ProjectMessages.estimate, project.estimatedHours?.toString() ?? '-'],
];

export function ProjectSummaryCard({ project }: { project: Project }): React.JSX.Element {
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Stack direction="row" useFlexGap spacing={4} sx={{ flexWrap: 'wrap' }}>
        {factsOf(project).map(([label, value]) => (
          <Stack key={label}>
            <Typography variant="caption" color="text.secondary">
              {label}
            </Typography>
            <Typography>{value}</Typography>
          </Stack>
        ))}
      </Stack>
      {project.description !== null && (
        <Typography sx={{ mt: 2, whiteSpace: 'pre-wrap' }}>{project.description}</Typography>
      )}
    </Paper>
  );
}
