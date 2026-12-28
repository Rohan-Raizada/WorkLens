import { Section } from '@/shared/components/Section';
import { LinearProgress, Paper, Stack, Typography } from '@mui/material';
import { useApi } from './data';

interface Progress {
  tasks: number;
  completed: number;
  blocked: number;
  percentComplete: number;
}

export function ProjectProgress({ projectId }: { projectId: string }): React.JSX.Element | null {
  const progress = useApi<Progress>(`/insights/projects/${projectId}`);
  const data = progress.data;
  if (data === undefined || typeof data.percentComplete !== 'number') return null;
  return (
    <Section title="Progress">
      <Paper variant="outlined" component={Stack} spacing={1.5} sx={{ p: 2 }}>
        <LinearProgress
          variant="determinate"
          value={data.percentComplete}
          aria-label="Tasks completed"
        />
        <Typography>
          {`${String(data.completed)} of ${String(data.tasks)} tasks completed, ${String(data.blocked)} blocked`}
        </Typography>
      </Paper>
    </Section>
  );
}
