import { Box, Divider, Paper, Stack, Typography } from '@mui/material';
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

/** Equal columns, so the facts fill the card at any width. */
const factGrid = {
  display: 'grid',
  gridTemplateColumns: 'repeat(auto-fit, minmax(120px, 1fr))',
  gap: 2,
};

export function ProjectSummaryCard({ project }: { project: Project }): React.JSX.Element {
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Box sx={factGrid}>
        {factsOf(project).map(([label, value]) => (
          <Stack key={label}>
            <Typography variant="caption" color="text.secondary">
              {label}
            </Typography>
            <Typography>{value}</Typography>
          </Stack>
        ))}
      </Box>
      {project.description !== null && (
        <>
          <Divider sx={{ my: 2 }} />
          <Typography variant="caption" color="text.secondary">
            {ProjectMessages.description}
          </Typography>
          <Typography sx={{ whiteSpace: 'pre-wrap' }}>{project.description}</Typography>
        </>
      )}
    </Paper>
  );
}
